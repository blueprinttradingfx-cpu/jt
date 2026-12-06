using System;
using System.Collections;
using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Board;
using JT.Runtime.Flow;
using JT.Runtime.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JT.Runtime.Pieces
{
    /// <summary>
    /// Shared uGUI pointer drag adapter. The active Input System UI module forwards
    /// both mouse and touch pointer events through these EventSystem interfaces.
    /// Domain validation and committed state remain in the active normal or Hard session.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PieceView))]
    public sealed class PieceDragController : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private BoardView boardView;
        [SerializeField] private BoardCoordinateAdapter coordinateAdapter;
        [SerializeField] private RectTransform trayRoot;

        private readonly List<CellCoord> _candidateCells = new List<CellCoord>();
        private PieceView _pieceView;
        private PuzzleSession _session;
        private HardModeSession _hardSession;
        private RectTransform _pieceRect;
        private Transform _originParent;
        private Transform _trayParent;
        private int _traySiblingIndex;
        private Vector2 _trayAnchoredPosition;
        private Vector3 _trayLocalScale;
        private bool _hasTrayOrigin;
        private int _originSiblingIndex;
        private Vector2 _originAnchoredPosition;
        private Vector3 _originLocalScale;
        private Vector2 _pointerToAnchorScreenOffset;
        private bool _dragging;
        private bool _committed;
        private bool _originWasCommitted;
        private PiecePlacement _originPlacement;
        private int _hoverState; // 1 valid, -1 invalid, 0 not over the board
        private CatPieceView _cat;

        public event Action PlacementCommitted;
        public event Action PlacementRemoved;

        /// <summary>Raised just before <see cref="PlacementCommitted"/>, identifying the piece for undo bookkeeping.</summary>
        public event Action<PieceDragController> Committed;

        public string PieceId
        {
            get { EnsureInitialized(); return _pieceView != null ? _pieceView.PieceId : null; }
        }

        public bool IsCommitted => _committed;

        /// <summary>Captures the authored tray slot after PieceTrayLayout has arranged all pieces.</summary>
        public void CaptureTrayOrigin()
        {
            EnsureInitialized();
            if (_pieceRect == null || trayRoot == null || _pieceRect.parent != trayRoot) return;
            _trayParent = trayRoot;
            _traySiblingIndex = _pieceRect.GetSiblingIndex();
            _trayAnchoredPosition = _pieceRect.anchoredPosition;
            _trayLocalScale = _pieceRect.localScale;
            _hasTrayOrigin = true;
        }

        public void Configure(PuzzleSession session, BoardView board, BoardCoordinateAdapter adapter,
            RectTransform pieceTray, Canvas targetCanvas)
        {
            _session = session;
            _hardSession = null;
            boardView = board;
            coordinateAdapter = adapter;
            trayRoot = pieceTray;
            canvas = targetCanvas;
            EnsureInitialized();
        }

        public void Configure(HardModeSession session, BoardView board, BoardCoordinateAdapter adapter,
            RectTransform pieceTray, Canvas targetCanvas)
        {
            _session = null;
            _hardSession = session;
            boardView = board;
            coordinateAdapter = adapter;
            trayRoot = pieceTray;
            canvas = targetCanvas;
            EnsureInitialized();
        }

        /// <summary>Places this piece through the same session, board, and commit-event path as a successful drag.</summary>
        public bool TryAutoPlace(CellCoord translation, out PlacementValidity validity, bool quiet = true)
        {
            EnsureInitialized();
            validity = PlacementValidity.OutOfTarget;
            if (_dragging || _pieceView == null || boardView == null ||
                (_session == null && _hardSession == null) || string.IsNullOrEmpty(_pieceView.PieceId) ||
                IsPiecePlaced(_pieceView.PieceId))
                return false;

            validity = PreviewPlacement(translation);
            if (validity != PlacementValidity.Valid)
                return false;

            if (TryPlace(translation) != PlacementValidity.Valid)
                return false;

            CaptureOrigin();
            _originWasCommitted = false;
            CommitToBoard(translation);
            _committed = true;
            RefreshBoardState();
            boardView.ClearPreview();
            if (!quiet) AnnouncePlacement();
            RaiseCommitted();
            RaisePlacementCommitted();
            return true;
        }

        /// <summary>
        /// Restores the visual position of a placement already present in the authoritative session.
        /// Used when presenting a level with saved placements; does not mutate session state.
        /// </summary>
        public bool RestoreExistingPlacement(PiecePlacement placement)
        {
            EnsureInitialized();
            if (_pieceView == null || placement.PieceId != _pieceView.PieceId ||
                (_session == null && _hardSession == null))
                return false;

            bool exists = _hardSession != null
                ? _hardSession.TryGetPlacement(_pieceView.PieceId, out PiecePlacement current)
                : _session.TryGetPlacement(_pieceView.PieceId, out current);
            if (!exists || current.Translation != placement.Translation)
                return false;

            CaptureOrigin();
            _originPlacement = placement;
            _originWasCommitted = true;
            CommitToBoard(placement.Translation);
            _committed = true;
            Cat()?.SetPulled(false);
            return true;
        }

        /// <summary>
        /// Takes a committed piece back to its tray slot. The caller owns the session rollback.
        /// </summary>
        public bool UndoPlacement()
        {
            if (!_committed || _dragging || _originParent == null) return false;
            RestoreToTray();
            _pieceView.SetRaycastEnabled(true);
            _committed = false;
            Cat()?.SetPulled(false);
            return true;
        }
        public void OnBeginDrag(PointerEventData eventData)
        {
            EnsureInitialized();
            if ((_session == null && _hardSession == null) ||
                boardView == null || boardView.GridLayout == null || coordinateAdapter == null ||
                string.IsNullOrEmpty(_pieceView.PieceId) ||
                eventData.button != PointerEventData.InputButton.Left)
                return;

            CaptureOrigin();
            Cat()?.SetAlert(false);

            // The session is authoritative. Do not rely only on this view's local
            // _committed flag: restored or otherwise session-placed pieces can have
            // a stale local flag and would remain rejected as AlreadyPlaced.
            _originWasCommitted = _hardSession != null
                ? _hardSession.TryGetPlacement(_pieceView.PieceId, out _originPlacement)
                : _session.TryGetPlacement(_pieceView.PieceId, out _originPlacement);

            if (_originWasCommitted)
            {
                bool removed = _hardSession != null
                    ? _hardSession.RemovePlacement(_pieceView.PieceId)
                    : _session.RemovePlacement(_pieceView.PieceId);
                if (!removed)
                {
                    Debug.LogWarning(
                        $"Could not remove existing session placement for piece '{_pieceView.PieceId}' before dragging.",
                        this);
                    _originWasCommitted = false;
                    return;
                }

                _committed = false;
                _pieceView.SetRaycastEnabled(true);
                RefreshBoardState();
            }
            else
            {
                _committed = false;
            }

            // Match the board's on-screen cell pitch while dragging so the piece
            // does not resize abruptly when it is committed to the board.
            Vector3 anchorBeforeScale = _pieceRect.TransformPoint(_pieceView.AnchorLocalPosition);
            float targetWorldPitch = (float)boardView.GridLayout.CellPitch * boardView.RectTransform.lossyScale.x;
            float currentWorldPitch = _pieceView.CellPitch * _pieceRect.lossyScale.x;
            if (currentWorldPitch > 0f && targetWorldPitch > 0f)
            {
                float scaleFactor = targetWorldPitch / currentWorldPitch;
                _pieceRect.localScale *= scaleFactor;
                Vector3 anchorAfterScale = _pieceRect.TransformPoint(_pieceView.AnchorLocalPosition);
                _pieceRect.position += anchorBeforeScale - anchorAfterScale;
            }

            Vector3 anchorWorld = _pieceRect.TransformPoint(_pieceView.AnchorLocalPosition);
            Vector2 anchorScreen = RectTransformUtility.WorldToScreenPoint(EventCamera(eventData), anchorWorld);
            _pointerToAnchorScreenOffset = eventData.position - anchorScreen;

            _pieceRect.SetAsLastSibling();
            _dragging = true;
            _committed = false;
            _hoverState = 0;
            Cat()?.SetPulled(true);
            GameplayFeedback.RaisePiecePicked();
            UpdatePreview(eventData.position, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;

            Vector2 anchorScreen = eventData.position - _pointerToAnchorScreenOffset;
            MoveAnchorToScreenPoint(anchorScreen, EventCamera(eventData));
            UpdatePreview(eventData.position, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;

            // Dropping anywhere inside the tray explicitly unplots a previously placed piece.
            if (IsPointerOverTray(eventData.position, EventCamera(eventData)))
            {
                bool removedCommittedPlacement = _originWasCommitted;
                RestoreToTray();
                _committed = false;
                _originWasCommitted = false;
                _pieceView.SetRaycastEnabled(true);
                RefreshBoardState();
                Cat()?.SetPulled(false);
                boardView.ClearPreview();
                _dragging = false;
                _hoverState = 0;

                // Returning a board piece to the tray changes the authoritative session.
                // Notify only after drag state is settled so a failed-save recovery may
                // safely rebuild the presenter and destroy this view hierarchy.
                if (removedCommittedPlacement)
                    RaisePlacementRemoved();
                return;
            }

            Vector2 anchorScreen = eventData.position - _pointerToAnchorScreenOffset;
            bool mapped = coordinateAdapter.TryScreenToCell(anchorScreen, EventCamera(eventData), out CellCoord translation);
            PlacementValidity validity = mapped
                ? PreviewPlacement(translation)
                : PlacementValidity.OutOfTarget;
            PlacementValidity commitValidity = validity == PlacementValidity.Valid
                ? TryPlace(translation)
                : validity;

            if (commitValidity != PlacementValidity.Valid)
            {
                string shapeCells = _pieceView.Shape == null
                    ? "<no shape>"
                    : string.Join(",", _pieceView.Shape.Cells);
                string overlapCells = commitValidity == PlacementValidity.Overlap
                    ? GetOverlappingCells(translation)
                    : "<not applicable>";
                Debug.LogWarning(
                    $"Piece placement rejected. piece='{_pieceView.PieceId}', mode={(_hardSession != null ? "Hard" : "Normal")}, " +
                    $"mapped={mapped}, cell={translation}, preview={validity}, commit={commitValidity}, " +
                    $"shape=[{shapeCells}], overlappingCells=[{overlapCells}]",
                    this);
            }

            if (commitValidity == PlacementValidity.Valid)
            {
                CommitToBoard(translation);
                _committed = true;
                StartCoroutine(PlayPlacementFeedback());
                RefreshBoardState();
                AnnouncePlacement();
                RaiseCommitted();
                RaisePlacementCommitted();
            }
            else
            {
                RestoreOriginalPosition();
                // Dropping outside the board is a quiet cancel; only a drop onto the board is a "no".
                if (mapped)
                {
                    Cat()?.PlayRejected();
                    GameplayFeedback.RaisePieceRejected();
                }
                else
                {
                    Cat()?.SetPulled(false);
                }
            }

            boardView.ClearPreview();
            _dragging = false;
            _hoverState = 0;
        }

        private void RaiseCommitted()
        {
            Action<PieceDragController> listeners = Committed;
            if (listeners == null) return;
            foreach (Action<PieceDragController> listener in listeners.GetInvocationList())
            {
                try { listener(this); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private void RaisePlacementCommitted()
        {
            InvokeListeners(PlacementCommitted);
        }

        private void RaisePlacementRemoved()
        {
            InvokeListeners(PlacementRemoved);
        }

        private void InvokeListeners(Action listeners)
        {
            if (listeners == null) return;
            foreach (Action listener in listeners.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }
        private void UpdatePreview(Vector2 pointerScreen, PointerEventData eventData)
        {
            Vector2 anchorScreen = pointerScreen - _pointerToAnchorScreenOffset;
            if (!coordinateAdapter.TryScreenToCell(anchorScreen, EventCamera(eventData), out CellCoord translation))
            {
                boardView.ClearPreview();
                SetHoverState(0);
                return;
            }

            PlacementValidity validity = PreviewPlacement(translation);
            SetHoverState(validity == PlacementValidity.Valid ? 1 : -1);
            _candidateCells.Clear();
            for (int i = 0; i < _pieceView.Shape.Cells.Count; i++)
                _candidateCells.Add(_pieceView.Shape.Cells[i] + translation);

            boardView.ShowPreview(_candidateCells, validity == PlacementValidity.Valid);
        }

        private CatPieceView Cat()
        {
            if (_cat == null) _cat = GetComponent<CatPieceView>();
            return _cat;
        }

        // Raises the hover cue only when the valid/invalid state actually changes.
        private void SetHoverState(int state)
        {
            if (state == _hoverState) return;
            _hoverState = state;
            Cat()?.SetHover(state);
            if (state != 0) GameplayFeedback.RaisePlacementHover(state > 0);
        }

        // Cat reaction, sound, mascot and particles for a piece that has just been committed.
        private void AnnouncePlacement()
        {
            bool completesLevel = _hardSession != null
                ? _hardSession.IsComplete
                : _session != null && _session.IsComplete;
            Vector3 center = _pieceRect.position;
            Cat()?.PlayPlotted();
            UiFxLayer fx = UiFxLayer.For(canvas);
            if (fx != null)
            {
                fx.Puff(center);
                fx.Ring(center, completesLevel ? CozyPalette.Gold : Color.white);
                fx.Delight(center);
                if (completesLevel)
                {
                    fx.Burst(center);
                    fx.Cannons();
                    fx.Confetti();
                }
            }
            GameplayFeedback.RaisePiecePlotted(center, completesLevel);
        }

        private string GetOverlappingCells(CellCoord translation)
        {
            if (_pieceView == null || _pieceView.Shape == null) return "<no shape>";
            var overlaps = new List<CellCoord>();
            IReadOnlyCollection<CellCoord> occupied = _hardSession != null
                ? _hardSession.OccupiedCells
                : _session != null ? _session.OccupiedCells : null;
            var occupiedSet = occupied != null
                ? new HashSet<CellCoord>(occupied)
                : new HashSet<CellCoord>();

            for (int i = 0; i < _pieceView.Shape.Cells.Count; i++)
            {
                CellCoord cell = _pieceView.Shape.Cells[i] + translation;
                if (occupiedSet.Contains(cell)) overlaps.Add(cell);
            }

            return overlaps.Count == 0 ? "<none>" : string.Join(",", overlaps);
        }

        private bool IsPiecePlaced(string pieceId)
        {
            return _hardSession != null
                ? _hardSession.IsPiecePlaced(pieceId)
                : _session != null && _session.IsPiecePlaced(pieceId);
        }

        private PlacementValidity PreviewPlacement(CellCoord translation)
        {
            return _hardSession != null
                ? _hardSession.PreviewPlacement(_pieceView.PieceId, translation)
                : _session.PreviewPlacement(_pieceView.PieceId, translation);
        }

        private PlacementValidity TryPlace(CellCoord translation)
        {
            return _hardSession != null
                ? _hardSession.TryPlace(_pieceView.PieceId, translation)
                : _session.TryPlace(_pieceView.PieceId, translation);
        }

        private void RefreshBoardState()
        {
            if (_hardSession != null) boardView.RefreshHardState(_hardSession);
            else boardView.RefreshOccupiedCells(_session.OccupiedCells);
        }

        private void MoveAnchorToScreenPoint(Vector2 anchorScreen, Camera eventCamera)
        {
            if (!(_pieceRect.parent is RectTransform parentRect)) return;
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    parentRect, anchorScreen, eventCamera, out Vector3 anchorWorld))
                return;

            Vector3 anchorOffsetWorld = _pieceRect.TransformVector(_pieceView.AnchorLocalPosition);
            _pieceRect.position = anchorWorld - anchorOffsetWorld;
        }

        private IEnumerator PlayPlacementFeedback()
        {
            if (_pieceRect == null) yield break;
            if (UiMotionPreferences.ReduceMotion) yield break;

            Vector3 restingScale = _pieceRect.localScale;
            Vector3 peakScale = restingScale * 1.06f;
            const float halfDuration = 0.075f;
            float elapsed = 0f;

            while (elapsed < halfDuration && _pieceRect != null)
            {
                elapsed += Time.unscaledDeltaTime;
                _pieceRect.localScale = Vector3.Lerp(restingScale, peakScale,
                    Mathf.Clamp01(elapsed / halfDuration));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration && _pieceRect != null)
            {
                elapsed += Time.unscaledDeltaTime;
                _pieceRect.localScale = Vector3.Lerp(peakScale, restingScale,
                    Mathf.Clamp01(elapsed / halfDuration));
                yield return null;
            }

            if (_pieceRect != null)
                _pieceRect.localScale = restingScale;
        }

        private void CommitToBoard(CellCoord translation)
        {
            RectTransform boardRect = boardView.RectTransform;
            BoardPoint anchorLocal = boardView.GridLayout.GetCellCenter(translation);
            float boardScale = (float)(boardView.GridLayout.CellPitch / _pieceView.CellPitch);

            _pieceRect.SetParent(boardRect, false);
            _pieceRect.anchorMin = new Vector2(0.5f, 0.5f);
            _pieceRect.anchorMax = new Vector2(0.5f, 0.5f);
            _pieceRect.pivot = new Vector2(0.5f, 0.5f);
            _pieceRect.localScale = Vector3.one * boardScale;
            float stackOffset = 0f;
            if (_hardSession != null)
            {
                int stackDepth = _hardSession.GetPlacementStackDepth(_pieceView.PieceId, translation);
                stackOffset = Mathf.Max(0, stackDepth - 1) * 3f;
            }

            _pieceRect.localPosition = new Vector3(
                (float)anchorLocal.X - (_pieceView.AnchorLocalPosition.x * boardScale) + stackOffset,
                (float)anchorLocal.Y - (_pieceView.AnchorLocalPosition.y * boardScale) - stackOffset,
                0f);
            // Keep the placed piece raycastable so the player can pick it up again.
            _pieceView.SetRaycastEnabled(true);
            Cat()?.SetOnBoard(true);
        }

        private void CaptureOrigin()
        {
            _originParent = _pieceRect.parent;
            _originSiblingIndex = _pieceRect.GetSiblingIndex();
            _originAnchoredPosition = _pieceRect.anchoredPosition;
            _originLocalScale = _pieceRect.localScale;
        }

        private void RestoreToTray()
        {
            Transform parent = _hasTrayOrigin ? _trayParent : _originParent;
            if (parent == null) return;

            _pieceRect.SetParent(parent, false);
            int siblingIndex = _hasTrayOrigin ? _traySiblingIndex : _originSiblingIndex;
            _pieceRect.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, Mathf.Max(0, parent.childCount - 1)));
            _pieceRect.anchoredPosition = _hasTrayOrigin ? _trayAnchoredPosition : _originAnchoredPosition;
            _pieceRect.localScale = _hasTrayOrigin ? _trayLocalScale : _originLocalScale;
            Cat()?.SetOnBoard(false);
        }

        private bool IsPointerOverTray(Vector2 screenPosition, Camera eventCamera)
        {
            return trayRoot != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(trayRoot, screenPosition, eventCamera);
        }

        private void RestoreOriginalPosition()
        {
            if (_originWasCommitted)
            {
                PlacementValidity restored = TryPlace(_originPlacement.Translation);
                if (restored == PlacementValidity.Valid)
                {
                    CommitToBoard(_originPlacement.Translation);
                    _committed = true;
                    RefreshBoardState();
                    return;
                }

                Debug.LogError($"Could not restore piece '{_pieceView.PieceId}' to its previous valid placement ({restored}).", this);
            }

            RestoreToTray();
            _committed = false;
            _pieceView.SetRaycastEnabled(true);
            RefreshBoardState();
        }

        private Camera EventCamera(PointerEventData eventData)
        {
            if (eventData != null && eventData.pressEventCamera != null)
                return eventData.pressEventCamera;
            if (canvas == null) return null;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private void EnsureInitialized()
        {
            if (_pieceView == null) _pieceView = GetComponent<PieceView>();
            if (_pieceRect == null) _pieceRect = (RectTransform)transform;
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) CancelActiveDrag();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelActiveDrag();
        }

        private void OnDisable()
        {
            CancelActiveDrag();
        }

        private void CancelActiveDrag()
        {
            if (!_dragging) return;
            RestoreOriginalPosition();
            if (boardView != null) boardView.ClearPreview();
            Cat()?.SetPulled(false);
            _dragging = false;
            _hoverState = 0;
        }
    }
}
