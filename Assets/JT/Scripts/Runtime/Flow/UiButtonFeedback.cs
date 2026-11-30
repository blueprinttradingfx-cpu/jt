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

        /// <summary>Installs feedback on every Button after runtime layouts have built.</summary>
        public static void AttachToAllButtons()
        {
            Button[] buttons = FindObjectsOfType<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || button.GetComponent<UiButtonFeedback>() != null)
                    continue;
                button.gameObject.AddComponent<UiButtonFeedback>();
            }
        }

        private void Awake()
        {
            _rect = transform as RectTransform;
            _button = GetComponent<Button>();
            _restScale = transform.localScale;
        }

        private void Update()
        {
            if (_rect == null) return;
            float blend = 1f - Mathf.Exp(-ResponseSpeed * Time.unscaledDeltaTime);
            Vector3 target = _restScale * _targetScale;
            _rect.localScale = Vector3.Lerp(_rect.localScale, target, blend);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (CanRespond(eventData)) _targetScale = PressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = 1f;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_button != null && _button.interactable)
                _targetScale = SelectedScale;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _targetScale = 1f;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (_button != null && _button.interactable)
                _targetScale = PressScale;
        }

        private bool CanRespond(PointerEventData eventData)
        {
            return _button != null && _button.interactable &&
                (eventData == null || eventData.button == PointerEventData.InputButton.Left);
        }

        private void OnDisable()
        {
            _targetScale = 1f;
            if (_rect != null) _rect.localScale = _restScale;
        }
    }
}
