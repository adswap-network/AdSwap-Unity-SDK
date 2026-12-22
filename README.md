# AdSwap SDK for Unity (C#)

Official Unity Package for the **[AdSwap Network](https://adswap.dev)** cross-promotion ad exchange.

## Installation via Unity Package Manager

1. Open Unity Editor → **Window → Package Manager**.
2. Click **+** → **Add package from git URL...**
3. Enter:

   ```text
   https://github.com/adswap-network/AdSwap-Unity-SDK.git#1.0.5
   ```

## Quick Start

### 1. Initialize

Initialize in your game startup script using your Publisher ID from the [AdSwap Console](https://adswap.dev/login-cross.html?mode=signup):

```csharp
using UnityEngine;
using AdSwapNetwork;

public class GameInitializer : MonoBehaviour
{
    void Start()
    {
        AdSwap.Initialize("PUB-YOUR-ID");
    }
}
```

### 2. Show Banner

```csharp
AdSwap.ShowBanner(category: "any");
```

### 3. Show Interstitial

```csharp
Time.timeScale = 0f; // Pause game loop

AdSwap.ShowInterstitial(category: "any", onAdClosed: () => {
    Time.timeScale = 1f; // Resume game loop
});
```

## Documentation

- [Full Integration Guide & API Reference](https://adswap.dev/docs.html)
- [Unity Specific SDK Guide](https://adswap.dev/unity-game-cross-promotion.html)


## Native Assets v1

Use the opt-in entry point:

```text
AdSwap.ShowNative(layout, margins, visibleFraction)
```

Pass a publisher-owned HTML template. Bind SDK-provided fields with `data-adswap-asset="title"`, `description`, `image`, or `logo`, and mark an optional button with `data-adswap-click`. The shared WebView renderer owns the Ad label, info dialog, report dialog, and destination navigation. Existing banner and interstitial entry points are unchanged. Native Assets requires the updated AdSwap hosted page and Worker.

Pass a measured visible fraction and invoke the returned action to close the slot when it leaves your UI.

### Native dialogs in 1.0.5

With the updated AdSwap hosted page, Info and Report temporarily expand the
WebView to the screen. The SDK reports zero visibility during the dialog and
restores the original margins on dismissal. Requires gree/unity-webview.
