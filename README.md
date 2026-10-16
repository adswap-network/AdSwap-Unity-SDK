# AdSwap SDK for Unity (C#)

Official Unity Package for the **[AdSwap Network](https://adswap.dev)** cross-promotion ad exchange.

## Installation via Unity Package Manager

1. Open Unity Editor → **Window → Package Manager**.
2. Click **+** → **Add package from git URL...**
3. Enter:

   ```text
   https://github.com/adswap-network/AdSwap-Unity-SDK.git#1.0.2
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
