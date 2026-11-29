using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Input-System-independent receiver for the project's Android Back action.
    /// Connect the Input System PlayerInput "Back" action's performed event to
    /// OnBackPerformed in the Inspector. This keeps the runtime assembly free
    /// of a speculative Input System package reference.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AndroidBackNavigationRelay : MonoBehaviour
    {
        [SerializeField] private ScreenFlowController screenFlow;

        private void Awake()
        {
            if (screenFlow == null)
                screenFlow = ScreenFlowController.Instance;
        }

        public void OnBackPerformed()
        {
            if (screenFlow == null)
                screenFlow = ScreenFlowController.Instance;

            if (screenFlow != null)
                screenFlow.HandleBackNavigation();
        }
    }
}