using System;
using System.Collections.Generic;
using Popups;
using Popups.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace Popups.Editor
{
    /// <summary>
    /// Live runtime introspection of the popup system. Three sections:
    /// active popups, queued popups, event log. Per-popup actions (Ping View / Ping Backdrop /
    /// Close / Cancel) for fast manual testing during development.
    /// <para>
    /// Discovers running services through <see cref="PopupServiceDebugRegistry"/>.
    /// IMGUI-only; no UI Toolkit dependency.
    /// </para>
    /// </summary>
    public sealed class PopupDebugWindow : EditorWindow
    {
        private const int MaxLogEntries = 50;

        private readonly List<EventLogEntry> _log = new List<EventLogEntry>();
        private bool _logPaused;
        private Vector2 _scrollPos;
        private int _selectedServiceIndex;
        private IPopupService _trackedService;
        private readonly HashSet<int> _expandedRows = new HashSet<int>();

        [MenuItem("Window/Popups/Debug Panel")]
        public static void Open()
        {
            var w = GetWindow<PopupDebugWindow>("Popups Debug");
            w.minSize = new Vector2(420, 360);
            w.Show();
        }

        private void OnEnable()
        {
            PopupServiceDebugRegistry.InstancesChanged += OnInstancesChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            BindActiveService();
        }

        private void OnDisable()
        {
            UnbindCurrentService();
            PopupServiceDebugRegistry.InstancesChanged -= OnInstancesChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnInspectorUpdate() => Repaint();   // ~10 Hz refresh

        private void OnInstancesChanged() => BindActiveService();

        private void OnPlayModeChanged(PlayModeStateChange c)
        {
            if (c == PlayModeStateChange.ExitingPlayMode || c == PlayModeStateChange.EnteredEditMode)
            {
                UnbindCurrentService();
                _log.Clear();
            }
        }

        // ── Service binding ────────────────────────────────────────

        private void BindActiveService()
        {
            var instances = PopupServiceDebugRegistry.ActiveInstances;
            if (instances.Count == 0)
            {
                UnbindCurrentService();
                return;
            }
            _selectedServiceIndex = Mathf.Clamp(_selectedServiceIndex, 0, instances.Count - 1);
            var picked = instances[_selectedServiceIndex];
            if (!ReferenceEquals(picked, _trackedService))
            {
                UnbindCurrentService();
                _trackedService = picked;
                _trackedService.PopupOpened += OnPopupOpened;
                _trackedService.PopupClosed += OnPopupClosed;
                _trackedService.PopupLoadingStarted += OnLoadingStarted;
                _trackedService.PopupLoadingCompleted += OnLoadingCompleted;
            }
        }

        private void UnbindCurrentService()
        {
            if (_trackedService == null) return;
            try
            {
                _trackedService.PopupOpened -= OnPopupOpened;
                _trackedService.PopupClosed -= OnPopupClosed;
                _trackedService.PopupLoadingStarted -= OnLoadingStarted;
                _trackedService.PopupLoadingCompleted -= OnLoadingCompleted;
            }
            catch { /* service may already be disposed */ }
            _trackedService = null;
        }

        // ── Event log ──────────────────────────────────────────────

        private void OnPopupOpened(IPopupHandle h) => Log("PopupOpened", h);
        private void OnPopupClosed(IPopupHandle h) => Log("PopupClosed", h);
        private void OnLoadingStarted(IPopupHandle h) => Log("LoadingStarted", h);
        private void OnLoadingCompleted(IPopupHandle h) => Log("LoadingCompleted", h);

        private void Log(string evt, IPopupHandle h)
        {
            if (_logPaused) return;
            _log.Add(new EventLogEntry
            {
                Timestamp = DateTime.Now,
                Event = evt,
                Id = h?.Id.Value ?? 0,
                StateAtFire = h?.State ?? default,
            });
            if (_log.Count > MaxLogEntries) _log.RemoveAt(0);
        }

        // ── OnGUI ──────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawServicePicker();
            EditorGUILayout.Space();

            if (_trackedService == null)
            {
                EditorGUILayout.HelpBox(
                    "No PopupService running. Enter Play Mode and Show a popup.",
                    MessageType.Info);
                return;
            }

            if (!(_trackedService is PopupService concreteService))
            {
                EditorGUILayout.HelpBox(
                    $"Tracked service ({_trackedService.GetType().Name}) doesn't expose a debug snapshot.",
                    MessageType.Warning);
                return;
            }

            var snapshot = concreteService.GetDebugSnapshot();
            DrawHeader(snapshot);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            DrawActiveSection(snapshot);
            EditorGUILayout.Space();
            DrawQueueSection(snapshot);
            EditorGUILayout.Space();
            DrawLogSection();

            EditorGUILayout.EndScrollView();
        }

        private void DrawServicePicker()
        {
            var instances = PopupServiceDebugRegistry.ActiveInstances;
            if (instances.Count == 0)
            {
                EditorGUILayout.LabelField("Service:", "(none)");
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Service:", GUILayout.Width(60));
                var labels = new string[instances.Count];
                for (int i = 0; i < instances.Count; i++)
                    labels[i] = $"#{i}: {instances[i].GetType().Name}";
                int newIdx = EditorGUILayout.Popup(_selectedServiceIndex, labels);
                if (newIdx != _selectedServiceIndex)
                {
                    _selectedServiceIndex = newIdx;
                    BindActiveService();
                }
            }
        }

        private void DrawHeader(IReadOnlyList<PopupDebugInfo> snapshot)
        {
            int loading = 0, active = 0, queued = 0;
            foreach (var p in snapshot)
            {
                if (p.State.IsTerminal()) continue;
                if (p.State == PopupState.Queued) queued++;
                else if (p.State.IsLoading()) loading++;
                else active++;
            }
            EditorGUILayout.LabelField(
                $"Active: {active}   Queued: {queued}   Loading: {loading}",
                EditorStyles.boldLabel);
        }

        private void DrawActiveSection(IReadOnlyList<PopupDebugInfo> snapshot)
        {
            EditorGUILayout.LabelField("ACTIVE POPUPS", EditorStyles.boldLabel);
            int drawn = 0;
            foreach (var p in snapshot)
            {
                if (p.State == PopupState.Queued) continue;
                if (p.State.IsTerminal()) continue;
                DrawPopupRow(p, isQueue: false);
                drawn++;
            }
            if (drawn == 0)
            {
                EditorGUILayout.LabelField("  (none)", EditorStyles.miniLabel);
            }
        }

        private void DrawQueueSection(IReadOnlyList<PopupDebugInfo> snapshot)
        {
            EditorGUILayout.LabelField("QUEUE (priority desc)", EditorStyles.boldLabel);
            int drawn = 0;
            foreach (var p in snapshot)
            {
                if (p.State != PopupState.Queued) continue;
                DrawPopupRow(p, isQueue: true);
                drawn++;
            }
            if (drawn == 0)
            {
                EditorGUILayout.LabelField("  (none)", EditorStyles.miniLabel);
            }
        }

        private void DrawPopupRow(PopupDebugInfo p, bool isQueue)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool expanded = _expandedRows.Contains(p.Id.Value);
                    bool toggled = EditorGUILayout.Foldout(expanded,
                        $"#{p.Id} {p.ControllerType?.Name ?? "?"}    [{p.State}]",
                        toggleOnLabelClick: true);
                    if (toggled != expanded)
                    {
                        if (toggled) _expandedRows.Add(p.Id.Value);
                        else _expandedRows.Remove(p.Id.Value);
                    }
                    GUILayout.FlexibleSpace();

                    if (p.ViewGameObject != null && GUILayout.Button("Ping View", GUILayout.Width(80)))
                    {
                        EditorGUIUtility.PingObject(p.ViewGameObject);
                    }
                    if (p.BackdropGameObject != null && GUILayout.Button("Ping BG", GUILayout.Width(70)))
                    {
                        EditorGUIUtility.PingObject(p.BackdropGameObject);
                    }
                    if (GUILayout.Button(isQueue ? "Cancel" : "Close", GUILayout.Width(60)))
                    {
                        try { p.Handle?.RequestClose(); } catch (Exception ex) { Debug.LogException(ex); }
                    }
                }

                if (_expandedRows.Contains(p.Id.Value))
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        EditorGUILayout.LabelField($"DisplayMode: {p.DisplayMode}    Priority: {p.Priority}");
                        if (!string.IsNullOrEmpty(p.SortingLayer))
                            EditorGUILayout.LabelField($"Sort: {p.SortingLayer}:{p.SortingOrder}");
                        EditorGUILayout.LabelField($"Backdrop: {(p.HasBackdrop ? "yes" : "—")}    " +
                                                   $"ContentBinder: {(p.HasContentBinder ? "yes" : "—")}");
                    }
                }
            }
        }

        private void DrawLogSection()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"EVENT LOG (last {MaxLogEntries})", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                _logPaused = GUILayout.Toggle(_logPaused, "Pause", "Button", GUILayout.Width(60));
                if (GUILayout.Button("Clear", GUILayout.Width(60))) _log.Clear();
            }

            if (_log.Count == 0)
            {
                EditorGUILayout.LabelField("  (no events yet)", EditorStyles.miniLabel);
                return;
            }

            // Newest at bottom. Optional tweak: reverse for newest-on-top.
            for (int i = 0; i < _log.Count; i++)
            {
                var e = _log[i];
                EditorGUILayout.LabelField(
                    $"{e.Timestamp:HH:mm:ss.fff}  {e.Event,-18}  #{e.Id}  ({e.StateAtFire})",
                    EditorStyles.miniLabel);
            }
        }

        // ── Internal types ─────────────────────────────────────────

        private struct EventLogEntry
        {
            public DateTime Timestamp;
            public string Event;
            public int Id;
            public PopupState StateAtFire;
        }
    }
}
