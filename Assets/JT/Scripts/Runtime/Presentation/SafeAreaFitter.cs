using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Applies the device safe area to a full-screen UI root. Attach this to a
    /// RectTransform directly below a full-screen Canvas or screen CanvasGroup, not to individual controls.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            ApplySafeArea();
        }

        private void Update()
        {
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            Rect safeArea = GetSafeArea();
            if (screenSize != _lastScreenSize || safeArea != _lastSafeArea)
                ApplySafeArea();
        }

        private static Rect GetSafeArea()
        {
            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);
            Rect safeArea = Screen.safeArea;
            return safeArea.width > 0f && safeArea.height > 0f
                ? safeArea
                : new Rect(0f, 0f, width, height);
        }

        private void ApplySafeArea()
        {
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;

            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);
            Rect safeArea = GetSafeArea();

            _rectTransform.anchorMin = new Vector2(safeArea.xMin / width, safeArea.yMin / height);
            _rectTransform.anchorMax = new Vector2(safeArea.xMax / width, safeArea.yMax / height);
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;

            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
