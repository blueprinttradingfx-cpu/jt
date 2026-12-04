using System.Collections;
using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Small unscaled-time fade for screen and modal CanvasGroups.
    /// Input ownership changes immediately; only visual alpha is animated.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class CanvasGroupTransition : MonoBehaviour
    {
        private const float DefaultDuration = 0.16f;
        private CanvasGroup _group;
        private Coroutine _routine;
        private bool _hasTarget;
        private bool _targetVisible;

        public bool IsTransitioning => _routine != null;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        public void SetVisible(bool visible)
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();

            if (_hasTarget && _targetVisible == visible &&
                (visible ? _group.alpha >= 0.999f : _group.alpha <= 0.001f))
                return;

            _hasTarget = true;
            _targetVisible = visible;

            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            // Never allow an outgoing screen or modal to keep receiving input.
            _group.interactable = visible;
            _group.blocksRaycasts = visible;

            float targetAlpha = visible ? 1f : 0f;
            if (UiMotionPreferences.ReduceMotion || !gameObject.activeInHierarchy ||
                Mathf.Approximately(_group.alpha, targetAlpha))
            {
                _group.alpha = targetAlpha;
                _routine = null;
                return;
            }

            _routine = StartCoroutine(FadeTo(targetAlpha));
        }

        private IEnumerator FadeTo(float targetAlpha)
        {
            float startAlpha = _group.alpha;
            if (Mathf.Approximately(startAlpha, targetAlpha))
            {
                _group.alpha = targetAlpha;
                _routine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < DefaultDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / DefaultDuration);
                // Smoothstep avoids an abrupt start/stop on short UI transitions.
                t = t * t * (3f - 2f * t);
                _group.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            _group.alpha = targetAlpha;
            _routine = null;
        }

        private void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            // If a screen is disabled mid-fade, do not leave its CanvasGroup at
            // an intermediate alpha when it is enabled again.
            if (_hasTarget && _group != null)
                _group.alpha = _targetVisible ? 1f : 0f;
        }
    }
}
