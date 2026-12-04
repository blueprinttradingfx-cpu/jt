using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Adds a restrained, time-scale-independent press response to generated uGUI buttons.
    /// It changes presentation only; Button interactability and click routing remain authoritative.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiButtonFeedback : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        private const float PressScale = 0.96f;
        private const float SelectedScale = 1.025f;
        private const float ResponseSpeed = 20f;

        private RectTransform _rect;
        private Button _button;
        private Vector3 _restScale;
        private float _targetScale = 1f;
        private float _submitPressedUntil;
        private bool _pointerPressed;
        private bool _selected;

        /// <summary>Installs feedback on every Button after runtime layouts have built.</summary>
        public static void AttachToAllButtons()
        {
            Button[] buttons = FindObjectsOfType<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;

                UiButtonFeedback feedback = button.GetComponent<UiButtonFeedback>();
                if (feedback == null)
                    feedback = button.gameObject.AddComponent<UiButtonFeedback>();

                // Awake is deferred for inactive screens. Initialize explicitly so
                // their hit areas exist before the all-screens accessibility audit.
                feedback.EnsureInitialized();
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_rect == null) _rect = transform as RectTransform;
            if (_button == null) _button = GetComponent<Button>();
            if (_restScale == Vector3.zero) _restScale = transform.localScale;
            EnsureMinimumHitArea();
        }

        private void EnsureMinimumHitArea()
        {
            if (_button == null || _rect == null) return;

            const string hitAreaName = "AccessibilityHitArea";
            Transform existing = _rect.Find(hitAreaName);
            RectTransform hitRect = existing as RectTransform;
            if (hitRect == null)
            {
                GameObject hitObject = new GameObject(hitAreaName,
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                hitRect = hitObject.GetComponent<RectTransform>();
                hitRect.SetParent(_rect, false);
                hitRect.anchorMin = hitRect.anchorMax = new Vector2(0.5f, 0.5f);
                hitRect.pivot = new Vector2(0.5f, 0.5f);
                Image hitGraphic = hitObject.GetComponent<Image>();
                hitGraphic.color = new Color(1f, 1f, 1f, 0f);
                hitGraphic.raycastTarget = true;
            }

            float scaleX = Mathf.Max(0.0001f, Mathf.Abs(_rect.lossyScale.x));
            float scaleY = Mathf.Max(0.0001f, Mathf.Abs(_rect.lossyScale.y));
            // Keep a small 1-unit safety margin. RectTransform scale products can
            // land just below 44 after nested Canvas/layout scaling due to float precision.
            const float hitAreaSafetyMargin = 1f;
            float requiredWidth = (UiAccessibilityAudit.MinimumTouchTarget + hitAreaSafetyMargin) / scaleX;
            float requiredHeight = (UiAccessibilityAudit.MinimumTouchTarget + hitAreaSafetyMargin) / scaleY;
            hitRect.sizeDelta = new Vector2(
                Mathf.Max(_rect.rect.width, requiredWidth),
                Mathf.Max(_rect.rect.height, requiredHeight));
            hitRect.SetAsLastSibling();
        }

        private void Update()
        {
            if (_rect == null) return;
            if (_submitPressedUntil > 0f && Time.unscaledTime >= _submitPressedUntil)
                _submitPressedUntil = 0f;
            _targetScale = UiMotionPreferences.ReduceMotion ? 1f :
                (_pointerPressed || _submitPressedUntil > Time.unscaledTime
                    ? PressScale : (_selected && _button != null && _button.interactable ? SelectedScale : 1f));
            float blend = 1f - Mathf.Exp(-ResponseSpeed * Time.unscaledDeltaTime);
            Vector3 target = _restScale * _targetScale;
            _rect.localScale = Vector3.Lerp(_rect.localScale, target, blend);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            EnsureInitialized();
            if (!CanRespond(eventData)) return;
            _pointerPressed = true;
            GameplayFeedback.RaiseUiTapped();
            if (_rect != null && !UiMotionPreferences.ReduceMotion)
            {
                _targetScale = PressScale;
                _rect.localScale = _restScale * PressScale;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pointerPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pointerPressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (_button != null && _button.interactable)
                _submitPressedUntil = Time.unscaledTime + 0.12f;
        }

        private bool CanRespond(PointerEventData eventData)
        {
            EnsureInitialized();
            return _button != null && _button.interactable &&
                (eventData == null || eventData.button == PointerEventData.InputButton.Left);
        }

        private void OnDisable()
        {
            _targetScale = 1f;
            _pointerPressed = false;
            _selected = false;
            _submitPressedUntil = 0f;
            if (_rect != null) _rect.localScale = _restScale;
        }
    }
}
