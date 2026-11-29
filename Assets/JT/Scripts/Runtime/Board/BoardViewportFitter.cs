using UnityEngine;

namespace JT.Runtime.Board
{
    /// <summary>
    /// Fits the generated board inside its viewport without changing domain cell
    /// coordinates. The board RectTransform scale is applied consistently to
    /// both screen-to-cell mapping and committed piece views.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoardViewportFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform viewport;
        [SerializeField] private BoardView boardView;
        [SerializeField] private Vector2 padding = new Vector2(20f, 20f);
        [SerializeField, Range(0.25f, 2f)] private float maximumScale = 1f;

        private Vector2 _lastViewportSize;
        private Vector2 _lastBoardSize;
        private Vector2Int _lastScreenSize;

        public void Configure(RectTransform targetViewport, BoardView targetBoard)
        {
            viewport = targetViewport;
            boardView = targetBoard;
        }

        private void LateUpdate()
        {
            if (viewport == null || boardView == null || boardView.RectTransform == null) return;
            Vector2 viewportSize = viewport.rect.size;
            Vector2 boardSize = boardView.RectTransform.rect.size;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (viewportSize != _lastViewportSize || boardSize != _lastBoardSize || screenSize != _lastScreenSize)
                Fit();
        }

        public void Fit()
        {
            if (viewport == null || boardView == null || boardView.RectTransform == null)
                return;

            RectTransform boardRect = boardView.RectTransform;
            float availableWidth = Mathf.Max(1f, viewport.rect.width - (padding.x * 2f));
            float availableHeight = Mathf.Max(1f, viewport.rect.height - (padding.y * 2f));
            float boardWidth = Mathf.Max(1f, boardRect.rect.width);
            float boardHeight = Mathf.Max(1f, boardRect.rect.height);

            float fitScale = Mathf.Min(availableWidth / boardWidth, availableHeight / boardHeight);
            float scale = Mathf.Max(0.01f, Mathf.Min(fitScale, maximumScale));

            boardRect.anchorMin = new Vector2(0.5f, 0.5f);
            boardRect.anchorMax = new Vector2(0.5f, 0.5f);
            boardRect.pivot = new Vector2(0.5f, 0.5f);
            boardRect.anchoredPosition = Vector2.zero;
            boardRect.localScale = Vector3.one * scale;
            _lastViewportSize = viewport.rect.size;
            _lastBoardSize = boardRect.rect.size;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
