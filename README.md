# Advance Popup System

A queue-driven, async-first popup framework for Unity 2022.3+. UniTask end-to-end, typed payloads and results, lifecycle hooks, modal backdrops, retries, three display modes, and an editor diagnostic window.

```csharp
service.Show(PopupRequest.For<MyPopupController>().AsModal().Build());
```

---

## Installation

**Requirements**
- Unity 2022.3 or newer
- [UniTask](https://github.com/Cysharp/UniTask)
- TextMeshPro (Unity Registry)
- Addressables (optional — only needed for `Popups.Addressables`)

**Steps**
1. Install UniTask via Package Manager (`+ → Add package from git URL`):
   `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask`
2. Copy `Assets/AdvancePopupSystem/` into your project's `Assets/` folder.
3. Done. Compile errors? Check the requirements above — most likely cause is a missing package.

To run the demo: open an empty scene, add a GameObject with `PopupsDemoBootstrap`, press Play.
To open the diagnostic window: **`Window > Popups > Debug Panel`**.

---

## Mental model

Five concepts you need:

| Concept | Role |
|---|---|
| **Controller** | Plain C# class. Owns lifecycle, business logic, async flow. Implements `IPopupController` (or its typed variants). |
| **View** | MonoBehaviour on the popup prefab. Holds serialized refs (buttons, text, transition). Implements `IPopupView`. |
| **Service** | `IPopupService` — the engine. One instance per app; owns the queue and dispatches show/close. |
| **Request** | Immutable description of *what* to show: controller type, payload, modality, sorting, retries. Built via `PopupRequest.For<...>()` fluent builder. |
| **Handle** | Returned by `Show`. Exposes `State`, `Completion` (awaitable), `RequestClose()`. The `<TResult>` variant resolves with the popup's typed return value. |

The engine talks only to controllers. The view is dumb — it never sees the queue or the service. This makes controllers fully unit-testable.

---

## Quick start

### 1. Create the service

```csharp
using Popups;

private IPopupService _popups;

void Start()
{
    _popups = new PopupService();
}

void OnDestroy()
{
    _popups.Dispose();   // graceful close-all
}
```

The service auto-creates a `[Popups]` root in `DontDestroyOnLoad`. To use your own root, pass `new PopupServiceConfig { PopupRoot = myTransform }`.

### 2. Define a controller and view

```csharp
public sealed class WelcomePopupController : PopupControllerBase, IPopupAssetProvider
{
    public IPopupAssetSource GetAssetSource() => PopupSource.FromResources("Popups/WelcomePopup");

    private WelcomePopupView _view;
    private IPopupContext _ctx;

    public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
    {
        _ctx = context;
        _view = (WelcomePopupView)context.View;
        _view.OkButton.onClick.AddListener(() => _ctx.Handle.RequestClose());
        return UniTask.CompletedTask;
    }
}

public sealed class WelcomePopupView : MonoBehaviour, IPopupView
{
    public Canvas CanvasComp;
    public Button OkButton;
    public FadePopupTransition TransitionComp;

    public GameObject GameObject => gameObject;
    public Transform Root => transform;
    public Canvas Canvas => CanvasComp;
    public IPopupTransition Transition => TransitionComp;
}
```

`PopupControllerBase` provides no-op defaults for `OnOpeningAsync` / `OnOpenedAsync` / `OnClosingAsync` / `OnClosedAsync` / `Dispose`. Override only what you need.

### 3. Show it

```csharp
_popups.Show(PopupRequest.For<WelcomePopupController>().Build());
```

That's the minimum viable popup.

---

## Common recipes

### Show with a typed payload

```csharp
public sealed class GreetingParams
{
    public string Username { get; }
    public GreetingParams(string username) => Username = username;
}

public sealed class GreetingController : PopupControllerBase<GreetingParams>, IPopupAssetProvider
{
    public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);
    public static GameObject SharedPrefab;

    private GreetingParams _params;
    public override void Bind(GreetingParams param) => _params = param;

    public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
    {
        var view = (GreetingView)context.View;
        view.Title.text = $"Hello, {_params.Username}!";
        return UniTask.CompletedTask;
    }
}
```

```csharp
_popups.Show(PopupRequest.For<GreetingController, GreetingParams>(new GreetingParams("Vova")).Build());
```

`Bind` runs synchronously on creation, before the popup is queued. The view doesn't exist yet — store the payload and use it inside `InitializeAsync`.

### Show and await a typed result

```csharp
public enum ConfirmResult { No, Yes }

public sealed class ConfirmController
    : PopupControllerBase<ConfirmParams, ConfirmResult>, IPopupAssetProvider
{
    private readonly UniTaskCompletionSource<ConfirmResult> _result = new();
    public override UniTask<ConfirmResult> ResultAsync => _result.Task;

    // ... Bind, InitializeAsync omitted ...

    private void OnYes() { _result.TrySetResult(ConfirmResult.Yes); _ctx.Handle.RequestClose(); }
    private void OnNo()  { _result.TrySetResult(ConfirmResult.No);  _ctx.Handle.RequestClose(); }
}
```

```csharp
var handle = _popups.Show(
    PopupRequest.For<ConfirmController, ConfirmParams, ConfirmResult>(
        new ConfirmParams("Delete file?", "This cannot be undone."))
    .AsModal()
    .Build());

var result = await handle.Completion;
if (result.WasOpened && result.HasValue && result.Value == ConfirmResult.Yes)
{
    // user confirmed
}
```

`PopupResult<T>` carries:
- `WasOpened` — did the popup reach `Open` state?
- `HasValue` / `Value` — did the controller produce a result?
- `CancelReason` — why it closed if it didn't reach `Open` (e.g. `LoadFailed`, `ServiceDisposed`).

### Modal popup with backdrop

```csharp
PopupRequest.For<DialogController>()
    .AsModal()              // standard semi-transparent dim, click-to-close
    .Build();

PopupRequest.For<DialogController>()
    .AsHardModal()           // heavier dim, click-to-close disabled
    .Build();

PopupRequest.For<DialogController>()
    .WithBackdrop(new PopupBackdropSpec {
        Color = new Color(0.2f, 0, 0.4f, 0.6f),
        BlocksInput = true,
        CloseOnClick = false,
    })
    .Build();
```

The default backdrop factory is auto-registered. Backdrops render at `view.Canvas.sortingOrder - 1` and play their own transition in parallel with the popup's.

### Display modes & priority

```csharp
PopupRequest.For<ToastController>().AsToast().Build();
// AsToast() = OnTopShowPrevious + no backdrop

PopupRequest.For<CriticalAlertController>().OnTopHidePrevious().AsHardModal().Build();
// closes any open/loading peers; queued popups stay queued and run after this one closes

PopupRequest.For<DialogController>().WithPriority(10).Build();
// Regular mode by default; higher priority opens first within the queue
```

The three display modes:
- **`Regular`** *(default)*: serializes. A Regular waits while another Regular is in flight, **and** while an `OnTopHidePrevious` is in flight. Use for blocking dialogs.
- **`OnTopShowPrevious`**: always promotes, even alongside an active `OnTopHidePrevious`. Doesn't disturb peers. Use for toasts and non-blocking overlays.
- **`OnTopHidePrevious`**: always promotes, and closes any peers that are *already in flight* (Loading / Open / Closing). Queued popups are left intact — they run after this one closes. Use for critical alerts that should be the only blocking thing on screen.

Priority orders requests within the queue (highest first; FIFO within a tie). Display mode wins over priority — a low-priority OnTop bypasses a high-priority queued Regular.

### Loading retries and fallback

```csharp
var fallback = PopupRequest.For<NetworkErrorController>().AsModal().Build();

var policy = new LoadPolicy
{
    LoadTimeout = TimeSpan.FromSeconds(10),
    MaxRetries = 2,
    RetryDelay = RetryDelayStrategy.Exponential(TimeSpan.FromMilliseconds(300), 2.0),
    Fallback = fallback,
    OnFailure = f => Debug.LogWarning($"Load failed: {f.Exception.Message}"),
};

PopupRequest.For<RemoteContentController>()
    .WithLoadPolicy(policy)
    .Build();
```

On final failure, three things happen in order:
1. `OnFailure(PopupLoadFailure)` callback fires (with phase + exception).
2. The original handle resolves as `Cancelled (LoadFailed)`.
3. `Fallback` enqueues as a fresh popup (if non-null).

Presets: `LoadPolicy.Default`, `LoadPolicy.NoRetries`, `LoadPolicy.Resilient`.

### Remote content (separate from the prefab)

```csharp
public sealed class BannerContentBinder : IPopupContentBinder<BannerView>
{
    private readonly ICmsService _cms;
    public BannerContentBinder(ICmsService cms) => _cms = cms;

    public async UniTask BindAsync(BannerView view, CancellationToken ct)
    {
        var data = await _cms.FetchBannerAsync("daily-banner", ct);
        view.Title.text = data.Title;
        view.Body.text  = data.Body;
    }
}
```

```csharp
PopupRequest.For<BannerController>()
    .WithContentBinder(new BannerContentBinder(_cms))
    .Build();
```

Asset loading and content binding are independent axes. Local prefab + remote content is the most common production pattern. Use `CompositeContentBinder` to chain multiple binders.

### Dependency injection

By default the engine constructs controllers with `Activator.CreateInstance` (parameterless ctor). To inject services through your DI container, plug `IPopupControllerFactory` into the service config:

```csharp
public sealed class ZenjectPopupFactory : IPopupControllerFactory
{
    private readonly DiContainer _container;
    public ZenjectPopupFactory(DiContainer c) => _container = c;
    public IPopupController Create(Type controllerType)
        => (IPopupController)_container.Resolve(controllerType);
}

_popups = new PopupService(new PopupServiceConfig
{
    ControllerFactory = new ZenjectPopupFactory(container),
});
```

Now controllers can declare ctor dependencies and the engine resolves them through your container.

### Nested popups (parent → child)

```csharp
private async UniTaskVoid OnPickClicked()
{
    var childReq = PopupRequest
        .For<AvatarPickerController, AvatarParams, AvatarChoice>(new AvatarParams(_currentAvatar))
        .AsModal()
        .Build();

    // Pass _ctx.CancellationToken so closing the parent cascade-closes the child.
    var handle = _ctx.Service.Show(childReq, _ctx.CancellationToken);
    var result = await handle.Completion;

    if (result.WasOpened && result.HasValue)
        _currentAvatar = result.Value.ToString();
}
```

`IPopupContext.CancellationToken` is cancelled when the parent enters `Closing`. Children that link to it close automatically. The engine has no concept of parent-child — it's pure composition via cancellation tokens.

### Custom transitions

Drop a `MonoBehaviour : IPopupTransition` on the prefab and expose it via `IPopupView.Transition`:

```csharp
public sealed class FadePopupTransition : MonoBehaviour, IPopupTransition
{
    public float Duration = 0.25f;
    [SerializeField] CanvasGroup _group;

    public async UniTask PlayInAsync(CancellationToken ct)
    {
        _group.alpha = 0;
        await DOTweenLikeFade(_group, 1, Duration, ct);
    }

    public async UniTask PlayOutAsync(CancellationToken ct)
        => await DOTweenLikeFade(_group, 0, Duration, ct);
}
```

Built-in transitions: `ImmediatePopupTransition`, `FadePopupTransition`, `ScalePopupTransition`, `CompositePopupTransition` (parallel composition).

Safety net: `LoadPolicy.TransitionSafetyTimeout` (default 5s) force-advances the state machine if a transition hangs.

---

## The lifecycle

```
Created → Queued → Loading → Loaded → Opening → Open → Closing → Closed
                                                                       │
            ┌──────────────────────────────────────────────────────────┘
            │
            ▼ (only reachable from Created/Queued/Loading/Loaded)
       Cancelled (with PopupCancelReason)
```

Forward-only. Once `Opening` starts, the close path is `Opening → Closing → Closed` — never back to `Cancelled`. This keeps "did the popup actually open?" answerable at any point.

**Controller hooks**, in order:
1. `Bind(payload)` — sync, on creation, before queue.
2. `InitializeAsync(ctx, ct)` — async, after asset load + content bind.
3. `OnOpeningAsync(ct)` — before in-transition.
4. *(in-transition plays in parallel with backdrop)*
5. `OnOpenedAsync(ct)` — after in-transition completes.
6. *(popup is interactive)*
7. `OnClosingAsync(ct)` — before out-transition. **Note:** `ct` is already cancelled here (children cascade-close in parallel). Use `CancellationToken.None` for inner awaits if you need them to finish.
8. *(out-transition plays)*
9. `OnClosedAsync(ct)` — after out-transition. View is about to be destroyed; don't access it.
10. `Dispose()` — controller cleanup.

Cleanup order is fixed: `OnClosedAsync` → unparent view → dispose asset handle → dispose controller. Your `Dispose` must not touch the view (it's already gone).

---

## Public API

### `IPopupService`

```csharp
IPopupHandle           Show(IPopupRequest request, CancellationToken ct = default);
IPopupHandle<TResult>  Show<TResult>(IPopupRequest<TResult> request, CancellationToken ct = default);

bool                   CloseTop();              // closes topmost active; returns true if found
UniTask                CloseAllAsync(CancellationToken ct = default);
UniTask                WaitUntilAllClosedAsync(CancellationToken ct = default);

IReadOnlyList<IPopupHandle> ActivePopups { get; }
IPopupHandle               TopActivePopup { get; }
bool                       IsAnyPopupActive { get; }
bool                       IsAnyPopupLoading { get; }

event Action<IPopupHandle> PopupOpened;
event Action<IPopupHandle> PopupClosed;
event Action<IPopupHandle> PopupLoadingStarted;
event Action<IPopupHandle> PopupLoadingCompleted;   // fires on success OR final failure
event Action               AllPopupsClosed;
```

### `IPopupHandle` / `IPopupHandle<TResult>`

```csharp
PopupId               Id { get; }
PopupState            State { get; }
UniTask<PopupResult>  Completion { get; }   // or UniTask<PopupResult<TResult>>
event Action<PopupResult> Completed;
void                  RequestClose();
```

`Completion` always resolves — never throws on cancellation. Inspect `WasOpened` / `HasValue` / `CancelReason` on the result struct.

### Request builder

```csharp
PopupRequest.For<TController>()                              // no payload
PopupRequest.For<TController, TParam>(TParam payload)        // typed payload
PopupRequest.For<TController, TParam, TResult>(payload)      // typed payload + typed result
```

Chain any of:
- `WithAssetSource(IPopupAssetSource)`
- `WithContentBinder(IPopupContentBinder)`
- `WithBackdrop(IPopupBackdropSpec)` / `AsModal()` / `AsHardModal()` / `AsToast()`
- `WithLoadPolicy(LoadPolicy)`
- `WithDisplayMode(PopupDisplayMode)` / `OnTopShowPrevious()` / `OnTopHidePrevious()`
- `WithPriority(int)`
- `WithSorting(PopupSortingData)`

Then `.Build()`.

---

## Architecture

```
┌──────────────────────────────────────────────────────────────────┐
│  Popups.Sample        Demo + 8 scenarios + mocks                 │
├──────────────────────────────────────────────────────────────────┤
│  Popups.Editor        Window > Popups > Debug Panel              │
├──────────────────────────────────────────────────────────────────┤
│  Popups.Addressables  Addressables source (opt-in)               │
├──────────────────────────────────────────────────────────────────┤
│  Popups.Unity         MonoBehaviours: transitions, backdrop,     │
│                       loading indicator, asset sources           │
├──────────────────────────────────────────────────────────────────┤
│  Popups.Core          Engine, queue, contracts                   │
└──────────────────────────────────────────────────────────────────┘
```

Dependencies flow downward. `Popups.Core` has no MonoBehaviours and depends only on UniTask + UnityEngine primitives. You can drop the Unity layer entirely and write your own (e.g. for a non-MonoBehaviour UI framework) — every plug-in point is an interface.

### Extension points

| Concern | Interface | Built-in implementations |
|---|---|---|
| Asset loading | `IPopupAssetSource` | `PrefabRefAssetSource`, `ResourcesAssetSource`, `AddressablesAssetSource` |
| Content binding | `IPopupContentBinder<TView>` | `CompositeContentBinder` |
| Transitions | `IPopupTransition` | `Immediate`, `Fade`, `Scale`, `Composite` |
| Backdrop construction | `IPopupBackdropFactory` | `DefaultPopupBackdropFactory` |
| Backdrop effects | `IPopupBackdropEffect` | (consumer-defined: blur, vignette, etc.) |
| Retry timing | `IRetryDelayStrategy` | `Constant`, `Linear`, `Exponential` |
| Asset registry | `IPopupRegistry` | `PopupRegistry` (code), `PopupRegistryAsset` (ScriptableObject) |
| Queue ordering | `IPopupQueue<T>` | `PriorityPopupQueue<T>` |

The engine never branches on a concrete type — every concern is dispatched through one of these interfaces.

### Asset source resolution chain

When `Show` runs, the engine resolves the asset source in this order:
1. `request.AssetSource` (per-call override).
2. `controller is IPopupAssetProvider` → `controller.GetAssetSource()` *(the 90% path).*
3. `IPopupRegistry` lookup by controller type *(designer-driven via `PopupRegistryAsset`).*
4. Throw with a clear "either... or..." message.

Most popups use mechanism 2 — co-locate the asset reference with the controller, no central registry to edit.

---

## Diagnostics

**`Window > Popups > Debug Panel`** — IMGUI EditorWindow showing all live services, active popups (with state, controller type, sorting), the queue, and a recent event log. Per-popup actions: Ping View / Ping Backdrop / Close / Cancel.

The diagnostic registry is `#if UNITY_EDITOR`-wrapped — zero cost in player builds.

---

## Demo scene

Drop `PopupsDemoBootstrap` on a GameObject in an empty scene and press Play. The bootstrap programmatically builds a Canvas with eight scenarios:

1. **Show Toast** — `OnTopShowPrevious`, no backdrop
2. **Show Confirm** — typed payload + typed result, modal
3. **Spam Mixed Priority** — 5 popups with priorities `[1, 5, 3, 10, 2]`; engine opens highest first
4. **OnTopHide Critical Alert** — preempts visible peers
5. **Remote Content Banner** — mock CMS with 800ms latency, loading indicator visible
6. **Failing + Fallback** — `LoadPolicy.Fallback` chain
7. **Show Nested** — parent → child with linked CT
8. **Close All** — graceful `CloseAllAsync`

See [`Sample/README.md`](Sample/README.md) for the per-scenario walkthrough.

---

## License

Use as you see fit.
