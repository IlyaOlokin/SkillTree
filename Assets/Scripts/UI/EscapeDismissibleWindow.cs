using AudioSystem;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>Attach to the authored root that is active only while its window is shown.</summary>
    [DisallowMultipleComponent]
    public sealed class EscapeDismissibleWindow : MonoBehaviour
    {
        [SerializeField] private UnityEvent closeRequested = new UnityEvent();
        [SerializeField] private GameObject focusOnClose;

        private GameObject _previousSelection;
        private bool _restoreFocus;
        internal long OpenSequence { get; private set; }

        private void OnEnable()
        {
            _restoreFocus = false;
            _previousSelection = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject : null;
            OpenSequence = EscapeWindowController.Register(this);
        }

        private void OnDisable()
        {
            EscapeWindowController.Unregister(this);
            if (!_restoreFocus || EventSystem.current == null) return;
            _restoreFocus = false;
            GameObject target = focusOnClose != null ? focusOnClose : _previousSelection;
            if (target != null && target.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(target);
        }

        internal void Dismiss()
        {
            _restoreFocus = true;
            // A configured callback preserves the owning controller's animation and cleanup.
            if (closeRequested.GetPersistentEventCount() > 0)
                closeRequested.Invoke();
            else
            {
                gameObject.SetActive(false);
                UiAudio.Play(UiAudio.Close);
            }
        }
    }
}
