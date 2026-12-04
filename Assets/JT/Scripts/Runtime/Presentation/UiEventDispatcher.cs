using System;
using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Invokes presentation callbacks independently so a faulty observer cannot
    /// interrupt a UI action or prevent later observers from receiving the event.
    /// </summary>
    internal static class UiEventDispatcher
    {
        internal static void Raise(Action handlers, UnityEngine.Object context)
        {
            if (handlers == null) return;

            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action)callback)(); }
                catch (Exception exception)
                {
                    Debug.LogException(exception, context);
                }
            }
        }

        internal static void Raise<T>(Action<T> handlers, T value, UnityEngine.Object context)
        {
            if (handlers == null) return;

            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action<T>)callback)(value); }
                catch (Exception exception)
                {
                    Debug.LogException(exception, context);
                }
            }
        }
    }
}
