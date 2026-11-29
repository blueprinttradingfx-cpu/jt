using System;
using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Board;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JT.Runtime.Pieces
{
    /// <summary>
    /// Shared uGUI pointer drag adapter. The active Input System UI module forwards
    /// both mouse and touch pointer events through these EventSystem interfaces.
    /// Domain validation and committed state remain in PuzzleSession.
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
            boardView = board;
            coordinateAdapter = adapter;
            trayRoot = pieceTray;
            canvas = targetCanvas;
            EnsureInitialized();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            EnsureInitialized();
            if (_session == null || boardView == null || boardView.GridLayout == null || coordinateAdapter == null ||
                string.IsNullOrEmpty(_pieceView.PieceId) || _session.IsPiecePlaced(_pieceView.PieceId) ||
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
                ? _session.PreviewPlacement(_pieceView.PieceId, translation)
                : PlacementValidity.OutOfTarget;

            if (validity == PlacementValidity.Valid &&
                _session.TryPlace(_pieceView.PieceId, translation) == PlacementValidity.Valid)
            {
                CommitToBoard(translation);
                _committed = true;
                boardView.RefreshOccupiedCells(_session.OccupiedCells);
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

            PlacementValidity validity = _session.PreviewPlacement(_pieceView.PieceId, translation);
            _candidateCells.Clear();
            for (int i = 0; i < _pieceView.Shape.Cells.Count; i++)
                _candidateCells.Add(_pieceView.Shape.Cells[i] + translation);

            boardView.ShowPreview(_candidateCells, validity == PlacementValidity.Valid);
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
            _pieceRect.localPosition = new Vector3(
                (float)anchorLocal.X - (_pieceView.AnchorLocalPosition.x * boardScale),
                (float)anchorLocal.Y - (_pieceView.AnchorLocalPosition.y * boardScale),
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
