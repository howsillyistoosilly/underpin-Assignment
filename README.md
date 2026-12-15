# Jackpot Slots — Unity Slot Machine Assignment

A 3-reel classic arcade slot machine built in **Unity 6 (6000.5.7f1, Universal 2D / URP)** using an object-oriented C# architecture, cryptographic weighted RNG, staggered velocity-matched reel animations, retro procedural sound effects, and a WebGL build.

---

## Game Overview

- **Objective**: Spin the 3 reels and match **all 3 symbols** across the center payline to win credits!
- **Controls**:
  - Click the **SPIN** button (or its extended animated lever on the right), click the **Slot Lever** on the cabinet, or press **Space / Enter** to spin.
  - Use the **`<` / `>`** arrow buttons under the Spin button (or **Left / Right** arrow keys) to cycle bet tiers (**10G**, **50G**, **100G**).
  - Top bar displays **Credits**, active **Bonus/Streak status**, **Last Win**, and **WIN HISTORY** (recent spins & session stats).
  - Bottom bar houses **INFO / RULES** (full paytable & bonus breakdown), **SFX: ON/OFF**, and **RESET (`X`)**.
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
3. **Interactive Lever & Game Feel**:
   - Clickable lever (`slot-machine2` / `slot-machine3` recoil), staggered reel stopping with spring overshoot settle, center win pulse animations, and custom procedural retro arcade SFX (`Assets/Sounds/`).
4. **Bankroll Refill & Session Modal**:
   - Running below the minimum bet opens a themed refill confirmation modal (`YES` / `NO`) to restore `1,000G` credits.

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
├── Animations/          # Reserved for animation clips / controllers
├── Prefabs/             # ReelViewport.prefab (RectMask2D + ReelStripView)
├── Scenes/              # MainSlotGame.unity
├── ScriptableObjects/   # SlotMachineConfig.asset & Symbol_*.asset
├── Scripts/
│   ├── Audio/           # SlotAudioController
│   ├── Bonus/           # BonusFeatureManager (Free Spins & Streak)
│   ├── Core/            # RNG, PaytableEvaluator, PlayerWallet, SlotGameController
│   ├── Data/            # SlotSymbolData & SlotMachineConfig ScriptableObjects
│   ├── Editor/          # SlotProjectSetupTool & WebGLBuilder
│   ├── Reels/           # ReelStripView & LeverAnimator
│   └── UI/              # SlotHudView, PopupModalView, WinBannerAnimator
├── Sounds/              # Procedural retro WAV SFX (spin, tick, stop, win, jackpot, bonus)
├── Tests/Editor/        # NUnit EditMode unit tests (SlotCoreTests)
└── UI/                  # Backgrounds, Machine cabinet layers, Symbols, Buttons, Dialogs
Build/
└── WebGL/               # Ready-to-serve WebGL build
```

---

## Thought Process & Architecture

1. **Decoupled Core & Testability**:
   - Pure C# domain classes (`WeightedSymbolSelector`, `PaytableEvaluator`, `PlayerWallet`, `BonusFeatureManager`) have zero dependency on `MonoBehaviour` or scene hierarchy, enabling fast NUnit EditMode testing (`Assets/Tests/Editor/SlotCoreTests.cs`).
2. **Unbiased RNG**:
   - Production outcomes use `CryptoRandomNumberGenerator` (`System.Security.Cryptography.RandomNumberGenerator` with rejection sampling to avoid modulo bias) behind `IRandomNumberGenerator`, while `SeededRandomNumberGenerator` allows deterministic simulation and unit tests.
3. **Data-Driven Configuration**:
   - Symbol sprites, RNG weights, multipliers, spin durations, stagger intervals, and bonus parameters live in `ScriptableObject` assets (`SlotSymbolData`, `SlotMachineConfig`), making balancing effortless without touching code.
4. **Pixel-Exact Layered Cabinet & Smooth Reel Physics**:
   - The provided `816×624` cabinet sprites are layered in exact registration order: `ReelBackdrop` → 3 `RectMask2D` `ReelStripView` viewports → `slot-machine5` glass overlay → `slot-machine4` cabinet frame → `slot-machine2/3` animated lever.
   - Each `ReelStripView` recycles 5 symbol slots vertically, accelerates smoothly, locks onto the pre-drawn RNG target symbol off-screen above the mask, and settles with a damped overshoot bounce so the target lands cleanly with zero visual pop.
