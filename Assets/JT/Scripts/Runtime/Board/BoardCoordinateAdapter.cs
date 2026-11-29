using JT.Domain;
using UnityEngine;

namespace JT.Runtime.Board
{
    /// <summary>
    /// Converts screen positions into board-local integer cells. Snapping rules
    /// are delegated to JT.Domain.BoardGridLayout.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoardCoordinateAdapter : MonoBehaviour
    {
        [SerializeField] private BoardView boardView;

        public void SetBoard(BoardView view) => boardView = view;

        public bool TryScreenToCell(Vector2 screenPosition, Camera eventCamera, out CellCoord cell)
        {
            cell = default(CellCoord);
            if (boardView == null || boardView.GridLayout == null)
                return false;

            RectTransform boardRect = boardView.RectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    boardRect, screenPosition, eventCamera, out Vector2 localPoint))
                return false;

            return boardView.GridLayout.TryLocalToCell(localPoint.x, localPoint.y, out cell);
        }

        public bool TryGetScreenPoint(CellCoord cell, Camera eventCamera, out Vector2 screenPoint)
        {
            screenPoint = default(Vector2);
            if (boardView == null || boardView.GridLayout == null)
                return false;

            BoardPoint local = boardView.GridLayout.GetCellCenter(cell);
            Vector3 world = boardView.RectTransform.TransformPoint(
                new Vector3((float)local.X, (float)local.Y, 0f));
            screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, world);
            return true;
        }
    }
}
