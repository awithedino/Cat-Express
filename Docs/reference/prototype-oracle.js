// prototype-oracle.js
// Headless "oracle" for the Cat Express HTML prototype (Mode B). Used on 2026-11-20 to measure the layout
// constants and to record golden results for the Unity port. Nothing here ships in the game.
//
// PINNED TO: artifact https://claude.ai/artifact/TzfTUfegieNBqGcC3pZPRD, version 1794993356-e27e,
//   index.html SHA-256 be0e39a38149cb9bbc57d0b44d505ad2783bbe1222bb45d29a0a64033da649d9.
//   The artifact is live, so check the hash of the copy you serve before trusting any number from this file.
//
// How to run it (read-only, local only):
//   1. Serve a COPY of the prototype's index.html on 127.0.0.1 (for example `python -I -m http.server 8765
//      --bind 127.0.0.1 --directory <folder with the copy>`). No sprites are needed: the prototype falls back
//      to vector art.
//   2. Open it in a browser tab sized to the viewport you want (the reference is 390x844, which gives a
//      390.4 x 723 stage).
//   3. Paste this file into the page console (or a javascript tool). It relies on the prototype's top-level
//      names: update, startLevel, tapTrain, layout, load, units, probe, isStuck, trains, stations, flyers,
//      lv, cap, G, cs, ended, last, stuckSince, bumps, LEVELS, SPEED, frame, soundOn.
//   4. Call __dump(), __oracle(levelIndex, "settled" | "asap") or __probe(levelIndex, "random" | "adversarial", seed).
//
// Time is driven by calling update(now) with fake timestamps 1/60 s apart, so runs are fast and repeatable.

soundOn = false;
frame = function () {};              // stop the requestAnimationFrame loop (it stops after its current callback)

// ---- 1. layout metrics in car lengths, per level, for the current viewport -------------------------------
window.__dump = function () {
  const out = [];
  const r = (x, d = 3) => Math.round(x * 10 ** d) / 10 ** d;
  for (let i = 0; i < LEVELS.length; i++) {
    startLevel(i);
    out.push({
      lv: i + 1, cap: lv.cap, cs: r(cs, 2), car: r(G.car, 2), carOverCs: r(G.car / cs),
      P_cars: r(G.P / G.car, 2), se_cars: r(G.se / G.car, 2), sw_cars: r(G.sw / G.car, 2),
      Ls_cars: r(G.Ls / G.car, 2), R_cars: r(G.R / G.car, 2),
      loopSpeed_carsPerS: r(SPEED * 1.3 * cs / G.car, 2),
      st_top_cars: stations.map(s => r(s.sTop / G.car, 2)), st_bot_cars: stations.map(s => r(s.sBot / G.car, 2)),
      clamp: G.car <= 16.01 ? "min16" : G.car >= cs * 0.8 - 0.01 ? "max0.8cs" : "none",
      exitLen_cells: trains.map(t => r(exitRoute(t).len / cs, 2)),
    });
  }
  return out;
};

// ---- 2. replay a level's stored solution through the real-time update() ---------------------------------
// policy "settled": tap the next solution train only when nothing can change (stuck-check conditions 1-3
//                   hold: no cats in flight, no station in its done pause, nothing in exit/tunnel/emerge/depot,
//                   no loop train that can unload or is about to go home). This is what the solver assumes.
// policy "asap":    tap the next solution train as soon as it is legal (fits the loop and its path is free).
window.__oracle = function (i, policy) {
  startLevel(i); layout();
  let now = 1000; last = now; stuckSince = 0;
  const DT = 1000 / 60, MAXT = 60 * 240, sol = lv.solution.slice();
  let si = 0, tick = 0, result = null; const ev = [];
  const want = () => new Set(stations.filter(s => s.state === "open" && s.need > 0).map(s => s.color));
  const settled = () => {
    if (flyers.length || stations.some(s => s.state === "done")) return false;
    const w = want();
    return trains.every(t => !["exit", "tunnel", "emerge", "wait", "depot"].includes(t.state) &&
      !(t.state === "loop" && (t.pass === 0 || w.has(t.color))));
  };
  const snap = () => ({
    tr: trains.map(t => t.state),
    st: stations.map(s => s.state + ":" + s.color + ":" + s.have),
    need: stations.reduce((a, s) => a + s.need, 0),
  });
  let prev = snap(), maxLoad = 0, settledTicks = 0;
  while (tick < MAXT && !ended) {
    if (si < sol.length) {
      const t = trains[sol[si]];
      const go = policy === "settled" ? settled() : (load() + units(t) <= cap && probe(t).free);
      if (go) {
        tapTrain(t);
        if (t.state === "idle") { result = "refused@" + si; break; }
        ev.push([tick, "tap", sol[si]]); si++;
      }
    }
    now += DT; tick++; update(now);
    maxLoad = Math.max(maxLoad, load());
    const cur = snap();
    cur.tr.forEach((s, k) => { if (s !== prev.tr[k]) ev.push([tick, "train" + k, s]); });
    cur.st.forEach((s, k) => { if (s !== prev.st[k]) ev.push([tick, "st" + k, s]); });
    if (cur.need < prev.need) ev.push([tick, "hop", prev.need - cur.need]);
    prev = cur;
    if (si >= sol.length && settled() && !ended) { settledTicks++; if (settledTicks > 60 * 20) { result = "stalled"; break; } }
    else settledTicks = 0;
  }
  const won = ended && trains.every(t => t.state === "gone") && stations.every(s => s.state === "closed");
  if (!result) result = won ? "win" : ended ? "ended-not-won" : "timeout";
  return {
    lv: i + 1, policy, result, ticks: tick, sec: +(tick / 60).toFixed(2),
    taps: ev.filter(e => e[1] === "tap").map(e => e[0]), gone: ev.filter(e => e[2] === "gone").map(e => e[0]),
    maxLoad, cap: lv.cap, events: ev,
  };
};

// ---- 3. soft-lock probe: random and adversarial play with a quiet-time watchdog -------------------------
// Classes: win | out-of-moves | timeout | stuck(booster-toast) (legitimate: isStuck() is true, boosters remain)
//          SOFTLOCK:tunnel | SOFTLOCK:other (nothing changes for 25 s, isStuck() is false, a train waits).
// capBonus (optional): raises `cap` after the level starts, the way the +2 loop booster does. The loop is NOT
// resized (the prototype sizes it from lv.cap + 2 only), so this reproduces booster and revive play.
window.__probe = function (i, policy, seed, capBonus) {
  let s = seed >>> 0;
  const rnd = () => { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  startLevel(i); layout(); cap += capBonus || 0;
  let now = 1000; last = now; stuckSince = 0;
  const DT = 1000 / 60, MAXT = 60 * 240;
  const want = () => new Set(stations.filter(s => s.state === "open" && s.need > 0).map(s => s.color));
  const sig = () => trains.map(t => t.state).join() + "|" + stations.map(s => s.state + s.have + s.need).join() + "|" + flyers.length;
  let tick = 0, quiet = 0, prev = sig();
  while (tick < MAXT && !ended) {
    if (rnd() < 1 / 25) {
      const idle = trains.filter(t => t.state === "idle");
      if (idle.length) {
        let pick;
        if (policy === "adversarial") {
          const w = want();
          const legal = idle.filter(t => probe(t).free && load() + units(t) <= cap);
          const unwanted = legal.filter(t => !w.has(t.color)).sort((a, b) => b.L - a.L);
          pick = unwanted[0] || legal.sort((a, b) => b.L - a.L)[0] || idle[Math.floor(rnd() * idle.length)];
        } else pick = idle[Math.floor(rnd() * idle.length)];
        tapTrain(pick);
      }
    }
    now += DT; tick++; update(now);
    const cur = sig(); if (cur === prev) quiet++; else { quiet = 0; prev = cur; }
    if (quiet > 60 * 25) break;
  }
  const won = ended && trains.every(t => t.state === "gone") && stations.every(s => s.state === "closed");
  let cls;
  if (won) cls = "win"; else if (ended) cls = "out-of-moves"; else if (tick >= MAXT) cls = "timeout";
  else cls = isStuck() ? "stuck(booster-toast)" : trains.some(t => t.state === "tunnel") ? "SOFTLOCK:tunnel" : "SOFTLOCK:other";
  return { cls, ticks: tick, bumps };
};
