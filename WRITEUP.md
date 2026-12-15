# Jackpot Slots — Architecture & System Overview

This document gives a concise engineering overview of how **Jackpot Slots** is structured, how a spin flows from player input to reel settlement, and why the codebase is split into testable domain modules and thin Unity presentation views.

---

## 1. High-Level Architecture

The project separates **pure C# game rules** from **Unity scene/UI presentation** across three Assembly Definitions (`.asmdef`):

| Assembly | Purpose | Dependencies |
| :--- | :--- | :--- |
| `UnderpinSlot.Runtime` | Game loop, RNG, paytable evaluation, wallet, bonus engine, reel animation, HUD, audio | `Unity.InputSystem` |
| `UnderpinSlot.Editor` | Idempotent scene/prefab/texture builder (`SlotProjectSetupTool`) and WebGL build pipeline (`WebGLBuilder`) | `UnderpinSlot.Runtime`, `Unity.2D.Sprite.Editor`, `Unity.InputSystem` |
| `UnderpinSlot.Tests` | EditMode NUnit suite (`SlotCoreTests`) covering RNG, evaluator, wallet, bonuses, and history | `UnderpinSlot.Runtime`, NUnit |

---

## 2. End-to-End Spin Lifecycle

```text
[Player Pulls Lever / Presses SPIN / Space]
                 │
                 ▼
      SlotGameController.TryStartSpin()
        ├── Rejects if State != Idle
        ├── Consumes Free Spin (if available) or deducts current bet via PlayerWallet
        ├── Computes active multiplier via BonusFeatureManager (Streak × FreeSpin)
        ├── Draws 3 independent outcomes via WeightedSymbolSelector + CryptoRandomNumberGenerator
        └── Starts ReelStripView.StartSpin(...) with staggered stop durations (1.15s, 1.60s, 2.05s)
                 │
                 ▼
      ReelStripView.SpinRoutine()  [×3 Reels]
        ├── Phase 1 (Cruise): Scrolls 5 recycled symbol slots smoothly downward & fires tick SFX
        └── Phase 2 (Lock & Settle): Places pre-drawn target off-screen, eases into center with damped bounce
                 │
                 ▼
      SlotGameController.EvaluateCompletedSpin()
        ├── PaytableEvaluator checks all 3 reels for an exact SymbolId match
        ├── Credits winnings to PlayerWallet, triggers win SFX, banner pulse, & background celebration boost
        ├── Updates BonusFeatureManager (win streak & free spin awards) + SpinHistoryTracker
        └── Returns to Idle (or opens Refill prompt if balance < minBet and 0 free spins remain)
```

---

## 3. Core Systems at a Glance

### Unbiased RNG & Paytable (`Assets/Scripts/Core/`, `Assets/Scripts/Data/`)
- **Interface Abstraction (`IRandomNumberGenerator`)**: Production gameplay uses `CryptoRandomNumberGenerator` (`System.Security.Cryptography.RandomNumberGenerator` with rejection sampling to eliminate modulo bias), while EditMode tests use `SeededRandomNumberGenerator` for deterministic verification.
- **Data-Driven Paytable (`SlotSymbolData` & `SlotMachineConfig`)**: All symbol weights, payouts, jackpot flags, free spin awards, bet steps (`10G`, `50G`, `100G`), and reel timings live in `ScriptableObject` assets under `Assets/ScriptableObjects/`:

| Symbol | RNG Weight | Single-Reel Prob. | 3-of-a-Kind Prob. | Multiplier | Bonus |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **Cherry** | 45 | 45% | 9.11% | `5x` | — |
| **Golden Bell** | 27 | 27% | 1.97% | `10x` | `+2 Free Spins` |
| **Gold BAR** | 17 | 17% | 0.49% | `20x` | — |
| **Lucky 7** | 11 | 11% | 0.13% | `50x` | `+3 Free Spins` + Jackpot |

### Bonus Mechanics (`Assets/Scripts/Bonus/BonusFeatureManager.cs`)
- **Free Spins**: Winning with **Golden Bell** or **Lucky 7** banks free spins (`0G` wager) that automatically apply a `2x` multiplier.
- **Win Streak Scaling**: Consecutive winning spins step up the streak tier (`1x → 1.5x → 2x → 3x`), stacking multiplicatively with Free Spins up to `6x`, and resetting to `1x` on a non-winning spin.

### Smooth Reel Kinematics & Layered UI (`Assets/Scripts/Reels/`, `Assets/Scripts/UI/`)
- **Recycled 5-Slot Reels (`ReelStripView`)**: Each reel cycles 5 UI slots inside a `108×210` `RectMask2D` window. Before landing, the pre-selected RNG target is injected off-screen above the mask and decelerates into the center payline with a velocity-matched `EaseOutWithBounce` settle curve (`16px` overshoot).
- **Cabinet Layering & Centered Layout**: Cabinet artwork sits left-of-center (`slot-machine5` drum → masked `ReelStripView` strips → `slot-machine4` frame → purple-gradient `PaylineHighlightBox` → `slot-machine2/3` cabinet lever), paired with a right-hand `SPIN` button carrying a synchronized extended lever graphic (`LeverAnimator`), floating top credit/history HUD with animated +/- credit delta popups, and a dark ambient floating-symbol background (`AnimatedBackgroundController`).
- **Audio (`SlotAudioController`)**: Plays synthesized retro `.wav` effects for spin start, throttled reel ticks, reel stops, wins, bonus triggers, jackpots, and clicks, with instant mute toggle.

---

## 4. Verification & WebGL Packaging

- **Automated EditMode Tests (`Assets/Tests/Editor/SlotCoreTests.cs`)**: `8/8` NUnit tests validate matching/mismatching paytable logic, weighted sampling distribution, RNG bounds, wallet mutations, bonus streak clamping, and bounded spin history formatting.
- **Reproducible Scene & Build Tooling (`Assets/Scripts/Editor/`)**:
  - `SlotProjectSetupTool` programmatically configures sprite slicing, generates the payline highlight asset and `SpinButton` animator controller, assembles `ReelViewport.prefab`, and builds `MainSlotGame.unity`.
  - `WebGLBuilder` outputs a ready-to-serve WebGL build to `/Build/WebGL` with decompression fallback enabled.
