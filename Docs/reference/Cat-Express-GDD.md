# Cat Express — Game Design Document

| | |
| --- | --- |
| **Working title** | Cat Express (name pending a store and trademark search) |
| **Document version** | 1.0, matching prototype Mode B (18 Nov 2026 build) |
| **Updated** | 2026-11-19 |
| **Design and development** | Ari (solo) |
| **Engine** | Unity 2D (C#), URP 2D renderer |
| **Playable prototype** | [Cat Express – Mode B (HTML)](https://claude.ai/artifact/TzfTUfegieNBqGcC3pZPRD) |
| **Related docs** | Cat Express – Art Brief for Image Generation; Pawtisserie GDD (previous project, same format) |

Cat Express is a hybrid-casual puzzle game for phones. Trains full of sleeping cats are parked in a crowded yard. **Tap a train to send it off.** It can only leave if nothing is in front of its engine. Departing trains drive around the yard, through a tunnel and onto a loop track above, where they circle past three stations. Each carriage carries one cat, and the cat hops off at the station that asks for its colour. Empty trains go home to the cat house. **The loop has limited space:** send trains in the wrong order and it fills with trains nobody is waiting for. One-line pitch: **tap the right train out of the jam, and every cat gets home.**

How to read this document:
- **Sections 1–3:** the vision, market and world.
- **Sections 4–12:** the game rules, UI and feedback. This is the spec the Unity build must match.
- **Sections 13–18:** content, meta, economy and data.
- **Sections 19–22:** technical design and production.
- **Section 23:** appendices (glossary, prototype levels, asset and sound file lists).

Values marked **TBD** are open decisions. Values marked *(proto)* are what the HTML prototype uses today; they are starting points for tuning, not final numbers.

---

## Contents

1. [Game summary](#1-game-summary)
2. [Market and positioning](#2-market-and-positioning)
3. [World, IP and art direction](#3-world-ip-and-art-direction)
4. [Core gameplay](#4-core-gameplay)
5. [Game objects](#5-game-objects)
6. [Rules and order of operations](#6-rules-and-order-of-operations)
7. [Win, fail and revive](#7-win-fail-and-revive)
8. [Boosters](#8-boosters)
9. [Blockers and special trains](#9-blockers-and-special-trains)
10. [Controls, input and hints](#10-controls-input-and-hints)
11. [Screen layout and UI](#11-screen-layout-and-ui)
12. [Feedback, juice and audio](#12-feedback-juice-and-audio)
13. [Onboarding](#13-onboarding)
14. [Level design](#14-level-design)
15. [Meta: Whisker Junction, the cat station town](#15-meta-whisker-junction-the-cat-station-town)
16. [Hearts](#16-hearts)
17. [Economy and monetization](#17-economy-and-monetization)
18. [Analytics and KPIs](#18-analytics-and-kpis)
19. [Technical design (Unity)](#19-technical-design-unity)
20. [Accessibility and localization](#20-accessibility-and-localization)
21. [Production plan](#21-production-plan)
22. [Risks, decisions and open questions](#22-risks-decisions-and-open-questions)
23. [Appendices](#23-appendices)

---

## 1. Game summary

| | |
| --- | --- |
| Genre | Hybrid-casual puzzle: "unjam" (tap-to-exit) plus colour sort |
| Platform | iOS and Android phones, portrait, one hand |
| Session | 1–3 minutes per level; 5–15 minute play sessions |
| Audience | Casual players, mostly women 16–40 but built for everyone; fans of jam, sort and "tap away" games who like cute, cosy themes |
| Business model | Free to play, hybrid: rewarded ads, interstitials, IAP (coins, bundles, no ads) |
| Core verb | **Tap** a train |
| Fail pressure | The loop has a limited number of carriage spaces. A full loop where no train can unload and no train can leave is a loss. |

### 1.1 Design pillars

1. **Readable in 3 seconds.** A train leaves in the direction its engine faces. A cat goes to the station of its colour. Nothing else needs explaining.
2. **One tap, a whole journey.** Every tap pays off with a long, satisfying animation: the train pulls out, rides the yard ring, vanishes into a tunnel, pops out on the loop and drops cats off one by one. The spectacle must read with the sound off.
3. **Order matters, not reflexes.** There are no timers. The puzzle is choosing *which* free train to send *now*, so the loop never fills with trains nobody wants.

### 1.2 What makes it different

- Tap-to-exit train games already exist (2.1), but in them a train leaving the board is the end of its story. In Cat Express, **leaving the yard is the start**: the loop and the stations turn each exit into a delivery that the player watches and plans around.
- The loop is a **visible, shared capacity**. It works like the slot bar in sort games, but the player sees trains physically filling it and leaving it.
- Cats are the passengers, so the IP is in every second of play: sleeping cats in carriages, a conductor cat in each engine, cats hopping onto platforms, empty trains going home to a cat house.
- Trains are snake-like paths of 2–4 cars, so they bend around each other. That keeps the "cats are liquid" charm of the earlier cat-escape idea, with a theme that bends naturally.

### 1.3 Inspirations

| Reference | What we take |
| --- | --- |
| *Cats Organized Neatly*, *Arrows* puzzles | Free-if-the-path-ahead-is-clear exit rule; bendy bodies |
| Bus Sort / Bus Jam games | Colour-matched passengers, a holding area that can fill up as the fail state |
| Train Out / Train Away / Trains Out 3D | Train jam on a grid, tap to depart |
| Metro Sort | Trains and passengers sorted by colour |
| Loop Train 3D | Trains on a loop picking up passengers (closest overlap; see 2.1) |
| Mini Metro | Capacity pressure on a train network; calm, readable map art |
| Homescapes / Royal Match | Build-a-place meta paid for by level wins |

---

## 2. Market and positioning

- **Why hybrid-casual.** Classic logic puzzles cost far more to acquire users for and are dominated by large studios. Hybrid-casual jam and sort games sell on how the core action looks in a short video.
- **Positioning:** "the cosy train-jam game where every tap sends cats home." It sits next to Bus Jam and Train Out-style games in the store, but leads with character and a long, watchable payoff per tap.
- **What must be true for this to work:** the core action has to look satisfying in a silent 15-second clip, and a viewer has to understand the goal from one frame. The jammed yard, the train escaping, the loop and the cats hopping onto platforms are built for that.
- **Not a goal:** competing with deep logic puzzles, or with narrative-heavy decoration games, in v1.

### 2.1 Competitors (researched 18 Nov 2026)

| Game | What it does | Overlap with Cat Express |
| --- | --- | --- |
| **Loop Train 3D** (Bugbomb, 2025) | Launch trains in the right order to pick up passengers on a loop; passengers get impatient; avoid overcrowding | **Highest.** Study before the market test. |
| **Train Away!** (iOS, Oct 2025) | Tap trains in the right order to clear a jammed station | Yard mechanic |
| **Train Out!** / **Train Out: Escape Puzzle** (Mad Pixel, Dec 2024, ~2K installs) | Tap trains; they move in their arrow direction and exit | Yard mechanic |
| **Trains Out 3D** | Swipe trains along their own rail to their exits | Yard mechanic |
| **Metro Sort** | Tap a train, then a station; passengers of the train's colour board | Colour sort with trains |
| **Train Miner** (Azur Games, ~19.8M installs) | Idle merge of carriages | Proves trains can earn on mobile; different genre |

**Reading:** tap-to-exit train puzzles are crowded. The yard alone is not new. What sets Cat Express apart is the never-stopping loop with visible capacity, cat passengers delivered to stations, and an original cat IP.

---

## 3. World, IP and art direction

### 3.1 Setting

A working railway in open countryside, seen from a tilted overhead camera. The loop track, three stations and the cat house sit on a raised grass plateau; below it is the train yard on lower ground, where the trains are parked, with a ring of real rails around it. Tunnels cut through the terrain and lead from the yard up to the plateau. Empty trains go home to a cosy red cat house at the right edge of the screen.

The meta world is **Whisker Junction**, a small railway town run by cats (section 15).

### 3.2 The mascot: the conductor cat

| | |
| --- | --- |
| Working name | **TBD.** Candidates: *Mochi*, *Biscuit*, *Captain Pip*. Check store and trademark conflicts before art production. |
| Look | Fluffy white cat with pink ear insides, blush, happy eyes, and a small navy conductor's cap with a gold badge (art already exists: `cat_conductor.png`). |
| Personality | Proud, kind and a bit fussy about timetables. Waves passengers off; sulks when the loop jams. |
| Role in play | Rides in every engine's cab. Stays upright while the train turns. |
| Role in UI | Level start card, tutorial coach, win and fail panels, town guide. |

**Expression set (minimum for production):** happy (default), proud (station complete), worried (loop nearly full), sad (out of moves), celebrating (win).

### 3.3 Trains and passengers

Each train colour matches one cat coat. Players must never need colour alone (section 20): every coat also has a distinct pattern.

| ID | Coat / train | Body | Dark trim | Light | Pattern cue |
| --- | --- | --- | --- | --- | --- |
| 0 | Ginger | `#F2A060` | `#B4632D` | `#FFD9B0` | Orange tabby stripes |
| 1 | Sky blue | `#6FB7E8` | `#2F72A8` | `#D6EEFD` | Blue tabby stripes |
| 2 | Black | `#4A4856` | `#1B1A24` | `#7C7A86` | Solid dark, faint stripes |
| 3 | White | `#F4EFE8` | `#A9A3BA` | `#FFFFFF` | White with grey stripes |
| 4 | Cocoa | `#9A6A45` | `#4A2E1A` | `#D9B897` | Brown tabby (art ready; not yet used in levels) |
| 5+ | **TBD** (candidates: calico, pink/strawberry, mint) | — | — | — | Must add a new pattern, not only a new colour |

### 3.4 Theme mapping (mechanic → world)

| Mechanic | In the game |
| --- | --- |
| Grid | Train yard (sandy board) |
| Object that exits | Train: engine + 1–3 carriages |
| Passenger | Sleeping cat, one per carriage |
| Target (3 per request) | Station platform with a colour sign |
| Request queue | Hidden timetable of upcoming station colours |
| Holding area (fail state) | The loop track; its space is the loop meter |
| Exit route | Ring of track around the yard → input portal → output portal → loop |
| Leaving the game | Empty trains go to the cat house (HOME) |
| Blocked tap | The engine toots and wiggles; the blocker shows "!" |

### 3.5 Visual direction

- **Style:** soft, rounded 3D art under a tilted orthographic camera, gentle cel shading, soft darker outlines (not black), light from the top left. No real train brands, no text on art.
- **Palette:** train colours in 3.3; terrain, ground and track-bed colours **TBD** (set by the terrain materials); rails `#B0B1BE` with outline `#5A4E55`; cream UI panels `#FFF8EE`; ink `#4A3B36`; warning red `#F0627A`; amber `#F2A33A`; meter green `#6DBE5A`.
- **Type:** Fredoka (rounded display and UI). Check Vietnamese diacritics before committing.
- **Effects language:** steam puffs, sparkles and soft bounces. Never fire, smoke clouds or crashes.

---

## 4. Core gameplay

### 4.1 Goal of a level

Deliver every cat. The level is **won when every train has gone home and every station has closed**. There is no move limit and no timer.

### 4.2 The loop

```mermaid
flowchart TD
    A[Tap a train in the yard] --> B{Path ahead of the engine<br/>clear to the yard edge?}
    B -- no --> T[Toot! Train wiggles,<br/>blocker shows '!'<br/>counts as a toot]
    B -- yes --> C{Enough loop space<br/>for its carriages?}
    C -- no --> N[No room! Refused,<br/>nothing else happens]
    C -- yes --> D[Train drives off the yard,<br/>along the ring, into the input portal]
    D --> E[Waits in the tunnel until<br/>there is a gap on the loop]
    E --> F[Comes out of the output portal<br/>and joins the loop]
    F --> G[Circles the loop.<br/>Each carriage passing a station of its colour<br/>drops its cat]
    G --> H{Station has 3 cats?}
    H -- yes --> I[Station done: bell + sparkles,<br/>then shows the next colour<br/>or closes]
    G --> J{Train empty when it<br/>reaches the switch?}
    J -- yes --> K[Goes HOME to the cat house,<br/>frees its loop space]
    J -- no --> G
    K --> W{All trains home and<br/>all stations closed?}
    W -- yes --> WIN[Win]
    G --> S{Stuck? No train can unload,<br/>none is moving toward the loop,<br/>no train can leave and fit}
    S -- yes, boosters left --> SB[Hint: try a booster]
    S -- yes, no boosters --> L[Out of moves]
```

### 4.3 The tension

- **The loop is the budget.** Each level has a loop capacity (5–12 carriage spaces *(proto)*). Engines don't count; only carriages do. A train takes space from the moment it leaves the yard until it turns off to the cat house.
- **Only three stations are open.** A train whose colour isn't wanted right now just circles, taking space. The player must send trains whose cats are wanted, and free the ones blocking them, in a good order.
- **Trains block each other in the yard.** A train can only leave if the straight line ahead of its engine is clear. Wanted trains are often buried.
- **The tap is never punished, only the plan.** A blocked tap or a "No room!" tap does nothing harmful. Players lose only when the whole situation is stuck, so they never lose to a misclick.

### 4.4 Session flow

1. **Town** (home screen).
2. **Level start card:** level number, a one-line note on anything new, pre-level boosters (TBD).
3. **Play.**
4. Either the **win panel** (tickets, coins) or the **fail panel** (revive offer, then retry).
5. Back to the town, or straight to the next level.

Failing costs a heart (section 16). Quitting mid-level counts as a fail.

---

## 5. Game objects

### 5.1 The yard (grid)

| Rule | Value |
| --- | --- |
| Size | 3×4 (level 1) up to 6×6 *(proto)*; 7×8 max for production **TBD** (cell size limits on phones) |
| Contents | Trains; empty cells; blockers (section 9) |
| Gravity / refill | None. The yard only empties. |
| Cell size | Fitted to the screen: up to 60 px on a phone; 44–52 px on 6×6 boards *(proto)* |
| Exit rule | A train is **free** if every cell in a straight line from its engine, in the engine's facing direction, up to the yard edge, is empty |

### 5.2 Trains

| Field | Meaning |
| --- | --- |
| `cells` | Ordered list of grid cells; `cells[0]` and `cells[1]` are the two-cell engine in production. Subsequent cells are carriages. Each touches its predecessor and carriage paths may bend. |
| `dir` | The engine faces from `cells[1]` toward `cells[0]`. |
| `color` | Coat/train colour (3.3) |
| Length | 3–5 cells in the first production set: a two-cell engine and 1–3 carriages. The prototype regression levels use a one-cell engine. |
| Passengers | One sleeping cat per carriage, all the train's colour (mixed trains are a later special, 9.2) |

**Train states:**

```mermaid
stateDiagram-v2
    [*] --> Idle: parked in the yard
    Idle --> Exit: tapped, free and fits
    Idle --> Lifted: Crane booster
    Lifted --> Tunnel: lifted off the board (0.6 s)
    Exit --> Tunnel: drove the ring into the input portal
    Tunnel --> Emerge: gap on the loop
    Emerge --> Loop: joined the top straight
    Loop --> Loop: drops cats at matching stations
    Loop --> Depot: empty at the switch
    Depot --> Gone: inside the cat house
    Gone --> [*]
```

### 5.3 Stations

- **Three platforms**, inside the loop. Each shows a sign in its colour with "N more", and three dashed spots that fill with curled cats.
- Each open station asks for **3 cats** of one colour (`REQ = 3`).
- Station states: **Open** (asking) → **Done** (3 cats: "✓ thanks!", bell, sparkles) → after 0.7 s, it takes the **next request** from the timetable, or becomes **Closed** if none are left.
- Passengers drop off from either long side of the loop: each platform has a drop point on the top straight and on the bottom straight, at its x position.

### 5.4 The timetable (station requests)

- A level has a list of requests (colours). The first three open at the start; each finished station takes the next one in order.
- The timetable is **hidden in the production UI** (decision, 18 Nov). Players react to the three open stations only.
- The generator guarantees that each colour's total carriages equal 3 × that colour's requests, so every cat has a seat on a platform and every platform fills.

### 5.5 The loop

| Rule | Value |
| --- | --- |
| Shape | Stadium (two straights and two half-circles), running **clockwise** |
| Capacity (`cap`) | Number of **carriages** allowed on the loop at once; engines are free *(decision, 18 Nov)* |
| Counted load | Carriages of every train that has left the yard and hasn't turned off home: states Exit, Lifted, Tunnel, Emerge, Loop |
| Entry | Trains enter from the output portal onto the top straight. They wait in the tunnel until there's a gap of (train length + 1.6) cars behind the entry point and 1 car ahead |
| Switch | At the far right end of the loop. An **empty** train turns off there onto the HOME branch; a train with cats left keeps circling |
| Speed | 1.3× the yard speed *(proto)* |
| Physical size | The loop is drawn so its longest possible line of trains (any set whose carriages fit `cap + 2`, with spacing) fills at most 92% of it. Loop cars are drawn smaller than yard cars to make this fit |

### 5.6 The yard ring and portals

- A ring of track runs around the yard. A departing train drives off its edge of the yard onto the ring, follows it to the top, and enters the **input portal** (a stone tunnel mouth between the yard and the loop).
- Routes: up → straight to the top lane; left/right → along that side, then the top lane; down → along the bottom lane, around the nearer corner, up the side, then the top lane. Corners are rounded.
- If two trains arrive at the input portal from opposite sides, the closer one goes first; the other waits just before the merge.
- The **output portal** sits at the top of the grass. Trains come down out of it and curve onto the top straight of the loop.
- The ring and portals carry no rules beyond travel time and order. They exist so the player can always see where a tapped train goes.

### 5.7 The cat house (HOME)

A red cat house at the right edge, partly off screen. Empty trains drive in and disappear. A train frees its loop space the moment it turns off at the switch.

---

## 6. Rules and order of operations

This section is the exact behaviour the Unity build must reproduce. It matches the prototype (Mode B).

### 6.1 Tapping a train

Checks run in this order:

1. **Loop space:** if `load + carriages(train) > cap`, refuse. The train wiggles, the loop count sign emphasizes (red highlight, pop and vibration), the loop track flashes red, and the brake sound plays. *Not counted as a toot; no other effect.*
2. **Crane armed:** if the Crane booster is armed, the train is lifted off regardless of blockers (8.1).
3. **Path:** if the line ahead of the engine is blocked, the train wiggles with "Toot!", the first blocking train wiggles with "!", the brake sound plays. *Counted as a toot* (used for the perfect-run bonus, 17.1).
4. Otherwise the train **departs**: whistle, steam burst, and it starts its exit route (5.6). Its carriages count toward the load immediately.

### 6.2 Travel

- Yard speed: 4.2 cells per second *(proto)*. Loop speed: 1.3× that in screen distance.
- Carriages follow the engine's exact path (path-history following), so trains bend around corners.
- Tunnel queue: first in, first out. The head of the queue emerges when the loop gap rule (5.5) allows, and no other train is emerging.

### 6.3 Dropping passengers

Every frame, for each train on the loop, for each carriage that still has its cat:
- If the carriage **crosses** a station's drop point this frame, and that station is **Open**, its colour matches, and it still needs cats (`need > 0`), then the cat hops off.
- `need` drops by 1 immediately (so two carriages can't both claim the last spot). The cat flies to the next empty spot on the platform in 0.38 s, then lands and counts toward `have`.
- Each carriage drops at most one cat, and only at one station per crossing.

### 6.4 Station completion

When `need = 0` and `have = 3`: the station is **Done** (bell, sparkles). After 0.7 s, it takes the next request (pop-in animation) or **Closes**.

### 6.5 Going home

When an engine passes the switch with **no cats left** in the train, the train turns off to the cat house. Its carriages stop counting toward the load at that moment.

### 6.6 Stuck check (the only way to lose)

The level is **stuck** when all of the following are true:
1. No cat is in flight, and no station is in its Done pause.
2. No train is in Exit, Lifted, Tunnel, Emerge or Depot (nothing is on its way).
3. Every train on the loop still carries cats, and none of them match an Open station that needs cats.
4. No train in the yard is both free (6.1 step 3) and fits in the loop space.

If the level stays stuck for **0.9 s**:
- **Boosters left:** show a toast, "Stuck! Try a booster below", and keep waiting.
- **No boosters left:** **Out of moves** (section 7).

Checking for stuck *only when nothing can change* is a deliberate rule (decision, 18 Nov): tapping a wrong train never loses the level.

### 6.7 Win check

The level is won when every train is **Gone**, every station is **Closed** and no cat is in flight. The win panel opens 0.25 s later.

---

## 7. Win, fail and revive

### 7.1 Outcomes

| Outcome | Trigger | Result |
| --- | --- | --- |
| **Win** | 6.7 | Win panel: tickets, coins, perfect-run bonus if no toots. *(proto: 1–3 stars instead — 3 with no toots, 2 with up to 2 toots, else 1. Replaced by the perfect-run coin bonus in production, TBD.)* |
| **Out of moves** | Stuck for 0.9 s with no boosters left (6.6) | Fail panel with a revive offer, then Retry |
| **Quit** | Player leaves mid-level | Counts as a fail (costs a heart) |

### 7.2 Revive: one ad fixes it

The revive must always get the player unstuck in one go, so nobody has to watch two ads in a row.

| Revive | Effect | Price |
| --- | --- | --- |
| **Extra track** | Malleable loop capacity: `+3` minimum slots, scaling up so at least one free parked train fits immediately | Rewarded ad or coins (**TBD**, suggestion 150) |

- Revive limit: **1 per attempt via ad**, more with coins only (**TBD**).
- After a revive, the stuck check restarts from zero.
- The proto has no revive yet; it shows the fail panel with Retry.

### 7.3 Fail panel copy

- Title: "Out of moves!"
- Body: "The loop is full of trains with nowhere to go, and no train in the yard can leave."
- Buttons: **Extra track** (ad / coins), **Retry** (costs the heart already spent).

---

## 8. Boosters

In production, boosters are an **inventory that carries across levels**, bought with coins or earned (17), and each booster starts with **1 stock + 1 free first-time use**.

| Booster | Effect | Rules |
| --- | --- | --- |
| **Crane** | Lifts any parked train straight off the yard, even a blocked one, and drops it into the tunnel queue | Tap Crane to arm it (button toggles), then tap a train. Still needs loop space; a "No room!" tap disarms it without using it. Tap Crane again to cancel. |
| **Station Bell** | Swaps mismatched open stations with queued timetable colours matching committed loop or free yard trains | Instant 1-tap. Pushes each replaced station's remaining demand back into the timetable queue. Refuses without spending a charge if no better match is queued. |
| **Treat** | Completes an open station by pulling matching cats directly from loop trains, then blocked yard trains, then free yard trains | Tap Treat to arm it (auto-fires immediately if only 1 station is open), then tap an open station. Emptied carriages turn grey and muted; emptied yard trains enter the rails (free trains drive onto the ring, blocked trains lift and place onto the ring) and escape swiftly with `0` loop load (bypassing straight to the cat house if the loop is physically full). Emptied committed trains drop out of loop load immediately, and partially emptied yard trains count only their remaining cats toward loop capacity. |

- **Hint** is removed from the booster bar and runs automatically as a passive **10 s idle nudge** (section 10).
- **At 0:** the badge turns into a green `AD`; tapping plays a rewarded ad and grants +1.
- **Unlocks:** Station Bell at level 5–6; Crane at level 8–9; Treat at level 12–14 (each with a free first-time use). **TBD** after playtests.
- **Pre-level boosters (proposed, TBD):**
  - *Long loop:* start with +2 loop space.
  - *Extra platform:* a 4th station opens for this level.
- Boosters are disabled during the scripted tutorial and while a panel is open.

---

## 9. Blockers and special trains

Introduce one new element at a time, on an easier level, then push it a level or two later, then mix it with the others ("complexity staircase"). Every element must work with the stuck check (6.6) and the generator's solver (14.3).

### 9.1 Yard blockers

| Blocker | Rule | Stuck-check impact | Art / SFX | First level |
| --- | --- | --- | --- | --- |
| **Cargo crate** | Static 1-cell block. Never moves, never clears. Blocks exit lines. | None (just part of the board) | Wooden crate with a paw stamp; soft "thunk" when it blocks a toot | 11 |
| **Luggage stack** | 1-cell block with a counter (1–3 suitcases). Every train departure removes one suitcase; at 0 the cell is empty. | A stack still counting down means future departures can free things; the check stays correct because it needs a free, fitting train anyway | Stack of cute suitcases with a number; "pop" per suitcase | 21 |
| **Crossing gate** | A gate on a cell or yard edge that is open or closed. It flips after every departure. A closed gate blocks exit lines like a wall. | The check must treat a closed gate as blocking; flips happen only on departures, so no hidden timers | Red-white barrier arm with a light; "ding-ding" on flip | 31 |

### 9.2 Special trains

| Special | Rule | Stuck-check impact | Art / SFX | First level |
| --- | --- | --- | --- | --- |
| **Freight train** | Carriages carry cargo, no cats. It counts toward loop space, and goes straight home at the switch on its first pass. | Counts as "on its way" until it turns off (never stuck on the loop) | Flat cars with boxes; deeper whistle | 16 |
| **Locked train** | A padlock in one colour. It can't leave until a station of that colour completes. Tapping it while locked shows the lock; not counted as a toot. | Locked trains are not free (6.6 step 4) | Padlock bubble; unlocks with a "click" and sparkle | 26 |
| **Mixed train** | Carriages carry cats of different colours. Each drops at its own station. The train goes home only when all its cats are delivered. | Unloadable if *any* of its cats match an open station | Each carriage shows its cat's colour; sign above the engine lists them | 36 |
| **Express train** | 5–6 cells long (4–5 carriages). | Normal | Longer engine variant | 41 |

### 9.3 Station specials

| Special | Rule | First level |
| --- | --- | --- |
| **Busy platform** | One station asks for 6 cats instead of 3 (two trains' worth). Sign shows "6 more". | 46 |

### 9.4 Backlog (later)

1. **Turntable:** a cell that turns a parked train's engine 90° after each departure.
2. **Roadworks:** a closed section of loop lowers capacity by 2 until a set number of stations complete.
3. **One-way portal:** the input portal only accepts trains arriving from one side.

### 9.5 Don't use

- Real-time timers or passengers that get impatient (that's Loop Train 3D's angle, and it breaks pillar 3).
- Random outcomes, or hidden carriage colours.
- Anything that moves trains in the yard on its own.
- Anything that can make a level lose while the player is waiting.

---

## 10. Controls, input and hints

**Tap is the only gameplay input.**

| Input | Behaviour |
| --- | --- |
| Tap a parked train (any of its cells) | 6.1 |
| Tap Crane, then a train | Lift (8) |
| Tap a booster button | Booster effect (8) |
| Tap restart (top right) | Restart the level (costs a heart if moves were made, **TBD**) |
| Tap sound (top right) | Mute / unmute |

- **Hit area:** the train's grid cells. On small boards, add a 15% margin around each cell **TBD**.
- **Idle hint (production, TBD):** after 8 s with no tap on levels 1–5 (12 s later), pulse the Hint target automatically.
- **Haptics (production):** light tick on departure, double tick on a toot, soft buzz on "No room!", success pattern on station done.

---

## 11. Screen layout and UI

### 11.1 Layout (portrait, top to bottom)

| Zone | Share of the play area | Contents |
| --- | --- | --- |
| Header | one slim row | Level label ("B · 3/8") and name; restart and sound buttons |
| **Loop zone** | **31%** | Grass plateau; loop; 3 stations inside it; output portal top left; **LOOP meter** across the top; HOME branch and cat house at the right edge |
| **Yard zone** | the rest | Input portal at the top; yard ring; the board |
| Footer | one row | Booster buttons (Crane, +2 loop, Hint); level dots *(proto only)* |
| Tip | floating label | Tutorial text on levels 1–2, over the bottom of the play area |

### 11.2 Responsive rules

- The play column keeps phone proportions: **width ≤ 0.64 × height**. On wider screens (tablets, desktop browser) the column is centred and the sides are filled by the scene background (fill **TBD**).
- Yard cell size = the smallest of: (height budget) / (rows + 1.5 above + 0.8 below), (column width) / (cols + 2 × 0.68), and 60 px.
- Loop car size is fitted so the longest possible set of trains fills at most 92% of the loop (5.5).

### 11.3 The loop meter

- A small sign on the board, under the loop and centred between the loop and the yard tunnels. It shows the count as "load/capacity" (for example "2/5"), in the Pixel Pop counter model recoloured cream and brown.
- Count colour by fill: green below 70%, amber up to full, red when full. The count punches when it changes.
- When full, the sign pulses red. On a "No room!" tap it flashes red.
- The loop track itself glows in the same colour, stronger as it fills, pulsing when full.

### 11.4 Panels

| Panel | Title | Body | Buttons |
| --- | --- | --- | --- |
| Level start | "Level N" | One line on anything new | Play; pre-level boosters (TBD) |
| Win | "All passengers home!" | Tickets and coins earned; perfect-run bonus | Continue (+ double coins via ad, TBD) |
| Fail | "Out of moves!" | 7.3 | Extra track, Retry |
| Out of hearts | "Out of hearts" | Timer to next heart | Watch ad (+1), Refill (coins), Wait |

### 11.5 Text bubbles on trains

| Bubble | When | Colour |
| --- | --- | --- |
| "Toot!" | Blocked tap, on the tapped train | Dark text |
| "!" | On the first blocker | Red text |
| Padlock | Locked train tapped (9.2) | Icon |

The bubble art is `ui_bubble.png`, sliced so its rounded ends and tail keep their shape while the middle stretches.

---

## 12. Feedback, juice and audio

### 12.1 Moments

| Moment | Visual | Audio |
| --- | --- | --- |
| Departure | Steam burst (3 puffs), train pulls out | `whistle` (two-blast steam whistle) |
| Blocked tap | Train wiggles, "Toot!", blocker "!" | `brake` |
| No room | Train wiggles; loop sign pops, vibrates and highlights red; loop track flashes red | `brake` |
| Moving engines | Steam puff every 0.26–0.34 s, drifting up and fading; none inside portals or the cat house | — |
| Emerging from the output portal | Train comes out of the dark arch | `chuff` (four chuffs speeding up) |
| Joining the loop | — | `clack` (rail clicks) |
| Cat hops off | Cat flies to the platform in its jumping pose, lands curled, 2 small sparkles | `mew` / `mew2`, alternating, slight pitch variation |
| Station done | Burst of 8 sparkles; sign reads "✓ thanks!" | `bell` (ding-dong) |
| New station request | Sign pops in | — |
| Going home | Train drives into the cat house | `home` (low soft whistle) |
| Loop filling | Meter slots and loop glow go green → amber → red | — |
| Stuck with boosters | Toast "Stuck! Try a booster below" | — |
| Win | Win panel | `win` (bell arpeggio + toot) |
| Out of moves | Loop flashes red, fail panel after 0.7 s | `jam` (sad falling whistle) |

### 12.2 Sound

- **SFX:** the ten sounds above are original, synthesised for this game (no third-party licence). The generator script is kept so they can be re-tuned. Total size 92 KB as 64 kbps mono MP3.
- **Still needed (production):** UI button tap, booster arm/use, crane lift and drop, padlock unlock, crate thunk, suitcase pop, crossing-gate ding-ding, town build/upgrade, heart refill, coin collect, ticket earned.
- **Music:** light, bouncy acoustic (ukulele, glockenspiel, soft brushes), 90–110 BPM, in the spirit of a toy train set. A calmer town theme. **TBD.**
- **Settings:** separate toggles for music, SFX and haptics.

---

## 13. Onboarding

### 13.1 Prototype tips

- Level 1: "Tap a train: it leaves the yard and rides up to the loop."
- Level 2: "Passengers hop off at their colour's station. Empty trains go HOME."

### 13.2 Production tutorial (levels 1–3, TBD details)

| Level | Teaches | Guidance |
| --- | --- | --- |
| 1 | Tap a free train; watch the whole journey | Pointing hand on the one free train; other trains dimmed until it leaves |
| 2 | Blocked trains; colours and stations | Hand points at a blocked train first ("Toot!" shows what blocks it), then at the blocker |
| 3 | The loop meter | Meter highlighted; coach: "Send trains whose cats are wanted, or the loop fills up." |
| 6 / 9 | Crane / +2 loop | Free booster with a pointing hand on a level designed to need it |

### 13.3 First-impression targets (to check in playtests)

- Time from app open to first tap: **under 5 s** without help.
- Level 1–3 completion: **near 100%**.
- Players who need a spoken hint in levels 1–3: **none**.

---

## 14. Level design

### 14.1 Level data

*The prototype's original shape ("v1": `name`, `w`, `h`, `cap`, `queue`, `trains[cells, dir, color]`, `solution` by train index, `rate`, `rounds`) is kept in `Docs/reference/levels-v1.json`. The full design, field reference and validation rules are in `Docs/LEVEL_DATA_DESIGN.md`. For a production example, see `Assets/CatExpress/Data/Levels/lvl-0017.json`. Prototype level 3 is in `Assets/CatExpress/Data/Levels/Regression/lvl-0003.json`.*

One level is one JSON file (schema 2). A separate playlist file gives the order of the levels.

| Field | Type | Example | Notes |
| --- | --- | --- | --- |
| `id` | string | `"lvl-0003"` | Never reused or renamed. The level number is the position in the playlist. |
| `name` | string | "Two platforms" | Shown on the start card |
| `note` | string | `"note.crate"` | Localisation key for the "what's new" line (4.4) |
| `origin`, `stage` | string | `"prototype"`, `"ready"` | Where the level came from, and how far it is built (`layout`, `coloured`, `timetabled`, `solved`, `ready`). Only `ready` ships. |
| `grid` | object | `{ "w": 4, "h": 5 }` | Yard size in cells |
| `rules` | object | `{ "cap": 5 }` | `cap`: loop capacity in carriages (engines free). `stations` defaults to 3. |
| `trains` | object[] | | Each: `id`, `color`, `cells` (engine first). The direction is **derived** (engine cell minus first carriage cell), not stored. |
| `blockers` | typed objects | | Reserved. Types are added with the 9.1 elements. |
| `timetable` | object[] | `[{ "color": 1 }, ...]` | Station requests in order; the first 3 open at start. Optional `count` (default 3; a busy platform is 6, 9.3). |
| `solution` | object | `{ "taps": [1, 4, 0, 2, 3], "for": "sha256:..." }` | One solving tap order by **train id**, from the solver; `for` is the hash of the playable data it is valid for. |
| `metrics` | object | | Measured numbers (random-play win rate, burying depth, ...), each with the model, the bot and integer `wins` and `games`, plus the hash they describe. Tuning only. |
| `gen` | object | | Provenance: spec, seed, generator version |
| Boss and hard levels | | | Fields of the playlist, by position (14.5) |
| Special trains (locked, mixed, freight) | | | Fields on trains and timetable entries, defined with each element (9.2) |

### 14.2 Generator (proto)

1. **Partition** the grid into snake paths of the allowed lengths (with a set number of holes); single leftover cells become empty.
2. **Orient** each path at random; the engine is one end, facing away from the next cell.
3. **Escape rounds:** repeatedly remove every free train. Reject the layout if it ever gets stuck, or if the number of rounds is outside the level's range (more rounds = deeper burying).
4. **Colours:** assign colours so every colour's carriage total is a multiple of 3, and every colour appears.
5. **Timetable:** one request per 3 carriages of each colour, shuffled.
6. **Solve:** exact search over tap orders (memoised on yard mask, stations, timetable index and loop contents). Reject unsolvable layouts.
7. **Tune:** measure the random-play win rate (300 games) and keep the layout whose rate is in the level's target range.

The solver uses an instant model of the real-time game: a tapped train joins the loop at once, then trains on the loop unload into matching stations until nothing changes. Over-capacity taps are refused, as in the game.

### 14.3 Difficulty levers

| Lever | Strength | Notes |
| --- | --- | --- |
| Loop capacity | **Strong, steep** | One space more can jump random-play wins from ~30% to 100% |
| Escape rounds (burying depth) | Strong | More rounds = wanted trains are buried deeper |
| Number of colours | Strong | More colours = more trains circling unwanted |
| Train count / board size | Medium | Longer levels, more decisions |
| Timetable order | Medium | Requests that match buried trains are harder |
| Train lengths | Medium | Long trains use more space but deliver more |
| Blockers and specials | Varies | Section 9 |

**Capacity cliff:** because capacity is so steep, use the other levers for fine tuning, and pick the tightest capacity that's still kind. Large samples (300+ random games) are needed.

**Dynamic difficulty (planned):** after repeated losses on a level, quietly add 1 loop space. Invisible to the player.

### 14.4 Prototype curve (levels 1–8)

| Level | Name | Yard | Trains (by length) | Colours | Timetable | Cap | Random-play win |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | First departure | 3×4 | 4 (2,2,3,3) | 2 | 2 requests | 12 | 100% |
| 2 | Morning line | 4×4 | 4 (3,3,3,4) | 2 | 3 | 8 | 100% |
| 3 | Two platforms | 4×5 | 5 (2,3,4,4,4) | 3 | 4 | 5 | 66% |
| 4 | Rush hour | 5×4 | 6 (2,3,3,3,3,4) | 3 | 4 | 5 | 26% |
| 5 | Long haul | 5×5 | 6 (3,3,3,4,4,4) | 3 | 5 | 7 | 30% |
| 6 | Kitten commute | 5×5 | 7 (2,3,3,3,3,4,4) | 3 | 5 | 5 | 26% |
| 7 | Night express | 5×6 | 8 (3×6, 4×2) | 4 | 6 | 6 | 27% |
| 8 | Grand junction | 6×6 | 10 (2,2,3×5,4×3) | 4 | 7 | 7 | 30% |

Random play is far worse than real players, so these levels feel easier than the numbers suggest. Calibrate against playtest data.

### 14.5 Production level plan

| Levels | Plan |
| --- | --- |
| 1–9 | Easy, with free-train, blocker and loop-meter lessons. Crane is introduced at 6 and +2 Loop at 9. |
| 10–15 | Medium boss at 10, a breather at 11, then a gradual rise to hard at 15. |
| 16–20 | Breather at 16, then harder yards leading to the toughest boss at 20. The first set stays with core rules, grows from 3×4 to 6×7 and uses 2–4 colours. Exact slots for cargo crates and freight trains are open. |
| 21–25 | Luggage stacks |
| 26–30 | Locked trains; level 30 boss |
| 31–35 | Crossing gates |
| 36–40 | Mixed trains; cocoa colour joins; level 40 boss |
| 41–50 | Express trains, busy platforms; level 50 boss |
| 51+ | One new element every 10 levels; a hard level every 5th; a boss every 10th |

Target: **150–200 levels at soft launch**, then about 40–50 per month.

### 14.6 Level pipeline

1. **Author** the spec: yard, lengths, train count, colours, cap, escape rounds, blockers, note.
2. **Generate and solve** (14.2). Every shipped level has a stored solution.
3. **Tune** on random-play rate, then a "smart" bot (prefers trains whose colour is wanted) for a second band.
4. **Playtest**; compare real win rates with the bots'.
5. **Live tune** with data: fail rate, revive rate, churn per level.

---

## 15. Meta: Whisker Junction, the cat station town

### 15.1 Concept

Whisker Junction is a sleepy railway town the cats are bringing back to life. The home screen is the town. Players spend **tickets** (earned by winning levels) on build tasks: fixing the station roof, planting flowers, painting the water tower, opening a fish café. Each finished area unlocks the next one.

### 15.2 Rules

| Rule | Value |
| --- | --- |
| Build currency | **Tickets** 🎫. 1 ticket per level win (bosses: 2) **TBD** |
| Areas | 6–8 build tasks each, 1–3 tickets per task. An area takes about 10–15 levels **TBD** |
| Area reward | Unlocks the next area; grants coins and a booster; some areas unlock a new coat colour or introduce a new blocker in its story |
| Story | A one-line speech bubble from the conductor per task; no cutscenes in v1 |
| Choice | Fixed order within an area in v1 (simpler art); style choices (2–3 versions per item) later |

### 15.3 Areas (draft)

| # | Area | Ties to |
| --- | --- | --- |
| 1 | The old station | Tutorial; the conductor arrives |
| 2 | The cat house sheds | Home for empty trains |
| 3 | Cargo yard | Crates and freight trains |
| 4 | Luggage office | Luggage stacks |
| 5 | Locksmith's | Locked trains |
| 6 | Level crossing and café | Crossing gates |
| 7 | Cocoa hills line | Cocoa colour, mixed trains |
| 8 | Grand terminal | Express trains, busy platforms |

### 15.4 Assets needed

Town background per area (before/after states for each task), task icons, a ticket icon, a build button, a progress bar, and a short "build" animation (dust puff plus sparkle).

---

## 16. Hearts

| Rule | Value |
| --- | --- |
| Maximum | **5 hearts** |
| Cost | Failing or quitting a level costs 1 heart. Winning costs nothing. |
| Refill | 1 heart every **30 minutes** **TBD** |
| Refill options | Watch a rewarded ad (+1); pay coins for a full refill (**TBD**, suggestion 300) |
| Infinite hearts | Timed rewards (e.g. 30 min from a bundle or an area reward) |
| Out of hearts | Panel with timer, ad and refill buttons (11.4) |

---

## 17. Economy and monetization

### 17.1 Currencies

| Currency | Earned by | Spent on |
| --- | --- | --- |
| **Coins** (soft) | Level wins (suggestion: 20; bosses 40); **perfect run** with no toots +10; area rewards; daily login; IAP | Boosters, revives, heart refills |
| **Tickets** (build) | Level wins only | Town build tasks |
| Premium currency | Not planned for v1 | — |

All amounts are **TBD**. Principle: a winning player should afford roughly one booster every 3–4 levels from coins alone.

### 17.2 Ads

| Placement | Rule |
| --- | --- |
| Rewarded: revive | Fail panel; main revenue moment; one ad always fixes it (7.2) |
| Rewarded: booster refill | A booster at 0 shows `AD` |
| Rewarded: double coins | Win panel |
| Rewarded: heart | Out-of-hearts panel |
| Interstitial | Between levels from level 12; frequency-capped (suggestion: every 2 levels, at most every 90 s); **never right after a fail** |

### 17.3 IAP

| Product | Contents |
| --- | --- |
| No ads | Removes interstitials; rewarded ads stay optional |
| Coin packs | 4–5 tiers **TBD** |
| Starter bundle | Coins + boosters + no ads, offered once around level 10 |
| Rescue offer | Coins + Crane after failing a hard level twice |
| Infinite hearts bundles | 1 h / 3 h |

### 17.4 Booster prices (suggestion, TBD)

| Booster | Coins |
| --- | --- |
| Station Bell | 100 |
| Crane | 120 |
| Treat | 160 |
| Revive (Extra track) | 150 |

### 17.5 Market test

After the Unity greybox: 3–4 short ad videos, about $100–300 on TikTok/Facebook, compared with genre CPI benchmarks before full art production.

---

## 18. Analytics and KPIs

### 18.1 Events

| Event | Key fields |
| --- | --- |
| `level_start` | level, attempt, hearts, booster inventory |
| `train_tap` | level, train id, result (depart / toot / no_room / locked / crane), load, cap |
| `station_done` | level, colour, time since start |
| `booster_use` | level, booster, load, cap, stuck (y/n) |
| `stuck` | level, load, cap, trains left, boosters left |
| `level_fail` | level, reason (out_of_moves / quit), trains left, time |
| `revive_offer` / `revive_use` | level, paid_with (ad / coins) |
| `level_win` | level, attempts, toots, time, boosters used |
| `town_build` | area, task, tickets spent |
| `ad_shown` / `iap_purchase` | placement, product |

### 18.2 KPIs

| KPI | Why |
| --- | --- |
| Time to first tap | First impression (target under 5 s) |
| Levels 1–10 funnel | Early churn per level |
| Toots per level, "No room!" taps per level | Are players reading the board and the meter? |
| Real win rate vs bot win rate | Calibrates the tuner |
| Revive and booster use per level | Monetization pressure |
| D1 / D7 retention | Overall health |
| ARPDAU; ads per DAU | Revenue |

---

## 19. Technical design (Unity)

### 19.1 Decisions

- **2.5D, orthographic camera pitched 70° (changed 2026-11-20 at Ari's request, following the earlier game Pixel Pop).** The world is built from meshes and prefabs, and the UI is Screen Space - Overlay canvases above gameplay. Camera angle, the 9:19.5 aspect target and the 1080 × 1920 canvas setup are in `.claude/rules/unity-scenes-prefabs.md` and `unity-ui.md`. The render pipeline (URP 2D as first planned, URP 3D, or Built-in) is open (`PROJECT.md` D4). Unity **Splines** for the loop, the ring and the routes stay optional (the implementation plan defers them, P2). *Replaces: "2D, top-down, orthographic camera. Sprite art from the generative pipeline; … URP 2D for a soft drop shadow."*
- **Rules in plain C#** (no MonoBehaviours), so the same code runs the game, the hint, the stuck check and the solver.

### 19.2 Architecture

| Layer | Classes (suggested) | Job |
| --- | --- | --- |
| Data | `LevelData` (JSON or ScriptableObject), `TrainDef`, `BlockerDef`, `ColourDef` | Authored content |
| Model | `YardState` (grid, trains, blockers), `Loop` (cap, trains, positions), `Stations`, `Timetable`, `TunnelQueue`, `Inventory` | Pure state |
| Rules | `ExitChecker` (free line), `TapResolver` (6.1), `DropResolver` (6.3), `StationFlow` (6.4), `StuckChecker` (6.6), `WinChecker` | Section 6 |
| Simulation | `TrainMover` (distance along a route or the loop; car spacing), `RouteBuilder` (yard ring routes, rounded corners), `MergeGate` (portal turn-taking), `LoopEntryGate` (gap rule) | Time-stepped, fixed timestep |
| Solver | `InstantModel`, `Solver` (memoised DFS), `RandomBot`, `SmartBot` | Editor and CI only |
| Presentation | `YardView`, `LoopView`, `TrainView` (car sprites, couplers, conductor, cats), `StationView`, `MeterView`, `FxPool` (steam, sparkles), `BubbleView` | Animations |
| Flow | `GameController`, `LevelFlow`, `PanelController`, `TutorialDirector`, `TownController` | Glue, UI, meta |
| Services | Ads (LevelPlay), IAP (Unity IAP), Analytics, Save | Platform |

### 19.3 Movement model (from the prototype)

- Each moving train stores its **head distance** along its current path (exit route, emerge route, loop, depot branch).
- Carriages sit at fixed distances behind the head (one car length apart; engine and tail tucked 0.1 car inward). Their positions come from the path history, so trains bend correctly.
- Car sprite length = **1.1 cells**, true art proportions (no stretching). A thick coupler bar in the train's dark colour joins cars of one train.
- Drop points are distances along the loop: top straight `x − X0`, bottom straight `Ls + πR + (X1 − x)`. Crossing = the carriage's loop distance passed the point this frame (handle wrap-around).

### 19.4 Timing (proto)

| Event | Value |
| --- | --- |
| Yard speed | 4.2 cells/s |
| Loop speed | 1.3× yard speed (screen distance) |
| Cat flight to platform | 0.38 s |
| Station done → next request | 0.7 s |
| Crane lift | 0.6 s |
| Stuck grace | 0.9 s |
| Fail panel after stuck | 0.7 s |
| Win panel after the last event | 0.25 s |
| Hint pulse | 2.2 s |
| Steam interval | 0.26–0.34 s |

### 19.5 Determinism and testing

- Same input order → same result. Use a fixed timestep for the simulation.
- Every shipped level stores its solver solution; CI replays each solution through the real-time simulation and checks for a win (as the prototype's test harness does).
- Replays: level id + list of (train id, time) to reproduce bugs.

### 19.6 Save data

Current level, cleared levels, coins, tickets, town progress, hearts and next refill time, booster inventory, settings, tutorial flags, purchase entitlements.

### 19.7 Performance

60 fps on mid-range Android. At most ~12 trains, ~40 cars and ~60 particles on screen. Pooled sprites and particles; track drawn once per level into a cached texture (as the prototype does).

### 19.8 Tools

- **Python level tool** (`gen_train.py`, `retune_b.py`): partition, escape rounds, colours, solver, random-play tuning. Port or call it from a Unity editor window.
- **SFX generator** (`make_sfx.py`): rebuilds all sounds from parameters.
- **Prototype test harness:** headless replay of every level's solution.

---

## 20. Accessibility and localization

- **Colour blindness:** every coat has its own pattern; station signs also show a small cat-face icon of the coat **TBD**; never rely on colour alone.
- **Reduced motion:** fewer steam puffs and sparkles; no screen flashes.
- **Sound, music, haptics:** separate toggles.
- **One hand:** all gameplay taps are in the bottom two thirds; boosters at the bottom.
- **Touch targets:** at least 44 pt; trains on small cells get a hit margin.
- **Localization:** very little text (signs show numbers). English first, then Vietnamese and other launch markets **TBD**.

---

## 21. Production plan

Rough phases for a solo developer; estimates to revisit.

| Phase | Goal | Exit criteria | Estimate |
| --- | --- | --- | --- |
| 1. Pre-production | Lock this GDD; final name and mascot name; remaining art brief items | Store/trademark checks done; art list complete | 1–2 weeks |
| 2. Unity core | Rules (section 6), movement, stuck check, boosters, placeholder UI; the 8 prototype levels | All 8 levels replay their solutions to a win in Unity | 3–4 weeks |
| 3. Vertical slice | Final art and sound for the core, tutorial, 20 levels, juice | 5–10 outside testers finish levels 1–3 unaided | 3–4 weeks |
| 4. Content pipeline | Generator in the editor; blockers 9.1–9.2; 60 levels | Every level solved and tuned | 3–4 weeks |
| 5. Meta and monetization | Town (3 areas), hearts, coins, boosters shop, ads, IAP, analytics; market test | Full loop playable end to end; CPI test run | 4 weeks |
| 6. Soft launch | 150–200 levels | KPIs collected; tuning loop running | 4+ weeks |

---

## 22. Risks, decisions and open questions

### 22.1 Risks

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Overlap with Loop Train 3D and train-jam games | Weak differentiation | Lead with cats and the delivery payoff; no timers; check Loop Train 3D closely before the CPI test |
| Capacity cliff | Hard to tune | Use burying depth and colours for fine tuning; big samples; dynamic +1 space |
| Long travel time per tap | Feels slow | Loop speed 1.3×; tunnel shortcut; consider a speed-up when only one train is moving |
| Small cells on big boards | Hard to read and tap | Max board 6×7 on phones; hit margins; true-proportion cars at 1.1 cells |
| Loop full but player can't see why | Unfair-feeling losses | Big LOOP meter, loop glow, "No room!" flash, stuck toast |
| Art pipeline consistency | Mismatched sprites | Single art brief, same agent, side-by-side checks |
| Solo scope | Slow content | Generator + solver from the start; one rig for cats |

### 22.2 Decisions log

| Date | Decision |
| --- | --- |
| 16 Nov | Pivot from the bendy cat-escape idea to cats riding trains (mentor) |
| 17 Nov | Trains never stop at stations; passengers hop off as the train passes |
| 18 Nov | **Lose only when no move is possible**, never on a single tap |
| 18 Nov | **Mode B** layout: loop and stations on top (~⅓), yard and boosters below; Mode A dropped |
| 18 Nov | **Engines don't take loop space**; capacities retuned |
| 18 Nov | Input portal between yard and loop, output portal on top of the loop zone; yard ring routes |
| 18 Nov | No tracks drawn under parked trains (readability) |
| 18 Nov | Prototype cars at true art proportions, 1.1 cells long, with gaps between trains and coloured couplers |
| 24–25 Nov | Production engines occupy two cells. The original one-cell engine levels remain as regression fixtures. |
| 18 Nov | Station timetable preview ("Next") removed; big LOOP meter and loop glow added |
| 18 Nov | Original synthesised SFX |
| 19 Nov | Hybrid monetization (ads + IAP); town meta (Whisker Junction); hearts (5, refill over time) |
| 20 Nov | **Level data format v2** (14.1): one JSON file per level plus a playlist; ids instead of list positions; `dir` derived; measured numbers in `metrics` with provenance; staged levels, only `ready` ships; boss and hard levels owned by the playlist. Details: `Docs/LEVEL_DATA_DESIGN.md`. |

### 22.3 Open questions

- Final game name and conductor-cat name.
- Hint: free with cooldown, or a counted booster?
- Pre-level boosters: Long loop and Extra platform, or others?
- Restart: does it cost a heart after moves were made?
- Show any timetable preview at all (even one "next" colour)?
- Max yard size on phones (6×6 vs 6×7)?
- Ticket and coin amounts; heart refill time; prices.
- 6th+ coat colours and their patterns.
- Chunkier car art (about 1.4 : 1) vs the current slim cars.

### 22.4 Next steps

- [ ] Store and trademark search: "Cat Express" and mascot name.
- [ ] Finish the art list (23.3 "still needed").
- [ ] Unity project setup; port rules and the 8 levels (phase 2).
- [ ] Port the generator and solver to a Unity editor tool, or call the Python tool.
- [ ] Playtest the prototype with 5 people; log toots, "No room!" taps and stalls.

---

## 23. Appendices

### 23.1 Glossary

| Term | Meaning |
| --- | --- |
| Yard | The grid where trains are parked |
| Free | A train whose line ahead is clear to the yard edge |
| Toot | A blocked tap |
| Loop | The track with the stations; holds `cap` carriages |
| Load | Carriages currently counted against `cap` |
| Station / platform | Asks for 3 cats of one colour |
| Timetable | The hidden order of station requests |
| Yard ring | Track around the yard leading to the input portal |
| Input / output portal | Tunnel mouths between yard and loop |
| HOME | The cat house where empty trains leave |
| Stuck | Nothing can change and no train can leave (6.6) |
| Escape rounds | How many waves of free trains it takes to empty the yard (burying depth) |

### 23.2 Prototype levels (Mode B)

Colour IDs: 0 ginger, 1 sky, 2 black, 3 white, 4 cocoa. Trains listed as (length, colour).

| Level | Name | Yard | Cap | Timetable | Trains |
| --- | --- | --- | --- | --- | --- |
| 1 | First departure | 3×4 | 12 | 0, 1 | (2,1) (2,0) (3,0) (3,1) |
| 2 | Morning line | 4×4 | 8 | 1, 1, 0 | (3,1) (3,1) (4,0) (3,1) |
| 3 | Two platforms | 4×5 | 5 | 1, 2, 1, 0 | (4,2) (3,0) (4,1) (2,0) (4,1) |
| 4 | Rush hour | 5×4 | 5 | 1, 2, 2, 0 | (3,2) (3,2) (3,2) (4,1) (3,0) (2,0) |
| 5 | Long haul | 5×5 | 7 | 0, 0, 0, 2, 1 | (3,0) (4,0) (3,0) (3,0) (4,2) (4,1) |
| 6 | Kitten commute | 5×5 | 5 | 2, 2, 1, 2, 0 | (2,0) (3,2) (3,2) (4,2) (4,1) (3,0) (3,2) |
| 7 | Night express | 5×6 | 6 | 2, 0, 3, 1, 3, 2 | (3,3) (3,2) (4,1) (3,2) (3,3) (4,0) (3,2) (3,3) |
| 8 | Grand junction | 6×6 | 7 | 1, 0, 2, 2, 0, 3, 3 | (4,0) (3,3) (4,0) (3,3) (4,2) (2,1) (3,3) (3,2) (3,1) (2,2) |

### 23.3 Art assets

**Delivered (in `sprites/`):**

| File | Use |
| --- | --- |
| `train_engine_<colour>.png` ×5 | Engines (ginger, sky, black, white, cocoa) |
| `train_car_<colour>.png` ×5 | Carriages |
| `cat_conductor.png` | Conductor in every engine cab |
| `<colour>_curled.png` ×5 | Sleeping passengers in carriages and on platforms |
| `cat_hop_<colour>.png` ×5 | Passengers mid-jump |
| `track_sleeper.png` | One sleeper; tracks are built by repeating it along a path and drawing rails on top |
| `track_end.png` | Buffer stop (currently unused) |
| `station_platform.png` | Platform (9-slice) |
| `station_sign.png` | Sign plate, tinted per colour (9-slice) |
| `portal_entry.png` | Input and output portals |
| `home_cathouse.png` | Cat house |
| `mat_grass.png` | Loop-zone mat (9-slice) |
| `board_yard.png` | Yard board (9-slice) |
| `fx_steam1–3.png`, `fx_sparkle.png` | Effects |
| `ui_bubble.png` | Speech bubble (5-slice) |
| `wood.jpg` | Prototype table background (dropped, not used in the game) |

**Still needed:** booster icons (crane, extra track, hint; the prototype uses emoji), UI kit (buttons, panels, hearts, coins, tickets, level map or level button), conductor expression set, padlock, cargo crate, luggage stack, crossing gate, freight and express train variants, mixed-carriage variants, town art (8 areas with before/after states), app icon, store screenshots. Optional: chunkier car art (about 1.4 : 1).

### 23.4 Sound files

All in `sfx/`, 64 kbps mono MP3, synthesised by `make_sfx.py`.

| File | Length | Use |
| --- | --- | --- |
| `whistle.mp3` | 0.85 s | Departure |
| `chuff.mp3` | 0.9 s | Emerging from the output portal |
| `clack.mp3` | 0.35 s | Joining the loop |
| `bell.mp3` | 1.8 s | Station done |
| `mew.mp3`, `mew2.mp3` | 0.28 s, 0.22 s | Passenger hops off |
| `brake.mp3` | 0.45 s | Blocked tap / no room |
| `home.mp3` | 0.5 s | Train goes home |
| `win.mp3` | 2.2 s | Win |
| `jam.mp3` | 0.9 s | Out of moves |
