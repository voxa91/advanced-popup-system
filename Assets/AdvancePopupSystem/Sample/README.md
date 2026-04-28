# Popups Sample — Demo Scene

## How to run

1. Open Unity (project must have UniTask + TextMeshPro installed; Addressables optional).
2. Create an empty scene (`File > New Scene > Basic 2D` or empty 3D — either works).
3. Add an empty GameObject (`GameObject > Create Empty`).
4. Add the **`PopupsDemoBootstrap`** component to it.
5. Press **Play**.

The bootstrap programmatically:
- Constructs a `Canvas` with a control panel, event log, and engine-state mini panel.
- Creates a `PopupService` and a `MockCmsService`.
- Builds eight popup view prefabs from code (no asset files required).
- Spawns a `PopupLoadingIndicator` with a backdrop + spinner.
- Wires eight scenario buttons.

No `.unity` scene file or prefabs are checked in — the demo lives entirely in code so it's portable and reproducible.

## The eight scenarios

Each button on the left maps to one row below.

| # | Button | What it shows | Spec coverage |
|---|---|---|---|
| 1 | **Show Toast** | A simple non-modal popup, opens on top of any visible peers. Auto-dismissed by clicking Close. | `OnTopShowPrevious` display mode; no backdrop. |
| 2 | **Show Confirm** | Modal confirm dialog with typed payload (title/body/yes-text/no-text) and typed result (`ConfirmResult.Yes`/`No`). Caller awaits `handle.Completion` and inspects `result.Value`. | Q5 controller-as-brain, Q13 typed result, Q11 modal backdrop, Q15 typed payload. |
| 3 | **Spam Mixed Priority** | Fires 5 popups with priorities `[1, 5, 3, 10, 2]` in one frame. Engine opens them in priority order: 10 → 5 → 3 → 2 → 1. Watch the mini debug panel — you'll see Active=1, Queued=4, then count down. | Q8 priority queue, Q9 Policy 1 Regular serialization. |
| 4 | **OnTopHide Alert** | Critical alert opens on top, hides any visible peer. Closing it restores the peers. | Q9 Policy 1 OnTopHidePrevious, Q12c instant suspend/restore. |
| 5 | **Remote Content** | Local prefab with a `DailyBannerContentBinder` that fetches from `MockCmsService` (~800ms). The loading indicator fades in during the fetch, then the banner appears with the fetched content. | Q3 axis-2 remote content, Q16 binder phase, Q18-followup loading indicator. |
| 6 | **Failing + Fallback** | Primary popup uses an asset source that always throws. After 2 attempts the engine fires `OnFailure`, resolves the original handle as `Cancelled (LoadFailed)`, and queues the fallback popup. | Q18c retry, Q18d fallback popup. |
| 7 | **Show Nested** | Parent popup opens. Inside, click "Pick Avatar" — the controller calls `_ctx.Service.Show(...)` with `_ctx.CancellationToken` to spawn a child Avatar Picker. Closing the parent mid-selection cancels the child. The chosen avatar is awaited and displayed. | Q10 pure-composition nested popups, CT propagation cascade. |
| 8 | **Close All** | Bulk-close — `service.CloseAllAsync()`. Out-transitions play normally; UniTask resolves when all are closed. | Q23 graceful CloseAll. |

## What to look for

- **Event log** (right side, top) shows `Loading → Loaded → Opened → Closed` for every popup, with timestamps.
- **Engine State** panel (right side, bottom) tracks Active / Queued / Loading counts in real time.
- **`Window > Popups > Debug Panel`** (Step 11): full editor introspection while in Play Mode — service picker, expandable per-popup rows with Ping View / Ping BG / Close buttons, scrollable event log.
- **Loading indicator** (Step 10) appears whenever a load takes > 200ms (debounce). Watch it during scenarios 5 and 6.
- **Console** logs the typed result from scenarios 2 and 7 (`[Demo] Confirm result: Yes` / `[Demo] (avatar update)`).

## Layout overview

```
┌────────────────────────────────────────────────────────────────────┐
│        Advance Popup System — Demo                                  │
├──────────────────────┬──────────────────────────────────────────────┤
│                      │                                              │
│  Control Panel       │  Event Log                                   │
│  ┌────────────────┐  │  ┌────────────────────────────────────────┐ │
│  │ 1. Show Toast  │  │  │ 12:34:56.789  Loading   #1             │ │
│  │ 2. Confirm     │  │  │ 12:34:56.812  Loaded    #1             │ │
│  │ 3. Spam        │  │  │ 12:34:56.812  Opened    #1             │ │
│  │ 4. OnTopHide   │  │  │ 12:34:58.450  Closed    #1             │ │
│  │ 5. Remote      │  │  │ 12:34:58.451  AllClosed #0             │ │
│  │ 6. Fallback    │  │  └────────────────────────────────────────┘ │
│  │ 7. Nested      │  │                                              │
│  │ 8. Close All   │  ├──────────────────────────────────────────────┤
│  └────────────────┘  │  Engine State                                │
│                      │  ┌────────────────────────────────────────┐ │
│                      │  │  Active: 0   Queued: 0   Loading: 0    │ │
│                      │  │                                        │ │
│                      │  │  Open Window > Popups > Debug Panel…   │ │
│                      │  └────────────────────────────────────────┘ │
└──────────────────────┴──────────────────────────────────────────────┘
```

## Customizing

Each scenario lives in its own file under `Controllers/`. Replace the visuals with your own designer-authored prefabs by:

1. Authoring the prefab with a `Canvas`, `IPopupView` MonoBehaviour, and a `FadePopupTransition` / `ScalePopupTransition` / `CompositePopupTransition`.
2. Replacing `<Controller>.SharedPrefab = <View>.BuildPrefab()` in `PopupsDemoBootstrap` with your prefab reference (or use the registry — see Step 9 docs).
3. The controller code stays the same.

For real (non-mock) remote content, swap `MockCmsService` for your CMS client; the binder pattern stays identical.
