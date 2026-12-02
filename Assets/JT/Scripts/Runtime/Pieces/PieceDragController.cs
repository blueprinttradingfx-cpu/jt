using System;
using System.Collections;
using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Board;
using JT.Runtime.Flow;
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
        private int _originSiblingIndex;
        private Vector2 _originAnchoredPosition;
        private Vector3 _originLocalScale;
        private Vector2 _pointerToAnchorScreenOffset;
        private bool _dragging;
        private bool _committed;

        public event Action PlacementCommitted;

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
        public bool TryAutoPlace(CellCoord translation, out PlacementValidity validity)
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

            CommitToBoard(translation);
            _committed = true;
            RefreshBoardState();
            boardView.ClearPreview();
            PlacementCommitted?.Invoke();
            return true;
        }
        public void OnBeginDrag(PointerEventData eventData)
        {
            EnsureInitialized();
            if ((_session == null && _hardSession == null) ||
                boardView == null || boardView.GridLayout == null || coordinateAdapter == null ||
                string.IsNullOrEmpty(_pieceView.PieceId) || IsPiecePlaced(_pieceView.PieceId) ||
                eventData.button != PointerEventData.InputButton.Left)
                return;

            _originParent = _pieceRect.parent;
            _originSiblingIndex = _pieceRect.GetSiblingIndex();
            _originAnchoredPosition = _pieceRect.anchoredPosition;
            _originLocalScale = _pieceRect.localScale;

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

            Vector2 anchorScreen = eventData.position - _pointerToAnchorScreenOffset;
            bool mapped = coordinateAdapter.TryScreenToCell(anchorScreen, EventCamera(eventData), out CellCoord translation);
            PlacementValidity validity = mapped
                ? PreviewPlacement(translation)
                : PlacementValidity.OutOfTarget;

            if (validity == PlacementValidity.Valid &&
                TryPlace(translation) == PlacementValidity.Valid)
            {
                CommitToBoard(translation);
                _committed = true;
                StartCoroutine(PlayPlacementFeedback());
                RefreshBoardState();
                PlacementCommitted?.Invoke();
            }
            else
            {
                RestoreToTray();
            }

            boardView.ClearPreview();
            _dragging = false;
        }

        private void UpdatePreview(Vector2 pointerScreen, PointerEventData eventData)
        {
            Vector2 anchorScreen = pointerScreen - _pointerToAnchorScreenOffset;
            if (!coordinateAdapter.TryScreenToCell(anchorScreen, EventCamera(eventData), out CellCoord translation))
            {
                boardView.ClearPreview();
                return;
            }

            PlacementValidity validity = PreviewPlacement(translation);
            _candidateCells.Clear();
            for (int i = 0; i < _pieceView.Shape.Cells.Count; i++)
                _candidateCells.Add(_pieceView.Shape.Cells[i] + translation);

            boardView.ShowPreview(_candidateCells, validity == PlacementValidity.Valid);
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
            _pieceView.SetRaycastEnabled(false);
        }

        private void RestoreToTray()
        {
            if (_originParent == null) return;
            _pieceRect.SetParent(_originParent, false);
            _pieceRect.SetSiblingIndex(Mathf.Clamp(_originSiblingIndex, 0, _originParent.childCount - 1));
            _pieceRect.anchoredPosition = _originAnchoredPosition;
            _pieceRect.localScale = _originLocalScale;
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
            if (!_committed) RestoreToTray();
            if (boardView != null) boardView.ClearPreview();
            _dragging = false;
        }
    }
}
