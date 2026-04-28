using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Demo
{
    /// <summary>
    /// Subscribes to <see cref="IPopupService"/> events and renders them as a scrolling text log
    /// in the corner of the screen. Gives the evaluator a window into engine activity
    /// without console-watching.
    /// </summary>
    public sealed class PopupsDemoEventLog : MonoBehaviour
    {
        [SerializeField] private int _maxEntries = 30;
        [SerializeField] private TMP_Text _text;

        private readonly Queue<string> _entries = new Queue<string>();
        private IPopupService _service;

        public void Bind(IPopupService service)
        {
            Unbind();
            _service = service;
            _service.PopupOpened += OnOpened;
            _service.PopupClosed += OnClosed;
            _service.PopupLoadingStarted += OnLoadingStarted;
            _service.PopupLoadingCompleted += OnLoadingCompleted;
            _service.AllPopupsClosed += OnAllClosed;
        }

        public void Unbind()
        {
            if (_service == null) return;
            _service.PopupOpened -= OnOpened;
            _service.PopupClosed -= OnClosed;
            _service.PopupLoadingStarted -= OnLoadingStarted;
            _service.PopupLoadingCompleted -= OnLoadingCompleted;
            _service.AllPopupsClosed -= OnAllClosed;
            _service = null;
        }

        private void OnDestroy() => Unbind();

        private void OnOpened(IPopupHandle h) => Append("Opened", h.Id.Value);
        private void OnClosed(IPopupHandle h) => Append("Closed", h.Id.Value);
        private void OnLoadingStarted(IPopupHandle h) => Append("Loading", h.Id.Value);
        private void OnLoadingCompleted(IPopupHandle h) => Append("Loaded", h.Id.Value);
        private void OnAllClosed() => Append("AllClosed", 0);

        private void Append(string evt, int id)
        {
            var line = $"{DateTime.Now:HH:mm:ss.fff}  {evt,-9}  #{id}";
            _entries.Enqueue(line);
            while (_entries.Count > _maxEntries) _entries.Dequeue();
            if (_text != null) _text.text = string.Join("\n", _entries);
        }

        public void SetTextTarget(TMP_Text text) => _text = text;
    }
}
