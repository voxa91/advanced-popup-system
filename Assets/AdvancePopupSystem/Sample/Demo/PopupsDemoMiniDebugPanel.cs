using TMPro;
using UnityEngine;

namespace Popups.Sample.Demo
{
    /// <summary>
    /// Live readout of the engine's current queue / active counts. Polls every frame from
    /// <see cref="IPopupService"/>. Useful while spamming popups — proves the queue actually
    /// holds items.
    /// </summary>
    public sealed class PopupsDemoMiniDebugPanel : MonoBehaviour
    {
        private IPopupService _service;
        private TMP_Text _text;

        public void Bind(IPopupService service, TMP_Text textTarget)
        {
            _service = service;
            _text = textTarget;
        }

        private void Update()
        {
            if (_service == null || _text == null) return;

            int active = 0, queued = 0, loading = 0;
            foreach (var h in _service.ActivePopups)
            {
                if (h.State.IsTerminal()) continue;
                if (h.State == PopupState.Queued) queued++;
                else if (h.State.IsLoading()) loading++;
                else active++;
            }
            _text.text = $"Active: {active}   Queued: {queued}   Loading: {loading}";
        }
    }
}
