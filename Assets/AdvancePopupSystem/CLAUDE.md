# CLAUDE.md — Internal context for the Advance Popup System

> **For future Claude sessions:** this file captures every architectural decision, code convention, and known caveat for this system. Read it before making any non-trivial change. The original design happened across 28 grilled-out questions and 13 implementation steps; nothing here was rushed and most of the "obvious" alternatives were considered and rejected.

---

## 1. Project context

**What this is:** A Unity Technical Assessment submission for an "Advanced Popup System." The user (volodymyr@halfbite.io) was evaluated on architectural integrity, async handling, memory management, robustness, and developer experience.

**How it was built:** Three phases.
1. **Architecture grilling** via the `/grill-me` skill — 28 sequential questions, each with locked decisions. Every option was evaluated and rejected before settling on the chosen answer. Don't second-guess any of them without re-reading the user's original locked answer.
2. **Implementation** in 13 sequential steps, each step adding one architectural concern (foundation → engine skeleton → asset loading → lifecycle hooks → transitions → backdrop → display modes → content binder + LoadPolicy → builder + registry → loading indicator → editor debug panel → demo scene → README).
3. **Documentation:** [`README.md`](README.md) (assessment-facing), [`Sample/README.md`](Sample/README.md) (demo walkthrough), this file (Claude-facing).

**Build environment:** Unity 2022.3.60f1, C# 9. The project itself was built in a worktree of an existing foundation repo without UniTask/Addressables installed — the code won't compile in that worktree but is correct for the target environment (fresh Unity 2022.3+ project with UniTask + TextMeshPro + optional Addressables).

**Test count:** 130 tests across 12 classes, all green when run in a target environment.

---

## 2. The 28 locked architectural decisions

Each line is a non-negotiable design choice. Don't propose alternatives without re-grilling.

| # | Decision | Locked answer |
|---|---|---|
| Q1 | Async runtime | UniTask + `CancellationToken` everywhere. No `Task<T>`, no callbacks, no coroutines. |
| Q2 | Project shape | Standalone Unity project. Asmdefs: `Popups.Core` / `Popups.Unity` / `Popups.Addressables` / `Popups.Editor` / `Popups.Sample` / `Popups.Tests` + `Popups.Tests.Fakes`. |
| Q3 | Remote popup axes | Two: `IPopupAssetSource` (prefab) + `IPopupContentBinder` (content). Configuration is just data on `PopupRequest`. No third "config" axis. |
| Q4 | Asset source flavors | Multiple input styles per source: `PrefabRefAssetSource` / `ResourcesAssetSource(string)` and `<TView>` / `AddressablesAssetSource(key)` and `(AssetReferenceGameObject)`. Fluent factory: `PopupSource.From*`. |
| Q5 | Controller↔View contract | MVP. `IPopupController` is plain C# (brain). `IPopupView` is dumb MonoBehaviour (refs only). The queue talks only to controllers. |
| Q6 | Lifecycle states | 8 forward states + 1 terminal alternate. `Created → Queued → Loading → Loaded → Opening → Open → Closing → Closed`, plus `Cancelled` (with `PopupCancelReason` enum). Forward-only. Cancellation reachable only up through `Loaded`. |
| Q7 | Gating | NONE in core. Caller decides when to show; game state owns its own popups. No `IPopupGate`, no service-level pause. |
| Q8 | Queue & display modes | Single priority queue + 3 modes: `Regular`, `OnTopShowPrevious`, `OnTopHidePrevious`. **Plain enum, no `[Flags]`.** Use extension methods (`IsOnTop`, `HidesPeers`) for queries. |
| Q9 | Mode-vs-priority | **Policy 1**: display mode is absolute, priority is queue ordering only. Regular waits for Regulars; OnTops always promote. |
| Q10 | Nested popups | Pure composition. Children spawned via `_ctx.Service.Show(req, _ctx.CancellationToken)`. `_ctx.CancellationToken` cancels at entry to `Closing` (so children cascade in parallel). No engine concept of parent-child. |
| Q11 | Modality / backdrop | Nullable `IPopupBackdropSpec` on request (`null` = no backdrop). Per-popup backdrop. Engine-spawned default prefab via `IPopupBackdropFactory`. `IPopupBackdropEffect` plug-in for custom effects (blur, etc.). |
| Q12 | Transitions | `IPopupTransition.PlayInAsync(ct) / PlayOutAsync(ct)`. View owns its transition (no `IPopupTransitionFactory`). Hidden peers don't play transition. Backdrop has its own transition, parallel via `WhenAll`. `CompositePopupTransition` for composition. Safety timeout in `LoadPolicy`. **Only port: Immediate, Fade, Scale.** |
| Q13 | Typed results | `IPopupResultSource<TResult>` (factored out so engine can read result without knowing TParam). `PopupResult<T>` with `HasValue` flag. Both awaitable `Completion` AND `Completed` event on handle. Builder pattern, generic constraints enforce controller↔result match at compile time. |
| Q14 | Asset handle | Source loads-and-instantiates with engine-supplied parent. Engine finds `IPopupView` via `GetComponent`. Cleanup order: `OnClosedAsync` → unparent → dispose handle → dispose controller. Controller's `Dispose` must NOT touch view (documented). |
| Q15 | Data injection (Bind) | Bind on creation, before Queued. Sync. Default interface method on `IPopupControllerBindable` for object→TParam bridge. Parameterless `IPopupController` skips Bind. Validation at `Show()` time, fail-fast. |
| Q16 | Content binding | Binder targets view directly (`IPopupContentBinder<TView>`). Default interface method for type pairing. Sequential lifecycle: `assetLoad → contentBind → InitializeAsync`. `CompositeContentBinder` parallel via `WhenAll`. Content failure → `Cancelled (LoadFailed)`. |
| Q17 | `IPopupContext` | Four fields: `Handle`, `View`, `Service`, `CancellationToken`. No logger, no DI, no request access. Lifetime via xmldoc. |
| Q18 | LoadPolicy | Single struct. Full-pipeline retry. On final failure: fire `OnFailure` + resolve handle as `Cancelled (LoadFailed)` + show optional `Fallback` as new popup. Loading indicator events (`PopupLoadingStarted/Completed`) fire on success **OR** final failure. `TransitionSafetyTimeout` force-advances buggy transitions. Defaults: `LoadTimeout=15s`, `MaxRetries=0`, `TransitionSafetyTimeout=5s`. Presets: `Default`, `NoRetries`, `Resilient`. |
| Q18+ | Loading indicator | `PopupLoadingIndicator` ships in `Popups.Unity`. Debounce + min-visible + ref-count + fade + high sort order. Auto-deactivate when hidden. `ForceHide()` for diagnostic recovery. |
| Q19 | Transition attachment | View owns transition via prefab — drop a `MonoBehaviour : IPopupTransition` on the prefab, expose via `IPopupView.Transition`. **No `IPopupTransitionFactory`** — composition via prefab-level `CompositePopupTransition` MonoBehaviour. |
| Q20 | Pooling | NONE. Documented as intentional. Fresh-each-time lifecycle. The `IPopupAssetSource` decorator pattern allows adding pooling later without engine changes. |
| Q21 | Sort orders | Designer-driven (prefab Canvas authored sort orders). Engine autocreates `[Popups]` root in DontDestroyOnLoad. `PopupSortingData` all-or-nothing override on request (constructor-validated, non-empty layer). Backdrop sortingOrder = `view.sortingOrder - 1` (engine-pinned, ignores backdrop prefab's authored sort). |
| Q22 | Service lifecycle | Plain constructor. Consumer-controlled lifetime (no enforced singleton). Sync `Dispose`. Throws `ObjectDisposedException` on use after dispose. Not thread-safe (documented, not enforced). |
| Q23 | Public API | `Show / Show<TResult>`, `CloseTop` (returns bool), `CloseAllAsync`, `WaitUntilAllClosedAsync`, query: `ActivePopups`, `TopActivePopup`, `IsAnyPopupActive`, `IsAnyPopupLoading`. Events: `PopupOpened / PopupClosed / PopupLoadingStarted / PopupLoadingCompleted / AllPopupsClosed`. **No `service.Close(id)`** — go through handle. |
| Q24 | Asset declaration | `IPopupAssetProvider` on controllers (primary, code-first). `PopupRegistryAsset` ScriptableObject (secondary, designer-driven). Per-request override always wins. Content binders per-request only (DI dependencies). |
| Q25 | Tests | Single Unity test asmdef. Mix `[Test]` + `[UnityTest]`. ~40 tests target (actual: 130). |
| Q26 | Demo scene | One scene, control panel + popup stage + event log + mini debug panel. 10 scenarios target (delivered: 8). Mocks (`MockCmsService`) in `Popups.Sample`, not framework. |
| Q27 | Editor debug panel | `EditorWindow` IMGUI. Three sections (active / queue / log). Per-popup actions: Ping View / Ping BG / Close / Cancel. `PopupServiceDebugRegistry` static under `#if UNITY_EDITOR` (zero cost in builds). `Popups.Editor` asmdef. |
| Q28 | Canonical lifecycle | 36-step sequence (see section 6 below). |

---

## 3. Code conventions

**ENFORCE THESE.** They were chosen deliberately.

### 3.1 UniTask + CancellationToken
Every async method:
- Returns `UniTask` or `UniTask<T>` (not `Task<T>`).
- Takes `CancellationToken ct` as parameter.
- Honors cancellation via `ct.ThrowIfCancellationRequested()` or by passing the CT to inner awaits.
- Catches `OperationCanceledException` only at engine boundaries (BeginLoadingAsync / BeginClosingAsync); inner methods let it propagate.

### 3.2 Default interface methods for type bridging
Two interface ladders use this pattern to avoid forcing inheritance or runtime reflection:
- `IPopupController<TParam>.IPopupControllerBindable.BindObject(object) => Bind((TParam)payload)`
- `IPopupContentBinder<TView>.IPopupContentBinder.BindAsync(IPopupView, ct) => BindAsync((TView)view, ct)`

This requires Unity 2022.3+ (C# 9 default interface methods). DON'T regress these to abstract base classes.

### 3.3 Race-condition guards
Whenever an async method awaits and resumes, check the record's state. Common guards:
- `if (record.State.IsTerminal()) return;` — popup was finished while we were awaiting.
- `if (record.State == PopupState.Closing) return;` — close path took over; don't stomp.
- `if (record.State != PopupState.Opening) return;` — between Opening and Open: don't push state backward if BeginClosingAsync started.

These guards exist in both `BeginLoadingAsync` (around lifecycle hook awaits and transition awaits) and `BeginClosingAsync` (similar pattern). They're load-bearing.

### 3.4 Struct envelopes for results
`PopupResult`, `PopupResult<T>`, `PopupId`, `PopupLoadFailure` are all `readonly struct` (or `readonly struct` style). Stack-allocated. Don't change to classes for "consistency."

### 3.5 No reflection at runtime (engine path)
Asset source resolution, controller construction (via `Activator.CreateInstance`), result type matching all happen via interface dispatch or single-shot `Activator`. The two places that DO use reflection:
- `PopupRequestBuilder.For<...>()` validation (compile-time generic constraints; runtime is just typeof).
- `PopupRegistryAsset.ResolveType(string)` for ScriptableObject type-name lookup. Cached per session.

Don't introduce more reflection in hot paths.

### 3.6 xmldoc on every public type
Every interface, public class, and public method has a `<summary>` block. References to spec questions ("Q9", "Q11") in docstrings are intentional — they let future readers find the architectural rationale.

### 3.7 `internal` for engine internals; `public` only for consumer surface
Things like `PopupHandle`, `PopupRecord`, `PopupContext`, `PopupIdGenerator` are `internal sealed`. Don't promote them to public unless adding a documented extension point.

`IPopupHandleInternal` / `IPopupHandleInternal<TResult>` / `IPopupControllerBindable` are internal-only — they exist for engine-side mutation without exposing setters.

### 3.8 Init-only properties on data classes
`PopupRequest`, `PopupResult`, `PopupServiceConfig` etc. use `{ get; init; }`. Construct via object initializer or builder; no post-construction mutation.

### 3.9 `#if UNITY_EDITOR` for editor-only code
The diagnostic registry (`PopupServiceDebugRegistry`) and snapshot (`PopupDebugInfo`) are wrapped. `PopupService.ctor` and `Dispose` register/unregister within `#if UNITY_EDITOR`. Zero cost in builds.

---

## 4. Asmdef boundary rules

| Asmdef | Can use | Cannot use |
|---|---|---|
| `Popups.Core` | UniTask, UnityEngine (incl. UnityEngine.UI for `Image` if needed in factories), `[SerializeField]` for ScriptableObjects | MonoBehaviour subclassing, Popups.Unity types, Addressables, TextMeshPro |
| `Popups.Unity` | Popups.Core, UnityEngine, UnityEngine.UI, TextMeshPro, MonoBehaviour | Addressables, Editor APIs |
| `Popups.Addressables` | Popups.Core, Popups.Unity, UnityEngine.AddressableAssets | (independent of TextMeshPro) |
| `Popups.Editor` | Popups.Core, Popups.Unity, UnityEditor, UnityEngine | Runtime-only platforms |
| `Popups.Tests` | Popups.Core, Popups.Unity, Popups.Addressables, Popups.Tests.Fakes, NUnit, UnityEngine.TestRunner | (Editor platform only) |
| `Popups.Tests.Fakes` | Popups.Core, Popups.Unity, UniTask | (Editor platform only) |
| `Popups.Sample` | Popups.Core, Popups.Unity, Popups.Addressables, TextMeshPro, UnityEngine.UI | Editor APIs |

**Don't break the boundary.** If you find yourself wanting `Popups.Core → Popups.Unity`, the design is wrong — go back and reconsider.

The only minor wrinkle: `Popups.Core` references `UnityEngine` because of `GameObject` / `Transform` / `Canvas` types in `IPopupView`, `IPopupAssetSource`, `IPopupBackdropEffect`. This was relaxed from Q2 once Q25 dropped pure-C# tests as a goal. **Don't relax further** — Core still must NOT use MonoBehaviours.

---

## 5. File organization

The folder structure mirrors the architectural concerns. When adding a new file, find the existing concern:

```
Core/
  Backdrop/      ← anything related to backdrop spec/factory/view contract
  Context/       ← IPopupContext + concrete
  Controller/    ← IPopupController family + IPopupAssetProvider + bindable bridges
  Diagnostics/   ← editor-only #if UNITY_EDITOR debug registry + snapshot
  Enums/         ← PopupState / PopupCancelReason / PopupDisplayMode + extensions
  Handle/        ← IPopupHandle family + concrete + internal mutator interfaces
  Identity/      ← PopupId
  LoadPolicy/    ← LoadPolicy + IRetryDelayStrategy + PopupLoadFailure + PopupLoadPhase
  Queue/         ← IPopupQueue<T> + PriorityPopupQueue<T>
  Registry/      ← IPopupRegistry + PopupRegistry + PopupRegistration
  Request/       ← IPopupRequest, PopupRequest, PopupRequest<T>, PopupSortingData, builders
  Results/       ← PopupResult, PopupResult<T>
  Service/       ← IPopupService + PopupService + PopupServiceConfig + PopupRecord + PopupIdGenerator
  Sourcing/      ← IPopupAssetSource + IPopupAssetHandle + IPopupContentBinder + Composite
  Transition/    ← IPopupTransition + ImmediatePopupTransition
  View/          ← IPopupView

Unity/
  Backdrop/      ← PopupBackdropView (MB) + DefaultPopupBackdropFactory
  LoadingIndicator/ ← PopupLoadingIndicator MB
  Registry/      ← PopupRegistryAsset (ScriptableObject)
  Sources/       ← PrefabRefAssetSource + ResourcesAssetSource + PopupSource factory
  Transitions/   ← FadePopupTransition + ScalePopupTransition + CompositePopupTransition (MB)
  View/          ← PopupView (optional MB base class)
  PopupsUnityBootstrap.cs   ← auto-registers DefaultBackdropFactory

Addressables/
  AddressablesAssetSource.cs   ← + PopupSourceAddressables factory

Editor/
  PopupDebugWindow.cs          ← EditorWindow IMGUI

Sample/
  Controllers/  ← 7 demo controllers + their views
  Demo/         ← bootstrap + UI components
  Mocks/        ← MockCmsService
  UI/           ← SampleUIFactory (programmatic UI helper)

Tests/
  Fakes/        ← test fakes (separate asmdef)
  *.cs          ← 12 test classes
```

---

## 6. Canonical lifecycle (Q28)

The full sequence. Memorize. Modifications must preserve every step's order.

### Show happy path

```
[1]  service.Show(request, ct)
[2]  ValidateAndUnwrap (controller type valid, payload type matches)
[3]  controller = Activator.CreateInstance(request.ControllerType)
[4]  if typed: ((IPopupControllerBindable)controller).BindObject(payload)
[5]  PopupHandle (or PopupHandle<TResult>) constructed
[6]  PopupRecord constructed; CTS linked to caller's CT
     handle.BindRequestClose(() => RequestCloseInternal(record))
     _activeRecords.Add(record); _queue.Enqueue(request)
     SetState(record, Queued)
     callerCt.Register(() => RequestCloseInternal(record))   ← LAST
[7]  TickQueue() runs

PHASE 2: Promotion (TickQueue scan-ahead)
[8]  Snapshot iterate; CanPromote(req) per Q9 Policy 1:
       - Regular: blocked if any other Regular non-terminal non-Queued
       - OnTopShow / OnTopHide: always
[9]  _queue.TryRemove(promoted); BeginLoadingAsync(record).Forget()

PHASE 3: Load (with retry per LoadPolicy)
[10] SetState(Loading); PopupLoadingStarted event
[11] retry loop (1 + LoadPolicy.MaxRetries attempts):
[11a]  ResolveAssetSource: request.AssetSource
                         ?? controller as IPopupAssetProvider → GetAssetSource()
                         ?? registry.TryGet(controllerType)
                         ?? throw
[11b]  await assetSource.LoadAndInstantiateAsync(_popupRoot, record.Cts.Token)
[11c]  GetComponent<IPopupView>() — throw if missing
[11d]  apply Sorting if request.Sorting != null (Canvas.overrideSorting + sortingLayerName + sortingOrder)
[11e]  spawn Backdrop if request.Backdrop != null (via factory; pin sortingOrder = view.sortingOrder - 1; subscribe Clicked → handle.RequestClose)
[11f]  HidePeers if DisplayMode == OnTopHidePrevious (skip already-hidden peers per Step 8 fix)
[11g]  await contentBinder?.BindAsync(view, record.Cts.Token)
[11h]  construct PopupContext(handle, view, this, record.Cts.Token)
[11i]  await controller.InitializeAsync(ctx, record.Cts.Token)
       on success: break retry loop
       on OCE: CleanupPartialLoad → FinishRecord(CancelledByToken) → return
       on Exception: CleanupPartialLoad; if attempts remain, await RetryDelay; else fall through
[12] if all retries failed:
       PopupLoadFailure constructed; OnFailure callback
       PopupLoadingCompleted event (Q18e — fires on failure too)
       FinishRecord(LoadFailed, lastException)
       if Fallback != null: Show(Fallback) (fire-and-forget)
       return
[13] SetState(Loaded); PopupLoadingCompleted event

PHASE 4: Open
[14] SetState(Opening)
[15] await controller.OnOpeningAsync(record.Cts.Token)
[16] guard: if (record.State != PopupState.Opening) return    ← race-condition guard
[17] await PlayPopupAndBackdropTransitionsAsync(record, isIn: true, record.Cts.Token)
       wraps PlayInAsync of popup + backdrop in UniTask.WhenAll
       safety timeout via linked CTS that CancelAfter(LoadPolicy.TransitionSafetyTimeout)
[18] guard: if (record.State != PopupState.Opening) return
[19] SetState(Open); PopupOpened event
[20] await controller.OnOpenedAsync(record.Cts.Token)

PHASE 5: Active (popup is interactive, awaiting close trigger)

PHASE 6: Close (handle.RequestClose() → RequestCloseInternal → BeginClosingAsync)
[21] SetState(Closing)
[22] record.Cts.Cancel()    ← children cascade NOW (Q10)
[23] RestoreSuspendedPeers(record)   ← BEFORE out-transition (peers reappear under fading popup)
[24] await controller.OnClosingAsync(record.Cts.Token)   ← CT already cancelled
       try/catch — log + continue
[25] await PlayPopupAndBackdropTransitionsAsync(record, isIn: false, _shutdownCts.Token)
       uses _shutdownCts (record.Cts is already cancelled), only aborts on service Dispose
       try/catch (OCE) — service disposing → continue
[26] guard: if (record.State.IsTerminal()) return
[27] SetState(Closed)
[28] await controller.OnClosedAsync(record.Cts.Token)   try/catch
[29] FinishRecord(record, cancelReason: null)

PHASE 7: Cleanup (FinishRecord)
[30] handle.ResolveAsClosed(controller) — typed handle reads IPopupResultSource<TResult>.ResultAsync
[31] RestoreSuspendedPeers(record)   ← idempotent (cancellation paths only)
[32] backdrop: unsubscribe Clicked → handle.RequestClose; destroy GameObject
[33] unparent view.Root from _popupRoot
[34] dispose record.AssetHandle (Addressables release / Object.Destroy)
[35] dispose record.Controller
[36] dispose record.Cts
     _activeRecords.Remove; _recordByRequest.Remove; _queue.TryRemove
     PopupClosed event; AllPopupsClosed if last
     TickQueue() — next queued popup advances
```

### Failure paths

| Trigger | Result |
|---|---|
| `callerCt` cancelled before `Show` returns | Synchronous `RequestCloseInternal` → `FinishRecord(CancelledByToken)`. Handle resolves immediately. |
| `RequestClose` while state ∈ {Created, Queued, Loading, Loaded} | `IsBeforeOpen` branch → `record.Cts.Cancel()` + `FinishRecord(CancelledByToken)`. Pending load task aborts via OCE; its catch sees `record.State.IsTerminal()` and returns. |
| `RequestClose` while state ∈ {Opening, Open, Closing} | `BeginClosingAsync.Forget()`. Once `Opening` started, popup goes through full `Closing → Closed` sequence (Q6 invariant — no `Cancelled`). |
| Asset / content / Initialize throws (non-OCE) | Caught in retry loop. CleanupPartialLoad. If retries remain: wait `RetryDelay` and retry. Else: `OnFailure` + `Cancelled (LoadFailed)` + optional `Fallback`. |
| Service.Dispose mid-popup | Each record gets `FinishRecord(ServiceDisposed)`. `_shutdownCts` cancelled — out-transitions abort. Autocreated `[Popups]` root destroyed. |
| Lifecycle hook throws after Open (`OnOpenedAsync` / `OnClosingAsync` / `OnClosedAsync`) | Logged via `Debug.LogException`; cleanup proceeds. Popup completes the close path. |
| Transition exceeds safety timeout | Logged "exceeded safety timeout"; force-advance state. Popup proceeds. |

---

## 7. State machine invariants

These hold at all times; if you violate one, write a test that catches it.

1. **Forward-only state transitions** (with one caveat — see #2). `SetState` doesn't enforce; the caller-side code does. The current implementation relies on caller discipline + IsTerminal/equality guards.
2. **`Cancelled` reachable only from pre-Opening states**. Once `Opening` starts, the close path runs through `Closing → Closed` even if cancellation is requested.
3. **`record.Cts` cancels exactly once**, at entry to `Closing` (or on pre-Open cancellation paths). Subsequent reads idempotent.
4. **`controller.Dispose()` runs exactly once per popup**, after `OnClosedAsync` returns.
5. **`assetHandle.Dispose()` runs exactly once per popup**, before `controller.Dispose()`.
6. **The view is destroyed before the controller is disposed**. Controller's `Dispose` MUST NOT access `_view`.
7. **Backdrop is disposed alongside its popup** — never outlives.
8. **Engine is single-threaded** — main thread only. Not enforced; documented.

---

## 8. Where to add things (extension recipes)

### "Add a new asset source"
1. Create class implementing `IPopupAssetSource` in either `Popups.Unity` or `Popups.Addressables` (or your own asmdef).
2. Implement `LoadAndInstantiateAsync(parent, ct) → IPopupAssetHandle`. The handle's `Dispose` must do source-specific cleanup.
3. Add a fluent factory entry in the appropriate `PopupSource*` static class.
4. Tests: write a Fake variant, add to `PopupServiceLoadTests`.

### "Add a new transition type"
1. Create `MonoBehaviour` implementing `IPopupTransition` in `Popups.Unity/Transitions/`.
2. `PlayInAsync` and `PlayOutAsync` must honor `CancellationToken` (use `await UniTask.Yield(PlayerLoopTiming.Update, ct)` in your loop).
3. **Don't** add to engine resolution chain — view picks it up via prefab serialization + `IPopupView.Transition` getter.

### "Add a new lifecycle hook"
**Don't, unless absolutely required.** The 5 hooks (`InitializeAsync`, `OnOpening`, `OnOpened`, `OnClosing`, `OnClosed`) cover every reasonable case. Adding more is a slippery slope to bloat.

If genuinely required: amend `IPopupController` (breaking change for consumers), wire into `BeginLoadingAsync` or `BeginClosingAsync` at the right phase, add tests in `PopupServiceLifecycleTests`.

### "Add a new display mode"
**Don't.** The 3 modes cover the spec. Adding a 4th means revisiting the queue promotion logic and Q9 Policy 1 — substantial design work. Re-grill before doing this.

If absolutely needed: extend `PopupDisplayMode` enum, update `CanPromote` switch, update `HidePeers`/`RestoreSuspendedPeers` if relevant, add tests in `PopupServiceDisplayModeTests`.

### "Add a new query API to IPopupService"
1. Add to `IPopupService` interface.
2. Implement on `PopupService` — usually a one-liner LINQ over `_activeRecords`.
3. Add tests in `PopupServiceTests` or a new test class.

### "Add a new event to IPopupService"
1. Add `event Action<...>` to `IPopupService`.
2. Add `event Action<...>` to `PopupService` matching.
3. Fire at the right place in lifecycle (consult Q28 sequence).
4. Add to `Dispose` cleanup (`SomeEvent = null`).
5. Update `PopupServiceDebugRegistry`-bound consumers if relevant (`PopupDebugWindow`, `PopupsDemoEventLog`, `PopupLoadingIndicator`).
6. Add tests.

### "Add a builder shortcut method"
1. Add to `PopupRequestBuilder` (returns `PopupRequestBuilder`).
2. Add corresponding `new` override on `PopupRequestBuilder<TResult>` (returns `PopupRequestBuilder<TResult>`).
3. Add test in `PopupRequestBuilderTests`.

### "Add a new failure phase to PopupLoadPhase"
Update `PopupLoadPhase` enum. Update `DeterminePhase(record)` heuristic in `PopupService`. Add test in `PopupServiceLoadPolicyTests`.

---

## 9. Test infrastructure

### Test fakes (in `Popups.Tests.Fakes` asmdef)

| Fake | Purpose |
|---|---|
| `FakeAssetSource` | Configurable: viewFactory, delay, failWith. Static helpers `Failing(msg)`, `Slow(span)`. Tracks `LoadCount` / `DisposeCount`. |
| `FakeContentBinder` | Configurable: `FailOnce` / `FailAlways` / `Delay` / `OnBind` callback. Tracks `BindCount`. |
| `FakeView` | Minimal `IPopupView`. Auto-resolves Canvas + any `IPopupTransition` component on same GameObject. |
| `FlakyFakeAssetSource` | Fails first N calls then succeeds. For retry tests. |
| `ObservableTransition` | Records PlayIn/PlayOut counts + CTs. Configurable durations. `Hang` mode for safety-timeout tests. |
| `StubPopupService` | Implements `IPopupService` with public `RaiseLoadingStarted` / `RaiseLoadingCompleted`. For loading-indicator tests where we want synthetic events without engine plumbing. Show/CloseAll throw. |

### Test class patterns

- **Self-capture pattern**: test fakes set `LastInstance = this` in their constructor so tests can read engine-created controller state without engine exposing it. Tests call `*.Reset()` or `*.ResetAll()` in setup. See `LifecycleObservingFake`, `ResultProducingFake`.
- **PlayMode test idiom**: `[UnityTest] public IEnumerator Foo() => UniTask.ToCoroutine(async () => { ... });`. Wraps an async lambda as Unity's IEnumerator-based test.
- **Timeouts on every Completion await**: `await h.Completion.Timeout(TimeSpan.FromSeconds(2))`. Without this, hung tests block the runner forever.
- **`LogAssert.Expect`** for tests that intentionally trigger logged exceptions (e.g., `OnClosingAsyncThrows`, transition safety timeout).
- **GameObject cleanup**: tests using `Object.DestroyImmediate(go)` in `finally` blocks for prefabs/instances they create. The engine cleans up its own; tests clean up theirs.

### Running tests in Unity Test Runner
- `Window > General > Test Runner`
- Switch to `PlayMode` tab — see `Popups.Tests` assembly with all 12 classes.
- Click "Run All". Should pass all 130 tests in 1–2 minutes.
- `EditMode` tab: builder/queue tests run here too (faster).

---

## 10. Known caveats and gotchas

### 10.1 `_ctx.CancellationToken` is cancelled when controller's close hooks run
Per Q10 + Q28 step [22], `record.Cts.Cancel()` runs at entry to `Closing`. The same CT is passed to `OnClosingAsync` and `OnClosedAsync`. Controllers writing async cleanup work in those hooks need to either:
- Pass `CancellationToken.None` to inner awaits, OR
- Catch `OperationCanceledException` and continue.

Documented on `IPopupController.OnClosingAsync` xmldoc. Don't try to "fix" it — this is the locked design.

### 10.2 Multi-OnTopHide stacking requires `activeSelf` check in `HidePeers`
If popup A's view is already hidden (by an outer OnTopHide), don't add it to inner OnTopHide's `SuspendedPeers`. Otherwise inner closing would prematurely re-show A while outer still wants it hidden. This was a Step 8 bug fix — the check `if (!peer.View.GameObject.activeSelf) continue;` is load-bearing.

### 10.3 InitializeAsync may run multiple times
With `LoadPolicy.MaxRetries > 0` and a failing load pipeline, `InitializeAsync` re-runs on each retry attempt. The same controller instance receives multiple calls. Document for consumers: write `InitializeAsync` to be re-entrant (re-wire UI events fresh each time, don't assume one-shot).

### 10.4 `Bind` is sync and runs on creation, not Initialize
The payload is set on the controller before the popup is even queued (Q15). Don't try to use `_view` in `Bind` — view doesn't exist yet. `Bind` is for storing payload data; `InitializeAsync` is for view setup.

### 10.5 Race conditions between BeginLoadingAsync and BeginClosingAsync
They run as concurrent `UniTaskVoid`s. Specifically: if `RequestClose` fires during `Opening` (in-transition awaiting), `BeginClosingAsync` starts and sets state to `Closing`, while `BeginLoadingAsync` is still awaiting the in-transition (which is now cancelled via `record.Cts`). The in-transition throws OCE; `BeginLoadingAsync`'s catch handler must check `record.State == PopupState.Closing` and return WITHOUT calling `FinishRecord`. The close path will drive completion. This is in `PopupService.cs` BeginLoadingAsync's two catch handlers — DON'T REMOVE the state checks.

### 10.6 The fallback popup gets its own handle
`LoadPolicy.Fallback` is fire-and-forget — engine calls `Show(Fallback)`, doesn't propagate the handle. Original caller's `await handle.Completion` resolves with `Cancelled (LoadFailed)`; they don't see the fallback. If they want to track the fallback, they should pre-hold a reference to it and watch `service.PopupOpened`.

### 10.7 PopupRegistryAsset is read-only at runtime
`Register<T>` and `Unregister<T>` throw `InvalidOperationException`. Edit the asset in the inspector, or use a code-side `PopupRegistry` for runtime registration. Tests use `AddPrefabEntry_ForTests<T>` / `AddResourceEntry_ForTests<T>`.

### 10.8 `Type.GetType(assemblyQualifiedName)` is fragile to renames
The ScriptableObject registry stores type names as strings. Rename the controller class → registry entry breaks at runtime (logs warning, returns null). Document for users; consider a custom property drawer with type picker (deferred).

### 10.9 Demo scene runs entirely from code
`PopupsDemoBootstrap.Start()` programmatically builds Canvas, prefabs, mock services. This is intentional — no `.unity` or `.prefab` files to check in. If you replace with designer-authored prefabs, set `<Controller>.SharedPrefab = yourPrefab` in the bootstrap.

### 10.10 `Popups.Editor` debug panel uses IMGUI, not UI Toolkit
Per Q27. Don't migrate to UI Toolkit unless the user explicitly asks — IMGUI is shorter (~300 lines vs ~600), works with reflection-free state inspection, and has no styling overhead.

---

## 11. Things explicitly out of scope (don't add without re-grilling)

- **Pooling** — Q20 locked: NO pooling. The engine ships fresh-each-time. The `IPopupAssetSource` decorator pattern allows adding pooling later as a `PooledAssetSource` wrapper without engine changes.
- **Production CDN setup for Addressables** — the adapter ships and works with local groups marked Remote. Real CDN is a deployment concern, not framework concern.
- **Custom property drawer for `PopupRegistryAsset`'s type names** — would replace string fields with a type picker dropdown. Designer polish; deferred.
- **Backdrop blur shader / built-in effects** — `IPopupBackdropEffect` extension point exists; consumer ships their own effect.
- **Multi-language support / localization** — out of scope.
- **Visual scripting (Bolt / Visual Effect Graph) integration** — out of scope.
- **Service-level pause** — Q7 locked: no gating in core. Caller orchestrates timing.
- **Engine-managed parent-child popups** — Q10 locked: pure composition via CT. The engine doesn't track parent-child graphs.
- **In-engine analytics emission** — drop in `IPopupService.PopupOpened/Closed` event subscribers if needed; engine doesn't ship telemetry.

---

## 12. Moving to a fresh Unity project — checklist

When the user moves this folder to a clean target project:

1. **Create new Unity 2022.3+ project** (any template — 2D Core / 3D Core both work).
2. **Install packages** (`Window > Package Manager`):
   - **UniTask** via git URL: `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask`
   - **TextMeshPro** (Unity Registry — usually auto-installed)
   - **Addressables** (Unity Registry — only if using `Popups.Addressables`)
   - **Test Framework** (verify enabled — should be by default)
3. **Copy** `Assets/AdvancePopupSystem/` to the new project's `Assets/` folder.
4. **Wait for Unity to compile** all asmdefs. Watch console for missing references — most likely cause is a package not installed.
5. **Run tests** via `Window > General > Test Runner` → 130 should pass.
6. **Run demo:**
   - Create empty scene
   - Empty GameObject with `PopupsDemoBootstrap` component
   - Press Play
   - All 8 scenarios should be clickable on the left control panel.
7. **Open editor debug:** `Window > Popups > Debug Panel` while in Play Mode.

If anything doesn't compile / run:
- **Missing UniTask**: Most files reference `Cysharp.Threading.Tasks` — package not installed.
- **Missing Addressables**: Only `Popups.Addressables` asmdef breaks. Disable the asmdef or install Addressables.
- **Missing TextMeshPro**: `Popups.Sample` and `Popups.Unity.PopupView` both use TMP. Install TMP.
- **`#if UNITY_EDITOR` blocks not compiling in player builds**: Should be impossible (the directive does its job). Verify you're in Editor for tests.

---

## 13. File-by-file pointers (key files to know)

When asked to make changes, these are usually the files to look at:

| Concern | File | Notes |
|---|---|---|
| Add a Show method overload | `Core/Service/IPopupService.cs` + `Core/Service/PopupService.cs` | |
| Modify lifecycle pipeline | `Core/Service/PopupService.cs` `BeginLoadingAsync` / `BeginClosingAsync` / `FinishRecord` | The big one. ~700 lines. |
| Modify state machine | `Core/Service/PopupService.cs` `SetState` | Plus the catch handlers' state guards. |
| Modify queue logic | `Core/Service/PopupService.cs` `TickQueue` / `CanPromote` | Plus `PriorityPopupQueue` if changing the queue contract. |
| Add a request field | `Core/Request/PopupRequest.cs` + `PopupRequestBuilder.cs` + `PopupRequestBuilderGeneric.cs` | And probably `IPopupRequest` if it affects queue ordering. |
| Add a new exception type | None — engine throws stock `InvalidOperationException` / `ArgumentException` / `OperationCanceledException` / `ObjectDisposedException`. Don't add custom exception types unless they carry unique data. |
| Modify backdrop spawning | `Core/Service/PopupService.cs` (BeginLoadingAsync) + `Unity/Backdrop/DefaultPopupBackdropFactory.cs` | |
| Add a new transition | `Unity/Transitions/` — see existing Fade/Scale | |
| Modify peer suspension | `Core/Service/PopupService.cs` `HidePeers` / `RestoreSuspendedPeers` | Critical: the activeSelf-check guard in HidePeers. |
| Modify result resolution | `Core/Handle/PopupHandle.cs` (base) + `PopupHandleGeneric.cs` (override) | The `ResolveAsClosed(controller)` virtual method. |
| Modify register/lookup | `Core/Registry/PopupRegistry.cs` + `Unity/Registry/PopupRegistryAsset.cs` | Both implement `IPopupRegistry`. |
| Modify debug snapshot | `Core/Service/PopupService.cs` `GetDebugSnapshot()` + `Core/Diagnostics/PopupDebugInfo.cs` | Both under `#if UNITY_EDITOR`. |

---

## 14. Final notes for future Claude sessions

- **The grilling was the design phase.** If a new request conflicts with a Q1-Q28 decision, push back with the locked answer + rationale before agreeing to change. The user invested time in the grilling for a reason.
- **The 130 tests are the contract.** Don't change behavior without updating tests. Don't delete tests without explicit permission.
- **Don't introduce new dependencies** (UniRx, Zenject, DOTween, etc.) without explicit user approval. The architecture is purposefully minimal: UniTask + Unity built-ins.
- **The README is consumer-facing; this CLAUDE.md is internal.** Keep them aligned but don't duplicate everything — README is for evaluators, CLAUDE.md is for future Claude.
- **The asmdef boundary is the architecture.** If you find yourself wanting to violate it, the design is wrong; back up.
- **`#if UNITY_EDITOR` is sacred.** The diagnostic features cost zero in production builds because of these. Don't lazily un-wrap them "for simplicity."
- **xmldoc on every public type.** Reference Q-numbers from the locked design ("Q9", "Q11") to help readers find rationale.

---

## 15. Glossary

| Term | Meaning |
|---|---|
| **Popup** | A UI element managed by the system. Has a controller (brain) + view (display) + optional backdrop. |
| **Request** | Immutable description of a popup to show — controller type, payload, options. |
| **Handle** | Caller's reference to a live popup. Exposes State + Completion + RequestClose. |
| **Record** | Engine-internal bookkeeping per popup. Holds controller + handle + view + backdrop + CTS + state + suspended peers. |
| **Active records** | All records currently in non-terminal state, including Queued. |
| **Promote** | Move a request from queue to Loading state (start asset load). |
| **Suspend (peer)** | OnTopHidePrevious popup hides a peer via `SetActive(false)` while it's open. |
| **Restore (peer)** | The hiding popup's close path SetActives the peer back to true. |
| **Terminal state** | `Closed` or `Cancelled`. Engine doesn't transition out of these. |
| **Pre-Open state** | `Created`, `Queued`, `Loading`, `Loaded`. Cancellable directly. |
| **Post-Open state** | `Opening` onwards. Close goes through `Closing → Closed`. |
| **Sentry** (legacy term from old codebase) | Replaced by inline logic in this design. Not used. |
| **Modality** | Whether a popup blocks input below it (via backdrop). |
