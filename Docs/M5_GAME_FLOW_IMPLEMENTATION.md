# Cat Express M5 Game Flow Implementation

**Draft for Ari’s review · 25 November 2026**

M5 turns the playable board into a session that can start, end, and resume. It covers launch, the Home shell, loading and transitions, level outcomes, progress, hearts and boosters, onboarding, and settings. **M6 is the content pipeline** for generation, solver tooling, and special level elements. **M8 adds the playable Whisker Junction town** and its ticket-funded build tasks. The M5 Home can show the old station and a ticket balance ahead of that work. [Master implementation plan](IMPLEMENTATION_PLAN.md) · [GDD](reference/Cat-Express-GDD.md)

## Player flow

The following routes are proposed for M5. The launch destination and the action after a win belong in the same pure routing rules so Home exposure is easy to adjust and test.

```mermaid
flowchart TD
    Boot --> Splash
    Splash -->|New save| Game[Gameplay and onboarding]
    Splash -->|Returning player| Home
    Home -->|Play Level N| Hearts{Heart available?}
    Hearts -->|Yes| Start[Level Start]
    Hearts -->|No| Refill[Out of hearts]
    Refill -->|Refill succeeds| Start
    Start -->|Play| Game
    Game -->|Settled win| Win[Rewards and Continue]
    Win -->|Another level| Next[Next level in Game scene]
    Next --> Start
    Win -->|Home or end of playlist| Home
    Game -->|Stuck| Fail[Out of moves]
    Fail -->|Recovery succeeds| Game
    Fail -->|Retry| Retry{Heart available?}
    Retry -->|Yes| Start
    Retry -->|No| Refill
    Game -->|Confirmed quit| Home
```

- **First launch.** Go directly from Splash into Level 1 with the board and its first coach cue ready for input. Skip the separate Level Start confirmation on this first entry. M5a can prove the route with the existing board. M5c supplies the full guided sequence. Target under five seconds from app open to the first available train tap. An interrupted attempt restarts from its beginning when the player next plays the saved level.
- **Returning launch.** Show Home with **Play Level N**, where N is the position in the production playlist. Save and resolve levels by stable ID. The current review playlist starts with `lvl-0017` displayed as **Level 1** and includes 20 entries. The same routing works with shorter or reordered catalogs. The Home level list is secondary and its selection rules need review.
- **Continue and Home.** Advance the saved level at a settled win, then let **Continue** start the next level in the existing Game scene. Offer **Home** from the win screen. At the final entry, return Home and show the playlist completion state. When new content extends the playlist, resolve the next uncleared entry. In M8, revisit the first automatic Home visit when a ticket can fund the first station task.
- **Retry and quit.** When recovery succeeds, resume the same attempt. When the loss is final, charge one heart and save it once. Retry checks whether another attempt can start and uses the same level ID. Confirming an in-level quit records the attempt cost and returns Home. The cost of voluntarily restarting before the first move is a review decision. Saving and re-opening the app restores progress and settings.
- **Out of hearts.** On Home and Retry, show the refill panel before starting an attempt. A successful refill returns to the action that opened it. Closing the panel returns to Home or the loss screen. Closing a confirmation during gameplay returns control to the same attempt.

## Screens and UI

| Screen | Contents and behavior |
| --- | --- |
| Splash and transition | Cat Express logo and a short train animation. A full-screen cover intercepts taps during a handoff. Keep the destination covered through its first rendered frame with the board or Home fully bound. |
| Home | Old station backdrop, **Play Level N**, settings gear, secondary level list. Add hearts, coins and tickets as M5b connects the economy. Use a station backdrop that can be replaced by the playable town in M8. |
| Level Start | **Level N**, one line on the new mechanic when applicable, and **Play**. Keep the HUD and board visible behind the panel. |
| Gameplay | Keep the level label, loop meter and booster row. Use the existing `GameHud`, `KitButton` and banner prefab as the starting point. |
| Win | After the last passenger and train animations settle, show **All passengers home!**, coins, tickets, any perfect-run bonus, **Continue** and **Home**. Make actions available when the rewards are legible. |
| Fail | Show the loop’s stuck state, then **Out of moves!** and the reason. Offer **Extra track** where eligible, followed by **Retry** and **Home** after the loss is final. |
| Out of hearts | Next refill timer, **Watch ad**, coin **Refill**, and **Wait**. Use the fake rewarded adapter in M5. |
| Settings | Sound, music, haptics and Reduce Motion. Share the prefab across Home and Game. Show gameplay actions only in Game. |

Use prefab instances and serialized bindings. Keep one EventSystem per interactive scene. Use Cat Express’s 1080 × 1920 Expand overlay canvases, safe areas, and HUD/Banners/Popups sort orders 10/20/30. The transition cover draws above the popup canvas. Animate visual children so layout anchors remain stable. Reduced Motion uses a short fade for transitions and follows the GDD’s guidance on flashes and particles. [UI conventions](conventions/UI-AND-PREFABS.md) · [GDD §§11, 20](reference/Cat-Express-GDD.md)

## Transition and gameplay integration

1. **Boot and route.** `Boot.unity` initializes services idempotently, reads the save, and loads `Splash.unity`. Splash asks pure `FlowRules` which destination to prepare. Keep the scene set `Boot`, `Splash`, `Menu`, and `Game`. Use the Editor scene-loader fallback until the Build Settings list is explicitly approved. Opening `Game.unity` directly continues to support the Level Lab and regression fixtures with isolated progress.
2. **Prepare under cover.** A scene change or in-scene reset enters a single transition that blocks duplicate actions and board input. Prepare required data, bind UI, build the board, and settle the camera before the first visible frame. Reveal as soon as the destination is ready and the exit motion has finished. Use an indeterminate train animation if real progress is unavailable. If setup fails, retain a clear Retry or Home action. Transition timing uses unscaled time.
3. **Replace attempts through the controller.** Reuse `GameController.LoadLevel` and the existing level database. Use the same attempt setup for Next, Retry and Editor-direct play. Centralize cleanup of popup state, HUD, tutorials, feedback and pending transition callbacks so a previous attempt cannot affect the new one. Keep the fixed-tick simulation and separate its input gate from the visual animation.
4. **Settle outcomes once.** Let `LevelFlow` receive simulation events and wait for the corresponding presentation to settle before opening the panel. While a blocking panel is open, pause simulation advancement and reject board and booster input. Guard outcome and navigation actions against repeated taps or stale callbacks. Resume once after a successful revive, clearing the stuck outcome for the current attempt.
5. **Persist the change before navigating.** Store the current and cleared level IDs, coins, tickets, hearts and refill time, booster inventory, settings and tutorial flags in a versioned JSON save. A win updates rewards and progress together. Final losses, quits, refills and booster grants each save as a single operation, with repeated action callbacks guarded per attempt. Use a temp file and replace the prior save. Preserve unreadable saves as `.corrupt`, then start fresh. Use a memory store or temporary directory in tests. Town progress and purchase entitlements get behavior in their own milestones. [Scene and save conventions](conventions/SCENES-AND-SERVICES.md) · [GDD §19.6](reference/Cat-Express-GDD.md)

## Delivery and acceptance

| Slice | Build | Acceptance |
| --- | --- | --- |
| **M5a · Boot, save and Home** | Boot services, pure routing, versioned save, placeholder Home, splash and transition cover. Wire Continue, Retry and Home to the existing attempt setup. | Fresh launch reaches playable Level 1. A returning launch resolves the saved level at Home. Win → Continue and win → Home → Play both reach the correct level. Relaunch preserves progress. Corrupt saves recover. Duplicate taps and failed loads leave the player with a usable action. The Game scene and Level Lab still run directly. |
| **M5b · Outcomes and economy** | Shared popup kit, Level Start, Win, Fail and Out of hearts. Add heart clock, wallets, booster inventory and fake rewarded actions. Add Extra track once S2 is decided. | A settled win grants rewards once. A final loss or confirmed quit charges once. A refill resumes the intended action. Declining revive reaches final loss, and a successful revive resumes the same attempt. Verify tunnel-stuck recovery against the agreed S2 behavior. |
| **M5c · Onboarding and settings** | Guided play for Levels 1–3, booster introductions, hint behavior, persistent settings and production TMP font. | First-run coaching accepts only the intended input. Reload or re-enter Play clears coach and transition state. Settings persist, Reduce Motion is visible in the transition, and the chosen font renders the required glyphs. |

Run pure EditMode cases for route selection, playlist changes and completion, save round-trip and migration, hearts, rewards, and tutorial gates. Run PlayMode cases for launch, transitions, modal input, outcomes, retry, quit, reload and Play re-entry. Replay the production playlist’s stored solutions and the one-cell regression fixtures by ID. Review 360×640, 400×800, 430×932, a simulated notch and a wide viewport. Measure time to first tap on a phone when a device build is authorized. [Verification and layout conventions](conventions/UI-AND-PREFABS.md)

## Decisions for review

| Decision | Proposed direction |
| --- | --- |
| Launch and post-win routing | Fresh save → gameplay. Returning launch → Home. Continue chains levels, and Home is available after a win. Choose the first mandatory town visit in M8. |
| Home level list and playlist completion | Keep the list secondary. Decide whether cleared levels are replayable and how replay rewards work. Show completion on Home at the end of the catalog. |
| Recovery and heart costs | Resolve S2 before implementing Extra track, including the physical loop and tunnel-stuck case. Confirm the restart rule and when a quit is chargeable. |
| Progression tuning | Confirm heart refill and economy values, hint cooldown, and booster unlocks against the production playlist. The draft GDD places Crane at Level 6 and +2 loop at Level 9. |
| Implementation gates | Confirm the M5a/b/c cut, close the existing M4 and Level Lab dependencies in the branch plan, and obtain explicit approval for Build Settings before enabling the scene list. |

## Reference projects

- **Flow-Blast1** informs the covered board setup, reveal after a rendered frame, visually settled result and direct early progression. Its level-10 Home rule and timed loading fill are reference behaviors.
- **Pawtisserie** informs the compact Home, saved-level button, shared Settings popup and prefab UI kit.
- **Sand Drop** informs compact resource counters, the popup stack and a reusable loading overlay that also works during an in-scene reset.
