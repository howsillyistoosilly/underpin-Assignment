# Jackpot Slots — Unity Slot Machine Assignment

A 3-reel classic arcade slot machine built in **Unity 6 (6000.5.7f1, Universal 2D / URP)** using an object-oriented C# architecture, cryptographic weighted RNG, staggered velocity-matched reel animations, retro procedural sound effects, and a WebGL build.

---

## Game Overview

- **Objective**: Spin the 3 reels and match **all 3 symbols** across the center payline to win credits!
- **Controls**:
  - Click the **SPIN** button (or its extended animated lever on the right), click the **Slot Lever** on the cabinet, or press **Space / Enter** to spin.
  - Use the **`<` / `>`** arrow buttons under the Spin button (or **Left / Right** arrow keys) to cycle bet tiers (**10G**, **50G**, **100G**).
  - Floating corner HUD displays **Credits** (with earn/spend delta animations), **Last Win**, active **Bonus/Streak** badge, and **WIN HISTORY** (recent spins & session stats).
  - Floating bottom controls house **INFO / RULES** (visual symbol paytable & bonus cards), **SFX: ON/OFF**, and **RESET (`X`)**.
- **Paytable & Symbols**:
  - **3× Lucky 7** (`slot-symbol1`): **50× Bet** — **JACKPOT** + **3 Free Spins**
  - **3× Triple BAR** (`slot-symbol4`): **20× Bet**
  - **3× Golden Bell** (`slot-symbol3`): **10× Bet** + **2 Free Spins**
  - **3× Cherry** (`slot-symbol2`): **5× Bet**

---

## Bonus Features

1. **Free Spins with 2× Bonus Multiplier**:
   - Landing **3× Golden Bell** awards **2 Free Spins**, and **3× Lucky 7** awards **3 Free Spins**.
   - Free Spins cost `0G` from your bankroll and automatically apply a **2× payout multiplier** on every win.
2. **Consecutive Win Streak Multiplier**:
   - Back-to-back winning spins scale a **Streak Multiplier** (`1× → 1.5× → 2× → 3×`), displayed live in the bonus HUD.
3. **Interactive Levers, Animated Backdrop & Game Feel**:
   - Dual synchronized levers (cabinet lever + extended animated lever on the SPIN button), staggered reel stopping with spring overshoot settle, unified purple-gradient center payline highlighter, quick credit earn/spend delta animations, animated halftone shimmer + floating symbol backdrop, and custom procedural retro arcade SFX (`Assets/Sounds/`).
4. **Win History & Bankroll Refill Modals**:
   - Tracks recent spin outcomes and session stats (`SpinHistoryTracker`) in the **WIN HISTORY** modal, and opens a themed refill confirmation modal (`YES` / `NO`) when credits drop below the minimum bet.

---

## Instructions to Run the WebGL Build

Modern browsers block WebAssembly/Unity WebGL loading over `file://` URLs due to CORS restrictions, so serve `/Build/WebGL` over a local HTTP server:

### Option 1: Python (macOS / Linux / Windows)
```bash
cd Build/WebGL
python3 -m http.server 8080
```
Then open **http://localhost:8080** in your browser.

### Option 2: Node.js (`serve`)
```bash
npx serve Build/WebGL
```

### Option 3: Unity CLI
```bash
unity build run
```

---

## Project Structure

```text
Assets/
├── Animations/          # SpinButtonPulse.anim & SpinButton.controller
├── Prefabs/             # ReelViewport.prefab (RectMask2D + ReelStripView)
├── Scenes/              # MainSlotGame.unity
├── ScriptableObjects/   # SlotMachineConfig.asset & Symbol_*.asset
├── Scripts/
│   ├── Audio/           # SlotAudioController
│   ├── Bonus/           # BonusFeatureManager (Free Spins & Streak)
│   ├── Core/            # RNG, PaytableEvaluator, PlayerWallet, SpinHistoryTracker, SlotGameController
│   ├── Data/            # SlotSymbolData & SlotMachineConfig ScriptableObjects
│   ├── Editor/          # SlotProjectSetupTool & WebGLBuilder
│   ├── Reels/           # ReelStripView & LeverAnimator
│   └── UI/              # SlotHudView, PopupModalView, WinBannerAnimator, AnimatedBackgroundController
├── Sounds/              # Procedural retro WAV SFX (spin, tick, stop, win, jackpot, bonus)
├── Tests/Editor/        # NUnit EditMode unit tests (8 tests in SlotCoreTests)
└── UI/                  # Backgrounds, Machine cabinet layers, Symbols, Buttons, Dialogs
Build/
└── WebGL/               # Ready-to-serve WebGL build
```

---

## Thought Process & Architecture

> 📄 For a concise engineering overview of the spin lifecycle, RNG & payout math, reel kinematics, and assembly layout, see **[WRITEUP.md](WRITEUP.md)**.

1. **Decoupled Core & Testability**:
   - Pure C# domain classes (`WeightedSymbolSelector`, `PaytableEvaluator`, `PlayerWallet`, `BonusFeatureManager`, `SpinHistoryTracker`) have zero dependency on `MonoBehaviour` or scene hierarchy, enabling fast NUnit EditMode testing (`8/8` passing in `Assets/Tests/Editor/SlotCoreTests.cs`).
2. **Unbiased RNG**:
   - Production outcomes use `CryptoRandomNumberGenerator` (`System.Security.Cryptography.RandomNumberGenerator` with rejection sampling to avoid modulo bias) behind `IRandomNumberGenerator`, while `SeededRandomNumberGenerator` allows deterministic simulation and unit tests.
3. **Data-Driven Configuration**:
   - Symbol sprites, RNG weights, multipliers, spin durations, stagger intervals, and bonus parameters live in `ScriptableObject` assets (`SlotSymbolData`, `SlotMachineConfig`), making balancing effortless without touching code.
4. **Pixel-Exact Layered Cabinet & Smooth Reel Physics**:
   - The provided `816×624` cabinet sprites are layered in exact registration order: `ReelBackdrop` → `slot-machine5` shaded reel drum → 3 `RectMask2D` `ReelStripView` viewports → `slot-machine4` cabinet frame → unified purple-gradient `PaylineHighlightBox` → `slot-machine2/3` animated lever.
   - Each `ReelStripView` recycles 5 symbol slots vertically, accelerates smoothly, locks onto the pre-drawn RNG target symbol off-screen above the mask, and settles with a damped overshoot bounce so the target lands cleanly with zero visual pop.
