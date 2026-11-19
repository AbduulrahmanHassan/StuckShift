# Stuck Shift — Team Task Sheet

**Project:** Stuck Shift (endless one-screen climber)  
**Engine:** Unity 2D  
**Deadline:** 11/30  
**Team:** 6 Devs + 5 Artists (if only 4 artists, merge Art 5 into Art 1 + Art 3)  
**You assign names.** Fill the Name column; do not change ownership without telling the group.

---

## How work flows (read this once)

One gameplay scene only. Nobody else edits the master climb scene except **Dev 1**.

| Rule | Meaning |
| --- | --- |
| Prefab rule | Build your feature in a test scene or prefab. Dev 1 drops it into the master scene. |
| Data rule | Tunable numbers live in ScriptableObjects / data assets. Not hard-coded in controllers. |
| Handoff rule | You deliver a finished prefab + short note: “plug X into Y.” Receiver does not reverse-engineer. |
| Greybox first | Devs ship playable with primitives. Artists replace visuals later without rewriting logic. |

```
Art 1/2/3/4/5  -->  assets/prefabs
Dev 2/3/4/5/6  -->  systems as prefabs + events
Dev 1          -->  wires everything into one climb scene
```

---

## Role map (assign names here)

| Role  | Focus                                     | Name           |
| ----- | ----------------------------------------- | -------------- |
| Dev 1 | Architecture, master scene, glue          | eslam بل عافية |
| Dev 2 | Player movement (Icy Tower)               | bodo           |
| Dev 3 | Platform generator (seed)                 | Maro               |
| Dev 4 | Rising floor, Shift gamble, loosen beat   | blonde           |
| Dev 5 | Five zones + shrink curve                 |                |
| Dev 6 | UI, score, death, local best, feel wiring | Lawednii       |
| Art 1 | Environment / shaft                       |                |
| Art 2 | Player Shift key                          |                |
| Art 3 | Platforms + stamps                        |                |
| Art 4 | VFX                                       |                |
| Art 5 | UI art + splash cutscene                  |                |

---

## What we're building (whole team)

### Need

- One climb scene, side view, one screen wide, scrolls up
- Icy Tower run → jump height from speed → air steer
- Rising floor kills; Shift restarts immediately after death
- Hidden seed per run (layout + zone order). No seed UI. No retry-same-seed
- Floors 0–49 clean; platforms stamped A / D / Space
- Five zones on a 50-floor clock (Soda, Coffee, Dust, Hair, Crumbs)
- Shift gamble every 100 floors (pause 1.5s; accept doubles multiplier + speeds floor)
- Loosen beat every 300 floors (pause ~1.5s; story only)
- HUD: floor, multiplier, product
- Death card + local best (best score, best floor)
- First-launch splash cutscene once; skip forever after

### Want (if time)

- Full SFX list wired
- Stronger VFX polish on loosen / dust / gamble shake

### Not doing

- True escape / ending
- Shown seeds, shared seeds, replay seed
- Enemies, combat, extra hazards
- Second control scheme
- Meta upgrades / networking

---

# DEVELOPERS

## Dev 1 — Architecture / Master Scene / Glue

**You own:** the empty project becoming one playable climb scene that other people plug into.

### You do

1. Create folder layout: `Scripts/`, `Art/`, `Data/`, `Prefabs/`, `Scenes/Climb.unity` (master).
2. Define shared types everyone else uses:
   - Run state (floor, multiplier, gamble tier, zone, phase)
   - Events: run start, floor change, zone change, gamble start/accept/ignore, loosen start/end, death, restart, combo bark, SFX request
3. Own run loop:
   - First launch → cutscene flag → climb
   - Death → wait for Shift → new hidden seed → climb again
   - Multiplier resets to ×1 every new run
4. Provide empty ScriptableObject shells (or empty data assets) for: movement, floor rise, zones, generator. Others fill values.
5. Provide object-pool shell for: combo words, zone label, dust motes (Dev 6 / Art 4 fill visuals).
6. Import everyone else’s prefabs into `Climb.unity`. Resolve merge conflicts. Nobody else touches master scene.

### You take work from

| From | What you take |
| --- | --- |
| Dev 2 | Player prefab + how to spawn it |
| Dev 3 | Generator component / prefab |
| Dev 4 | Rising floor + gamble/loosen controller |
| Dev 5 | Zone controller |
| Dev 6 | HUD / death / cutscene canvases |
| Art 1–5 | Final sprites/prefabs to swap onto greyboxes |

### You give work to

| To | What you give |
| --- | --- |
| All Devs | Event names, data asset slots, “do not edit Climb.unity” rule |
| Dev 6 | Cutscene-seen flag + restart hook |
| Art 1 | Camera / playfield size so framing matches |

### Done when

- Empty Climb scene runs, rolls a seed, can start/stop a run
- Another Dev can drop a prefab in without editing your scripts
- Pools exist and do not allocate every frame once filled

---

## Dev 2 — Player Movement

**You own:** the Shift key body moving like Icy Tower. Nothing else.

### You do

1. A / D run: accelerate, reverse bleeds speed, top speed cap.
2. Space jump: jump height scales with horizontal speed; air steer allowed.
3. Jump buffer `0.10s`. Coyote time `0.12s`.
4. Both buffer and coyote still work during soda delay (press stored; takeoff late).
5. Landing = any overlap between key and platform (not pixel-perfect feet only).
6. Key size ≈ **1/5 of screen width**. Key cannot bridge a hole.
7. Land squash / settle hook (Art 2 can drive visuals later).
8. Combo: if one jump climbs **2+ floors**, pop a bark word at the key:
   - 2 Hop · 3 Pop · 4 Loose · 5 Rattle · 6+ Spring
   - Chain resets if next landing only climbs 1 floor
   - Words do **not** change score — only fire an event for Dev 6 / Art 5
9. Expose modifier hooks only (do not implement zones yourself):
   - top speed mult, accel mult, takeoff delay, post-land squat

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Movement settings asset, input contract, events |
| Dev 3 | Platform colliders / tags so landing works |
| Dev 5 | Live modifier values each frame / on zone change |
| Art 2 | Key sprite / anim (greybox box until then) |

### You give work to

| To | What you give |
| --- | --- |
| Dev 1 | Player prefab |
| Dev 3 | Exact key width so generator fit rules match |
| Dev 5 | Modifier hook API |
| Dev 6 | Combo bark event (floors skipped + world position) |

### Done when

- Greybox key can run, build speed, jump higher when fast, land, combo-bark
- Soda delay can postpone takeoff without dropping the press
- Numbers are in data, not magic literals in Update

---

## Dev 3 — Platform Generator

**You own:** endless platforms from the hidden run seed. Floor number = rows climbed.

### You do

1. Deterministic layout from run seed (same seed = same layout).
2. Also derive **zone order** data from the seed (Dev 5 consumes it). Same zone never follows itself.
3. Each row: **1 or 2 platforms** + hole. Two platforms + one hole must fit on one screen.
4. Fit rules (lock these):
   - Platform width ≥ key width
   - Hole width > key width (key cannot bridge)
5. Vertical gaps grow with height. May need full-speed jump. **Never** require Coffee. Never above normal top-speed jump height.
6. Hair stretches: runway long enough that holding one direction reaches the required jump before the floor arrives, even from low speed.
7. Side ledges exist so turning is a real choice (still obey width/hole rules).
8. Floors **0–49**: clean only. Stamp platforms with **A**, **D**, **Space** every run (Art 3 supplies stamp art).
9. Spawn/recycle platforms with scroll (pool; no per-frame Instantiate in climb loop).

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Seed on run start, generator settings asset, pool pattern |
| Dev 2 | Key width |
| Dev 5 | Current zone id so new rows look like the stretch (including first platform of a zone) |
| Art 3 | Platform prefabs / variants per zone + stamped A/D/Space |

### You give work to

| To | What you give |
| --- | --- |
| Dev 1 | Generator prefab |
| Dev 2 | Landable platforms |
| Dev 4 | Floor index as player climbs |
| Dev 5 | Zone order sequence from seed |

### Done when

- New seed → new layout; never shows seed to player
- 0–49 stamped; from 50 layout still valid under fit rules
- Endless climb recycles rows without stutter

---

## Dev 4 — Rising Floor + Shift Gamble + Loosen

**You own:** the only killer, and the two pause clocks.

### You do

1. **Rising floor**
   - Rises and speeds up with floor height even with zero gambles (Icy Tower-shaped curve)
   - Each accepted gamble adds **one permanent scroll tier** (~+15% rise speed each)
   - Tiers never expire, never cap
   - Death if player hits rising floor **or** falls off bottom of view
2. **Shift gamble** every **100** floors
   - Pause climb; countdown **1.5s** at top of screen (UI is Dev 6)
   - Press Shift during countdown → multiplier ×2, +1 scroll tier
   - Do nothing → run unchanged
   - Floor frozen; choice cannot kill
3. **Loosen beat** every **300** floors
   - Pause ~1.5s: key lifts a fraction, crack of light, garbage pours back (VFX Art 4)
   - Score unchanged; floor frozen
   - If loosen and gamble land on same floor: **loosen first**, then countdown
4. Fire events: gamble start / accept / ignore / loosen start / end / death

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Floor settings asset, phase control, events |
| Dev 3 | Current floor index |
| Dev 2 | Player position for kill checks |
| Dev 6 | Countdown UI listening to your gamble events |
| Art 4 | Pour / crack / shake hooks |

### You give work to

| To | What you give |
| --- | --- |
| Dev 1 | Floor/gamble/loosen prefab |
| Dev 5 | Gamble tier (for zone shrink) |
| Dev 6 | Multiplier changes, countdown/death events |
| Art 2 / Art 4 | Loosen timing so anim/VFX can play |

### Done when

- Floor alone can kill a standing player eventually
- Gamble pause is safe; accept doubles score mult and speeds floor
- Loosen never kills; order vs gamble is correct

---

## Dev 5 — Zones

**You own:** the five gunk effects and the shrink-with-greed curve.

### You do

1. Floors **0–49**: no zone (Clean).
2. From 50: one zone covers the next **50** floors, then replace. Never stack. Same zone cannot follow itself.
3. Whole stretch looks like that gunk, **including the first platform**, so player sees it before committing.
4. Effects at full strength (tier 0):
   | Zone | Effect |
    | --- | --- |
    | Soda | Takeoff delayed **0.12s** (press kept; coyote still applies) |
    | Coffee | Top run speed **1.20×** (player only; never required to clear a gap; does not speed floor) |
    | Dust | Light haze; key + platforms + countdown stay readable |
    | Hair | Acceleration **0.75×**; top speed unchanged |
    | Crumbs | After land, squat **0.12s** before run; jump itself not delayed |
5. Shrink: strength = `0.75 ^ gambleTier` (tier 0 = 100%). All five shrink, Coffee included. Late game = fast floor, zones fade to a trace.
6. Push modifiers into Dev 2’s hooks. Keep strengths in data.
7. On stretch start: fire zone name event one word — Soda / Coffee / Dust / Hair / Crumbs.

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Zone settings asset |
| Dev 3 | Zone order from seed + floor ranges |
| Dev 4 | Current gamble tier |
| Dev 2 | Modifier API |
| Art 1 / Art 3 / Art 4 | Tint, platform look, dust motes |

### You give work to

| To | What you give |
| --- | --- |
| Dev 2 | Live modifiers |
| Dev 3 | Active zone for platform tint/variant |
| Dev 6 | Zone name for HUD label |
| Art 4 | Dust on/off |

### Done when

- All five zones playable with greybox reads
- Strength shrinks when player gambles
- Coffee never required; Hair still reachable with long runway (coord with Dev 3)

---

## Dev 6 — UI / Score / Meta / Feel wiring

**You own:** everything on-screen that is not the playfield world, plus persistence.

### You do

1. **HUD while climbing:** floor, multiplier, product (= floors × multiplier).
2. **Zone label:** one word when a stretch starts.
3. **Gamble countdown:** top of screen, clear of playfield; reads Dev 4 events.
4. **Death card:** floors, multiplier, final score, local best; prompt **“press Shift to stick again.”**
5. Score rules: multiplier starts ×1; each accept doubles; no cap.
6. **Local best:** best final score + best floor (PlayerPrefs or equivalent). No seed field. No retry-seed.
7. **First launch:** show splash cutscene (Art 5). After that, skip forever. Later launches / deaths: score → Shift → climb.
8. Wire feel (placeholders OK):
   - Camera shake on gamble accept (light) and death (harder)
   - Combo bark popup at key (pool from Dev 1; style from Art 5)
9. Hook SFX ids even if audio is temp: jump, land, soda late, crumb squat, zone sting, countdown tick/accept/ignore, loosen+pour, death, combo.

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Events, pools, cutscene-seen flag |
| Dev 2 | Combo bark positions |
| Dev 4 | Gamble / death / loosen signals + multiplier |
| Dev 5 | Zone name |
| Art 5 | HUD, countdown, death card, cutscene, combo word art |

### You give work to

| To | What you give |
| --- | --- |
| Dev 1 | UI canvases as prefabs |
| Art 5 | Exact slot list (what images go where) |

### Done when

- Full loop: cutscene (once) → climb → HUD updates → gamble UI → death → Shift restart
- Local best persists between sessions

---

# ARTISTS

## Art 1 — Environment / Shaft

**You own:** the one-screen shaft the climb lives in.

### You do

1. Side-view shaft, full bleed behind platforms. One looping / scrollable treatment for the whole game.
2. Background must not hide platforms or the key.
3. Zone edge tints for the whole stretch (readable at a glance):
   | Zone | Read |
    | --- | --- |
    | Clean | Dull plastic |
    | Soda | Amber, sticky highlights |
    | Coffee | Dark brown |
    | Dust | Pale haze (key + ledges still visible) |
    | Hair | Dark strands on the gunk |
    | Crumbs | Tan specks |
4. Mood: inside a sticky keyboard switch. Dull plastic, not cute UI candy.
5. Deliver a framing guide: playfield box vs top HUD band (so Dev 6 / Dev 1 don’t cover the jump).

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Playfield width / camera size |
| Dev 5 | When zone changes (tint swap) |

### You give work to

| To | What you give |
| --- | --- |
| Dev 1 | Env prefab / sprites |
| Dev 5 / Art 4 | Tint colors to match VFX |

### Done when

- Shaft looks finished in Climb scene with greybox platforms
- All six reads (clean + 5 zones) distinguishable in one glance

---

## Art 2 — Player Key

**You own:** the Shift key character.

### You do

1. Whole key body, silhouette **darker than every zone**.
2. States: idle, run, jump, land squash, crumb squat.
3. Loosen beat: slight lift + crack-of-light readiness (coord with Art 4 pour).
4. Optional death / “stuck again” pose for death card.
5. Size matches Dev 2 (~1/5 screen width). Do not redesign size without Dev 2 + Dev 3.

### You take work from

| From | What you take |
| --- | --- |
| Dev 2 | Pivot, collider box, state list |
| Dev 4 | Loosen timing |

### You give work to

| To | What you give |
| --- | --- |
| Dev 2 | Sprite / animator on player prefab |
| Dev 6 / Art 5 | Death pose if used on card |

### Done when

- Key reads instantly on every zone tint
- Land / squat / loosen have a visible change

---

## Art 3 — Platforms & Props

**You own:** every landable ledge.

### You do

1. Platform set for Clean + each zone material (match Art 1 table).
2. Tutorial stamps for floors 0–49: **A**, **D**, **Space** variants (every run).
3. Side-ledge variants.
4. Hole / gap must stay readable (dark void or clear break — never camouflage).
5. Min platform width = key width (get number from Dev 2 / Dev 3). Build to that grid.

### You take work from

| From | What you take |
| --- | --- |
| Dev 3 | Prefab slots, width grid |
| Art 1 | Palette so platforms match shaft |

### You give work to

| To | What you give |
| --- | --- |
| Dev 3 | Prefabs / sprites to spawn |
| Dev 5 | Zone variants |

### Done when

- Dev 3 can swap greyboxes for real art with no logic change
- Stamped tutorial platforms exist

---

## Art 4 — VFX

**You own:** motion and particles that sell the jam / death / zones.

### You do

1. Dust motes (pooled). Never hide key or next ledge. Countdown stays clear.
2. Light zone particles / sticky highlights (Soda/Coffee especially).
3. Loosen: crack of light + garbage pour-in.
4. Gamble accept: small shake accent. Death: harder shake accent (Dev 6 triggers).
5. Optional support for combo word pop motion if not pure UI.

### You take work from

| From | What you take |
| --- | --- |
| Dev 1 | Dust mote pool |
| Dev 4 | Loosen / gamble / death timing |
| Dev 5 | Dust zone on/off |
| Art 1 | Colors |

### You give work to

| To | What you give |
| --- | --- |
| Dev 1 / Dev 6 | Prefabs hooked to events |

### Done when

- Dust / pour / shakes visible in-game without hurting readability

---

## Art 5 — UI / Cutscene

**You own:** 2D UI art and the one-time splash.

### You do

1. **Splash cutscene** (first launch only): keyboard gets splashed → player presses Shift → key sticks → climb. Stills or short anim OK.
2. HUD layout: floor, multiplier, product — cab-ephemera clarity, not covering the key.
3. Gamble countdown presentation (top, readable during Dust).
4. Death card: floors, multiplier, final score, local best, **“press Shift to stick again.”**
5. Zone name label style + combo words: Hop, Pop, Loose, Rattle, Spring.

### You take work from

| From | What you take |
| --- | --- |
| Dev 6 | Exact UI slots and text fields |
| Dev 1 | Pool objects for words / labels |

### You give work to

| To | What you give |
| --- | --- |
| Dev 6 | Sprites / layouts / cutscene sequence |

### Done when

- Dev 6 can drop art into canvases with no redesign
- Cutscene has a clear “press Shift” moment

---

## If only 4 artists

| Keep | Absorbs |
| --- | --- |
| Art 1 | Also does framing notes for HUD safe area |
| Art 2 | Unchanged |
| Art 3 | Also does death-card / simple HUD icons with Dev 6 |
| Art 4 | Unchanged |
| Art 5 | Removed — cutscene stills go to Art 1; UI chrome to Art 3 |

---

## Shared (anyone free)

- Placeholder SFX matching the hook list in Dev 6
- itch.io page + Windows build **after** climb loop exists
- Playtest fit rules: key vs hole vs two-platform row on the real resolution

---

## Integration checklist (ship bar)

- [ ] Run builds speed → jump height follows → land → floor count rises
- [ ] Rising floor (or off-bottom) kills; Shift restarts immediately
- [ ] New seed each run; never shown; no retry
- [ ] 0–49 clean + A/D/Space stamps
- [ ] All five zones appear on 50-floor clock and shrink with gamble tiers
- [ ] Gamble every 100; loosen every 300; pauses cannot kill
- [ ] HUD + death card + local best work
- [ ] Splash cutscene once only
