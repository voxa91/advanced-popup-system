using System;
using Cysharp.Threading.Tasks;
using Popups.Sample.Controllers;
using Popups.Sample.Mocks;
using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Popups.Sample.Demo
{
    /// <summary>
    /// Single-MonoBehaviour demo for the popup system.
    /// Drop on a GameObject in an empty scene and hit Play — the bootstrap programmatically
    /// builds a Canvas with a control panel, event log, and mini debug panel, instantiates
    /// the popup service, registers the prefabs, and wires buttons to scenario handlers.
    /// <para>
    /// No editor-authored prefabs or scene files required.
    /// </para>
    /// </summary>
    public sealed class PopupsDemoBootstrap : MonoBehaviour
    {
        [SerializeField] private PopupRegistryAsset _registry;

        // Sort orders used by the bring-to-front toggle. Anything below 1500 is below the
        // highest popup (CriticalAlert is at 1000); the toggle button sits above the lifted
        // panel so it stays clickable.
        private const int ControlPanelNormalOrder = 1;
        private const int ControlPanelOnTopOrder = 2000;
        private const int BringToFrontToggleOrder = 2500;

        private PopupService _service;
        private MockCmsService _cms;
        private PopupsDemoEventLog _eventLog;
        private PopupsDemoMiniDebugPanel _miniDebug;
        private int _spamCounter;

        private Canvas _controlPanelCanvas;
        private GameObject _bringToFrontButton;

        private void Start()
        {
            EnsureEventSystem();
            BuildPopupPrefabs();

            // Service: autocreate [Popups] root in DontDestroyOnLoad.
            _service = new PopupService(new PopupServiceConfig()
            {
                Registry = _registry,
            });
            _cms = new MockCmsService();

            // Demo UI canvas (separate from popup root).
            var demoUiGo = SampleUIFactory.MakeRoot("DemoUI", parent: null, sortingOrder: 0);
            DontDestroyOnLoad(demoUiGo);
            BuildDemoUI(demoUiGo.transform);

            // Loading indicator (high sort order, above popups).
            BuildLoadingIndicator();
        }

        private void OnDestroy()
        {
            if (_service != null)
            {
                _service.PopupOpened -= OnPopupOpened;
                _service.AllPopupsClosed -= OnAllPopupsClosed;
                _service.Dispose();
            }
        }

        // ── EventSystem ────────────────────────────────────────────

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            DontDestroyOnLoad(go);
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        // ── One-time prefab construction ───────────────────────────

        private static void BuildPopupPrefabs()
        {
            ConfirmDialogController.SharedPrefab = ConfirmDialogView.BuildPrefab();
            SimplePopupController.SharedPrefab = SimplePopupView.BuildPrefab();
            CriticalAlertController.SharedPrefab = CriticalAlertView.BuildPrefab();
            DailyBannerController.SharedPrefab = DailyBannerView.BuildPrefab();
            AvatarPickerController.SharedPrefab = AvatarPickerView.BuildPrefab();
            NestedParentController.SharedPrefab = NestedParentView.BuildPrefab();
            FallbackPopupController.SharedPrefab = FallbackPopupView.BuildPrefab();
        }

        // ── Loading indicator ──────────────────────────────────────

        private void BuildLoadingIndicator()
        {
            var go = new GameObject("PopupLoadingIndicator");
            DontDestroyOnLoad(go);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = short.MaxValue;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<CanvasGroup>();

            // Backdrop image + spinner.
            var bg = SampleUIFactory.MakePanel(go.transform, "Backdrop",
                new Color(0, 0, 0, 0.4f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.GetComponent<Image>().raycastTarget = true;

            var spinnerGo = new GameObject("Spinner");
            spinnerGo.transform.SetParent(go.transform, false);
            var spinnerRect = spinnerGo.AddComponent<RectTransform>();
            spinnerRect.sizeDelta = new Vector2(64, 64);
            spinnerRect.anchorMin = spinnerRect.anchorMax = new Vector2(0.5f, 0.5f);
            spinnerRect.anchoredPosition = Vector2.zero;
            var spinnerImg = spinnerGo.AddComponent<Image>();
            spinnerImg.color = new Color(1, 1, 1, 0.85f);
            // Simple square as a placeholder spinner — rotates each frame via the indicator script.

            var indicator = go.AddComponent<PopupLoadingIndicator>();
            // Wire references via the public properties (avoids needing a serialized prefab).
            // The CanvasGroup is auto-resolved in Awake. Spinner via reflection-free setter:
            typeof(PopupLoadingIndicator).GetField("_spinner",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(indicator, spinnerRect);

            indicator.ShowAfterSeconds = 0.2f;
            indicator.MinVisibleSeconds = 0.3f;
            indicator.FadeInDuration = 0.15f;
            indicator.FadeOutDuration = 0.2f;
            indicator.SpinnerRpm = 120f;
            indicator.Bind(_service);
        }

        // ── Demo UI ────────────────────────────────────────────────

        private void BuildDemoUI(Transform root)
        {
            SampleUIFactory.MakePanel(root, "DemoBg",
                new Color(0.10f, 0.10f, 0.12f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var title = SampleUIFactory.MakeText(root, "Advance Popup System — Demo", fontSize: 22,
                align: TextAlignmentOptions.Center);
            ((RectTransform)title.transform).anchorMin = new Vector2(0, 0.94f);
            ((RectTransform)title.transform).anchorMax = new Vector2(1, 1f);

            // ── Control panel (left side) ─────────────────────────
            var panel = SampleUIFactory.MakePanel(root, "ControlPanel",
                new Color(0.15f, 0.15f, 0.18f, 1f),
                new Vector2(0, 0), new Vector2(0.30f, 0.94f),
                new Vector2(0, 0), new Vector2(0, 0));

            // Sub-canvas so the control panel's sort order can be swapped at runtime
            // (toggle button raises it above popups; any panel button reverts it).
            _controlPanelCanvas = panel.AddComponent<Canvas>();
            _controlPanelCanvas.overrideSorting = true;
            _controlPanelCanvas.sortingOrder = ControlPanelNormalOrder;
            panel.AddComponent<GraphicRaycaster>();

            float yTop = 1f, btnH = 0.06f, gap = 0.005f;
            int idx = 0;

            void AddScenarioButton(string label, Action handler)
            {
                var btn = SampleUIFactory.MakeButton(panel.transform, label, fontSize: 25);
                var rect = (RectTransform)btn.transform;
                float top = yTop - idx * (btnH + gap) - 0.005f;
                rect.anchorMin = new Vector2(0.05f, top - btnH);
                rect.anchorMax = new Vector2(0.95f, top);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                btn.onClick.AddListener(() =>
                {
                    _controlPanelCanvas.sortingOrder = ControlPanelNormalOrder;
                    SafeRun(handler, label);
                });
                idx++;
            }

            AddScenarioButton("1. Show Toast",          ShowToastScenario);
            AddScenarioButton("2. Show Confirm",        ShowConfirmScenario);
            AddScenarioButton("3. Spam Mixed Priority", ShowSpamScenario);
            AddScenarioButton("4. OnTopHide Alert",     ShowCriticalAlertScenario);
            AddScenarioButton("5. Remote Content",      ShowRemoteContentScenario);
            AddScenarioButton("6. Failing + Fallback",  ShowFailingScenario);
            AddScenarioButton("7. Show Nested",         ShowNestedScenario);
            AddScenarioButton("8. Close All",           ShowCloseAllScenario);

            // ── Event log (right side, top) ───────────────────────
            var logPanel = SampleUIFactory.MakePanel(root, "EventLogPanel",
                new Color(0.08f, 0.08f, 0.10f, 1f),
                new Vector2(0.31f, 0.30f), new Vector2(1f, 0.94f),
                new Vector2(0, 0), new Vector2(0, 0));

            SampleUIFactory.MakeText(logPanel.transform, "Event Log", fontSize: 24)
                .alignment = TextAlignmentOptions.TopLeft;
            var logTextHolder = SampleUIFactory.MakePanel(logPanel.transform, "LogTextArea",
                new Color(0, 0, 0, 0),
                new Vector2(0, 0), new Vector2(1, 0.93f),
                new Vector2(0, 0), new Vector2(0, 0));
            var logText = SampleUIFactory.MakeText(logTextHolder.transform, "(no events yet)", fontSize: 22);
            logText.alignment = TextAlignmentOptions.BottomLeft;
            logText.color = new Color(0.85f, 0.85f, 0.85f, 1f);

            _eventLog = gameObject.AddComponent<PopupsDemoEventLog>();
            _eventLog.SetTextTarget(logText);
            _eventLog.Bind(_service);

            // ── Mini debug panel (right side, bottom) ─────────────
            var debugPanel = SampleUIFactory.MakePanel(root, "DebugPanel",
                new Color(0.08f, 0.08f, 0.10f, 1f),
                new Vector2(0.31f, 0), new Vector2(1f, 0.29f),
                new Vector2(4, 8), new Vector2(-8, -4));

            SampleUIFactory.MakeText(debugPanel.transform, "Engine State", fontSize: 24)
                .alignment = TextAlignmentOptions.TopLeft;
            var stateText = SampleUIFactory.MakeText(debugPanel.transform, "Active: 0  Queued: 0  Loading: 0",
                fontSize: 26, align: TextAlignmentOptions.Midline);

            _miniDebug = gameObject.AddComponent<PopupsDemoMiniDebugPanel>();
            _miniDebug.Bind(_service, stateText);

            // Hint at the bottom of the debug panel.
            var hint = SampleUIFactory.MakeText(debugPanel.transform,
                "<i>Open Window > Popups > Debug Panel for full introspection.</i>",
                fontSize: 21);
            hint.alignment = TextAlignmentOptions.Bottom;
            hint.color = new Color(0.6f, 0.6f, 0.6f, 1f);

            BuildBringToFrontToggle(root);
        }

        // ── Bring-to-front toggle ──────────────────────────────────

        /// <summary>Small top-left button that lifts the control panel above active popups so
        /// the user can spawn another popup. Visible only while at least one popup is open.</summary>
        private void BuildBringToFrontToggle(Transform root)
        {
            var go = new GameObject("BringToFrontToggle");
            go.transform.SetParent(root, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(48, 48);
            rect.anchoredPosition = new Vector2(8, -8);

            // Own canvas so the button always sits above popups regardless of panel state.
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = BringToFrontToggleOrder;
            go.AddComponent<GraphicRaycaster>();

            var img = go.AddComponent<Image>();
            img.color = new Color(0.20f, 0.40f, 0.65f, 0.95f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => _controlPanelCanvas.sortingOrder = ControlPanelOnTopOrder);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "↑";
            tmp.fontSize = 32;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;

            go.SetActive(false);
            _bringToFrontButton = go;

            _service.PopupOpened += OnPopupOpened;
            _service.AllPopupsClosed += OnAllPopupsClosed;
        }

        private void OnPopupOpened(IPopupHandle _)
        {
            if (_bringToFrontButton != null) _bringToFrontButton.SetActive(true);
        }

        private void OnAllPopupsClosed()
        {
            if (_bringToFrontButton != null) _bringToFrontButton.SetActive(false);
            if (_controlPanelCanvas != null) _controlPanelCanvas.sortingOrder = ControlPanelNormalOrder;
        }

        // ── Scenario implementations ──────────────────────────────

        private void ShowToastScenario()
        {
            _service.Show(PopupRequest.For<SimplePopupController, SimplePopupParams>(
                    new SimplePopupParams("Saved! (toast)"))
                .OnTopShowPrevious()   // doesn't block other popups
                .Build());
        }

        private void ShowConfirmScenario()
        {
            ShowConfirmAsync().Forget();
        }

        private async UniTaskVoid ShowConfirmAsync()
        {
            var handle = _service.Show(
                PopupRequest.For<ConfirmDialogController, ConfirmDialogParams, ConfirmResult>(
                    new ConfirmDialogParams("Delete this save?",
                        "This action can't be undone.", "Delete", "Cancel"))
                    .AsModal()
                    .Build());
            var result = await handle.Completion;
            if (result.HasValue)
                Debug.Log($"[Demo] Confirm result: {result.Value}");
        }

        private void ShowSpamScenario()
        {
            // 5 popups, mixed priorities — engine processes high → low.
            int[] priorities = { 1, 5, 3, 10, 2 };
            for (int i = 0; i < priorities.Length; i++)
            {
                int batchId = ++_spamCounter;
                int p = priorities[i];
                _service.Show(PopupRequest.For<SimplePopupController, SimplePopupParams>(
                        new SimplePopupParams($"Spam #{batchId} (priority {p})"))
                    .WithPriority(p)
                    .Build());
            }
        }

        private void ShowCriticalAlertScenario()
        {
            _service.Show(PopupRequest.For<CriticalAlertController>()
                .OnTopHidePrevious()
                .AsHardModal()
                .Build());
        }

        private void ShowRemoteContentScenario()
        {
            _service.Show(PopupRequest.For<DailyBannerController>()
                .WithContentBinder(new DailyBannerContentBinder(_cms))
                .OnTopShowPrevious()
                .AsModal()
                .Build());
        }

        private void ShowFailingScenario()
        {
            // Primary always fails; fallback opens after.
            var fallbackReq = PopupRequest.For<FallbackPopupController>()
                .AsModal()
                .Build();

            var policy = new LoadPolicy
            {
                MaxRetries = 1,
                RetryDelay = RetryDelayStrategy.Constant(TimeSpan.FromMilliseconds(300)),
                Fallback = fallbackReq,
                OnFailure = f => Debug.LogWarning($"[Demo] Primary failed: {f.Exception.Message}"),
            };

            // Use a one-off failing source via WithAssetSource to override the controller's provider.
            var failingSource = new FailingDemoAssetSource();
            _service.Show(PopupRequest.For<SimplePopupController, SimplePopupParams>(
                    new SimplePopupParams("(never visible)"))
                .WithAssetSource(failingSource)
                .WithLoadPolicy(policy)
                .Build());
        }

        private void ShowNestedScenario()
        {
            _service.Show(PopupRequest.For<NestedParentController>()
                .AsModal()
                .Build());
        }

        private void ShowCloseAllScenario()
        {
            _service.CloseAllAsync().Forget();
        }

        // ── Helpers ───────────────────────────────────────────────

        private static void SafeRun(Action a, string scenarioLabel)
        {
            try { a(); }
            catch (Exception ex) { Debug.LogException(new Exception($"Scenario '{scenarioLabel}' threw", ex)); }
        }

        /// <summary>Always-failing source for the fallback demo.</summary>
        private sealed class FailingDemoAssetSource : IPopupAssetSource
        {
            public UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, System.Threading.CancellationToken ct)
            {
                throw new InvalidOperationException("Demo: simulated asset failure.");
            }
        }
    }
}
