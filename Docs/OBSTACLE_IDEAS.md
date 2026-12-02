# Cat Express — Obstacle & Mechanic Ideas (Backlog)

- **Date:** 2026-11-30
- **Status:** On hold — brainstorm / backlog for post-Level 20 content (current focus is playtest feedback fixes first)
- **Design anchor:** [`Docs/reference/Cat-Express-GDD.md`](reference/Cat-Express-GDD.md) §9 (*Blockers and special trains*)

## Design Guardrails

All ideas below stay compatible with Cat Express's core rules (`Cat-Express-GDD.md` §9.5):
- **Tap-only input:** No dragging, swiping, or manual switching.
- **Zero timers or impatient passengers:** Difficulty comes from order, capacity, and board coupling, never reaction speed.
- **Deterministic & solver-safe:** Every obstacle works cleanly with the stuck check (`Simulation.IsStuck`) and the level generator's solver.
- **No hidden information:** No RNG outcomes or hidden carriage/passenger colors.

Pure arrow-escape games run out of steam because they only have **one puzzle layer** (spatial unblocking). Cat Express has **two coupled layers** — the **yard** (exit order) and the **loop + 3 stations** (color matching & capacity) — which unlocks obstacles standard arrow games cannot support.

---

## 1. Yard-to-Station Obstacles *(Coupled with the upper loop & stations)*

| Idea | Mechanic | Why it works in Cat Express |
|---|---|---|
| **Active-Station Gate (Color Barrier)** | A striped crossing gate in the yard painted in one coat color. Stays **open only while a station of that color is currently active upstairs** (variant of GDD's *Locked Train*, which unlocks after station completion). | Creates a "don't finish Blue too early" dilemma: players must thread trapped trains through the blue gate *before* completing the blue station. |
| **Key & Padlock Trains** | One train carries a **Key** badge on its engine roof; another train is wrapped in a **Padlock**. Tapping the locked train jiggles the lock; it unlocks as soon as the Key train departs the yard. | Zero-word readability (`Key → Lock`) and allows cross-board dependency chains even between trains that do not physically block each other's lane. |
| **Shuttered Station (Temporarily Closed Platform)** | One of the 3 upper stations starts covered by a pull-down shutter (`🔒 2` — opens after 2 other stations finish, or after a Key train departs). | Playing the opening half of a level with only **2 active station slots** instead of 3 spikes loop-capacity tension without adding visual clutter in the yard. |
| **Roadworks on the Loop** *(GDD §9.4 backlog)* | Traffic cones and a hard-hat cat block a section of the upper loop, lowering loop capacity by **-2** until `N` stations complete. | Creates a strong mid-level "breathing room" payoff when the player breaks through the opening bottleneck. |

---

## 2. Tactile Yard & Train Blockers *(High readability, spatial & capacity twists)*

| Idea | Mechanic | Why it works in Cat Express |
|---|---|---|
| **Neighbor-Melt Ice (Frozen Train)** | A train encased in frosted ice with a crack counter (`2` or `1`). Each crack melts **only when an orthogonally adjacent train leaves the yard** (not on global departures). | Forces local spatial planning ("I must free the train hugging this frozen engine first") instead of mindless clearing elsewhere, with clear audiovisual payoff. |
| **Tandem / Chained Trains** | Two parked trains linked by a chain / twin-whistle badge. Tapping either dispatches **both at once** — allowed only when *both* exit paths are clear and enough combined loop capacity exists. | Creates two-step "aha!" moments where players clear two separate lanes and preserve loop slots for both trains together. |
| **Wooden Tunnel Barricade (One-Way Exit)** *(expanded from GDD §9.4)* | One of the two yard exit tunnels (left or right) starts boarded up permanently or until `N` departures/stations complete. | Changes which side of the yard can drain first and how trains funnel into the loop without changing train pathing rules. |
| **Train Shed / Yard Garage (Deterministic Spawner)** | A 1-cell brick shed on the yard edge displaying the **next engine's nose & color** plus a count (`×2`). Once the train directly in front departs, the queued train rolls straight into that lane. | Lets later levels hold 12–15 trains while keeping the yard grid a finger-friendly `5×5` or `6×6` instead of shrinking cells on mobile. Keeps color info visible (no hidden info). |
| **Chonky Cat / VIP Carriage** | A carriage carrying an extra-round crown cat that takes **2 loop slots** on the upper track, or fills **2 station seats** in one hop. | Strong cat-theme personality plus clear risk/reward around loop capacity vs. fast station completion. |

---

## 3. Notes on Existing GDD §9 Mechanics

From [`Cat-Express-GDD.md` §9](reference/Cat-Express-GDD.md#L406-L428):

- **Keep & prioritize:**
  - **Crossing Gate** (flips open/closed every departure — adds rhythmic odd/even parity puzzles).
  - **Mixed Train** (carriages of multiple colors — strong loop-capacity puzzle since one train visits multiple stations before going home).
  - **Locked Train** (color padlock tied to station completion).
  - **Busy Platform** (6-cat station — cheap to implement, big impact on pacing).
- **Use sparingly:**
  - **Cargo Crate** (1-cell static wall) works best as a *board-shape tool* (L-shaped/donut yards) rather than a headline mechanic.
  - **Luggage Stack** (global departure countdown) is intuitive, though **Neighbor-Melt Ice** drives deeper spatial sequencing than a global counter.

---

## 4. Booster Counterplay Rules

Clear booster interactions keep obstacles fair and give boosters distinct value:

| Booster | Interaction with Obstacles |
|---|---|
| **Crane** | Lifts a train *over* **Cargo Crates**, **Closed Crossing Gates**, and **Physical Blockers** — does **not** bypass an **Ice** block or **Padlock** on the target train itself so locks remain meaningful. |
| **Station Bell** | Primary rescue against **Mixed Trains** circling on the loop or **Active-Station Gates** waiting for a specific station color upstairs. |
| **Treat** | Empties cats directly to stations, breaking stalls on **Busy Platforms** and accelerating **Color-Locked Trains** or **Shuttered Station** unlock counts. |

---

## 5. Suggested Rollout Order *(Post-Level 20 Reference)*

> Held for future milestone planning after current playtest feedback fixes are complete.

1. **Lv 21–25:** Cargo Crates + Key & Padlock Trains *(board shaping + cross-yard dependency chains)*
2. **Lv 26–30:** Neighbor-Melt Ice *(tactile local spatial order)*
3. **Lv 31–35:** 5th Coat (Cocoa) + Crossing Gates *(color variety + open/closed parity rhythm)*
4. **Lv 36–40:** Mixed Trains *(multi-station loop capacity twist)*
5. **Lv 41–50:** Busy Platforms + Shuttered Station / Roadworks *(upper-loop pressure twists)*
6. **Lv 51+:** Yard Garages & Tandem Trains *(late-game complexity without shrinking tap targets)*
