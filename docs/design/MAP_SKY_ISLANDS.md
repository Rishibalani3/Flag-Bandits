# Map 3 — Sky Islands (spec v2, by Claude)

> **v2, 2026-12-31:** all 8 questions answered by Rishi (section 16), numbers checked against the
> current game (160 HP, 32 ticks/s, 8v8 rooms), touch jetpack added (section 17), build order split
> into small steps (section 14). The jetpack prototype (step 1) exists in its own worktree, not on `main`.
>
> **2027-01-02:** Rishi tried the prototype. **Section 18 overrides the flying speed and refill in 2.1, 2.2, 12 and 17.**
>
> Post-MVP map. Build it **exactly** as written. If a number
> looks wrong or two objects overlap badly, write it under PROGRESS.md → "Open
> Questions" and ask Rishi. Don't improvise.

## 0. Signature Clip-Worthy Moments

**The pitch:** two bandit hideouts float above nothing, and two giant sky whales named **Bonnie and Clyde** circle underneath them.

| Moment | What happens | Why it's different |
|---|---|---|
| **The Trust Fall** | You grab the flag, run off the front of the enemy base and drop 12 m into empty sky… onto the back of a passing whale. It carries you home | The best escape on the map looks like a mistake. It only works if you know the timing |
| **The Balloon Flag** | A carrier dies over the void. The flag pops a balloon and **hangs in mid-air for 10 s** | Both teams jump into nothing to grab it |
| **Burn the Bridge** | The Cracker Bridge falls apart 0.8 s behind whoever crosses it | The carrier's escape destroys the chasers' path |
| **Pop-Up Surprise** | An updraft shoots you from the lowest island through the hole in the Donut, right beside the anti-air gunner | The deadliest gun on the map has a hole in the floor next to it |
| **The Ring Run** | Five boost rings over open void. Each one refuels and slingshots you. Miss one with the flag and you fall | The fastest way home has no floor |

Falling always kills. Everything above is a way to *almost* fall.

---

## 1. Conventions (read first)

- Same conventions as `MAP_RUINED_TOWN.md` section 1, but **y = 0 is the top of the home islands**. There is no ground.
- **Blue (Team A) = West (−X). Red (Team B) = East (+X).** North = +Z (Crown). South = −Z (Ring Run).
- **Colours are per viewer:** every player sees their own team as Blue and the enemy as Red (`TeamView`). "Blue" and "Red" in this file mean the real Team A and Team B. Team-coloured blocks must use the materials `M_TeamBlue` / `M_TeamRed`, and the scene needs a `TeamMaterialSwapper`, as in Ruined Town.
- **Mirror rule:** every `_W_` object has an `_E_` twin at **(−x, y, z)**. rotY → −rotY, rotZ → −rotZ. Wedges flip their high edge. Objects without `_W_` are single.
- Boxes are **Center** + **Size**, axis-aligned. The box is the collider. Rocky undersides are **visual only, no collider**.
- Player pivot = capsule center: **spawn y = surface + 1.1**. Pad and link points use surface height.
- **Kill plane: y = −24** (`killY`). It's instant death, not a teleport.
- **Every number that affects gameplay is a tuning knob** in a ScriptableObject (section 12). Damage values are for the current **160 HP** (`HealthSettings_Player`: healing starts 4 s after the last hit, 20 HP/s, half for carriers). Recheck section 8 if that changes.

## 2. Metrics → geometry rules

### 2.1 Jetpack (new `JetpackSettings`)

| Value | Number | Notes |
|---|---|---|
| Control (PC) | jump, then **hold Jump in the air** | Touch: section 17 |
| **Waits for the top of the jump** | yes (`waitForJumpTop`) | Holding Jump from the ground burns nothing until the jump stops rising. Without this rule, holding the button costs a carrier 15 to 20% of their reach, and four hops then need 90% or more of it. Walking off an edge or pressing again later starts the thrust at once |
| Fuel | **1.6 s** of thrust. **Carrier 0.8 s** (locked half-fuel rule) | |
| Thrust / gravity | 34 up / −20 m/s² | |
| Max climb speed | 7.5 m/s | |
| Refuel (**changed in section 18**) | only while grounded: after 0.2 s, at 1.6 fuel-seconds per second | A carrier is full after 0.7 s, a normal player after 1.2 s |
| Speed in the air (**changed in section 18**) | unchanged: 6 walk / 9 sprint / 4.5 carrier m/s | Touch players sprint by pushing the move stick to the edge, so their normal air speed is 9. Carriers can't sprint |
| Jump helpers | existing: 0.10 s late jump after an edge, 0.12 s early jump before landing | A press within 0.10 s of leaving an edge is a normal jump and costs no fuel |

Picking up the flag cuts your fuel to 0.8 s at once if you have more.

### 2.2 Reach (full jump, then thrust from the top of the jump)

Re-simulated on 2026-12-31 at the game's current 32 ticks/s: every number below still holds within 0.3 m. Not tried in the game yet. Build steps 1 to 2b do that.

Max climb: **13.0 m** normal, **7.1 m** carrier.

| Landing height vs start | Carrier reach | **Carrier limit (80%)** | Walk | Sprint |
|---|---|---|---|---|
| +6 m | 8.7 m | 7.0 m | 19.5 m | 29.2 m |
| +4 m | 9.8 m | 7.8 m | 20.2 m | 30.2 m |
| +2 m | 10.5 m | 8.4 m | 20.7 m | 31.1 m |
| +1 m | 10.8 m | 8.6 m | 21.0 m | 31.5 m |
| 0 | 11.0 m | 8.8 m | 21.3 m | 31.9 m |
| −1 to −3 m | 11.4–11.7 m | 9.1–9.4 m | 22 m | 33 m |
| −12 m | 13.4 m | 10.7 m | 23.9 m | 35.9 m |

**Rule: every hop on a carrier route is at most 80% of carrier reach.** A carrier with an *empty* tank only reaches 3.7 m, so flying off again without landing for 0.7 s means falling.

### 2.3 Every hop, checked

| Hop | Gap | Height | Carrier uses | Back again |
|---|---|---|---|---|
| Home → Orchard | 7.0 m | +2 | 66% | 60% |
| Orchard → Donut | 7.0 m | +4 | 71% | 58% |
| Home → Porch | 0 m | −6 | drop | climb 6 of 7.1 m |
| Porch → Root | 8.1 m | −2 | 69% | 76% |
| Root → Cellar | 8.5 m | −1 | 75% | 78% |
| K1 → K2 | 8.0 m | +2 | 76% | 69% |
| K2 → K3 | 8.0 m | +2 | 76% | 69% |
| Home → Pier | 8.0 m | 0 | 72% | 72% |
| Orchard → first Cracker stone | 6.0 m | 0 | 54% | 54% |
| K1 → Home | 3.0 m | −12 | 22% | geyser only |
| K2 → Orchard | 10.0 m | −12 | 74% | one way |
| K3 → Donut | 9.0 m | −10 | 68% | one way |

### 2.4 Unchanged rules
Cover ≤ 1.2 m. Walls ≥ 2.2 m (the jetpack clears them, so walls here only block shots). Flag pickup radius 1.8 m, capture 2.2 m, max height difference 2.5 m. No ladders on this map.

**Fall times:** Home deck → kill plane 1.55 s. Home deck → whale 1.1 s. Crown (y 12) → kill plane 1.9 s.

## 3. Views (schematic, not to scale)

**From above:**
```
 z=+25        [K1 12]     [K2 14 ⌖]     [  K3  16  ]     [⌖ K2 14]     [K1 12]
 z=+13   (geyser)                                                       (geyser)
         ┌────────┐ porch                ┌─────────┐                porch ┌────────┐
 z=0     │▣ ◆flag │      [ORCHARD 2]     │ ✛  AA   │     [ORCHARD 2]      │ flag▲ ▣│
         │ HOME 0 │      (Root below)    │ ( hole )│     (Root below)     │ HOME 0 │
         └────────┘ porch                └─DONUT 6─┘                porch └────────┘
 z=−14                        ▫ ▫ ▫ ▫  CRACKER BRIDGE  ▫ ▫ ▫ ▫
 z=−24        [ PIER 0 ]   ◯        ◯        ◯        ◯        ◯   [ PIER 0 ]
        x=−60    −40      −24      −12       0       +12      +24     +40    +60
```
The whales swim an oval through (±34, 0) and (0, ±22), 12 m below home level.

**From the side (this is the real map):**
```
 y=+16                         CROWN:  K1 ── K2 ── K3 ── K2 ── K1        sniper + anti-air risk
 y=+6                                       [DONUT + CANNON]
 y=0    [HOME]      [ORCHARD]    DECK           ║ hole        [ORCHARD]      [HOME]
 y=−6      [porch]                              ║ updraft                 [porch]
 y=−9            [ROOT]          BELLY       [CELLAR]              [ROOT]         cannon can't aim here
 y=−12        ~~~ 🐋 Bonnie ~~~                              ~~~ Clyde 🐋 ~~~
 y=−24  ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖  KILL PLANE  ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖ ✖
```

| Layer | Height | Feel |
|---|---|---|
| Crown | 12 to 16 | High ground. Best sniping, most exposed to the cannon |
| Deck | 0 to 6 | Main road through the Donut |
| Belly | −6 to −12 | Hidden from the cannon, one mistake from death |
| Ring Run | 0 to 6, no floor | Fastest, all or nothing |

## 4. Bases (Blue shown. Red = mirror)

Home island: **x −60..−40, z −11..11**, top y 0. The front edge (x −40) between the two porches is open. That's where Trust Falls start.

| Name | Center | Size | Notes |
|---|---|---|---|
| HM_W_Island | (−50, −1.5, 0) | (20, 3, 22) | top **y = 0** |
| B_W_Pedestal | (−50, 0.5, 0) | (5, 1, 5) | top **y = 1.0** |
| B_W_RampE | (−46.25, 0.5, 0) | (2.5, 1, 2.5) | wedge. High edge x = −47.5, low edge x = −45. 21.8° |
| B_W_RampS | (−50, 0.5, −3.75) | (2.5, 1, 2.5) | wedge. High edge z = −2.5, low edge z = −5 |
| HM_W_SpawnScreen | (−54.75, 1.2, 0) | (0.5, 2.4, 17) | front wall of the spawn room. Leaves a 2 m exit at each end |
| HM_W_WallBack | (−59.75, 1.5, 0) | (0.5, 3, 22) |  |
| HM_W_SpawnLip | (−53.75, 2.7, 0) | (0.5, 0.6, 21) | stops sniper shots under the roof edge. 2.4 m clearance |
| HM_W_WallN | (−56.5, 1.5, 10.75) | (6, 3, 0.5) | protects the spawns |
| HM_W_WallS | (−56.5, 1.5, −10.75) | (6, 3, 0.5) |  |
| HM_W_SpawnRoof | (−56.75, 3.15, 0) | (6.5, 0.3, 22) | no sniping or grenades into the spawns from above |
| HM_W_Cover_N | (−42.7, 0.6, 5.5) | (0.6, 1.2, 3) |  |
| HM_W_Cover_S | (−42.7, 0.6, −5.5) | (0.6, 1.2, 3) |  |
| PO_W_N | (−38, −6.75, 8) | (4, 1.5, 6) | top **y = −6** |
| PO_W_S | (−38, −6.75, −8) | (4, 1.5, 6) | top y = −6 |

**TeamBaseZone:** `Base_TeamA` at (−50, 0, 0), `FlagPedestal` at **(−50, 1.0, 0)**. `Base_TeamB` at (50, 0, 0), `FlagPedestal` at (50, 1.0, 0).

**Spawns** (inside the spawn room, in index order). Place these 5:

| Index | Blue (yaw 90) | Red (yaw −90) |
|---|---|---|
| 0 | (−57.8, 1.1, 0) | (57.8, 1.1, 0) |
| 1 | (−57.8, 1.1, 1.8) | (57.8, 1.1, 1.8) |
| 2 | (−57.8, 1.1, −1.8) | (57.8, 1.1, −1.8) |
| 3 | (−57.8, 1.1, 3.6) | (57.8, 1.1, 3.6) |
| 4 | (−57.8, 1.1, −3.6) | (57.8, 1.1, −3.6) |

`TeamBaseZone` adds 4 more by itself for 8v8: (−57.8, ±6.1) and (−56.0, ±3.6). Bots fill the **last** slots first, so those are used even in a 1v1. The v1 positions put two of them inside the SpawnScreen, which is why the row moved and the screen grew. Checked: all 9 slots are clear of walls and can't be seen from K1, K2 or K3, standing or flying up to 13 m above them.

The jetpack stays off for 0.5 s after a respawn, so nobody launches into the roof.

## 5. Islands (Blue half shown. Red = mirror)

### 5.1 Deck: Orchard

| Name | Center | Size | Notes |
|---|---|---|---|
| OR_W_Island | (−25.5, 1.5, 0) | (15, 1, 14) | top **y = 2**. 1 m thick instead of 3 since 2027-01-02: a carrier flying Porch ↔ Root hit the underside and fell |
| OR_W_Trunk_1 | (−28.25, 4, 3.25) | (1.5, 4, 1.5) | windmill post, full cover |
| OR_W_Trunk_2 | (−23.25, 4, −3.25) | (1.5, 4, 1.5) |  |
| OR_W_Crate | (−20.4, 2.6, 2.5) | (1.2, 1.2, 2) |  |

### 5.2 Belly: Root and Cellar

| Name | Center | Size | Notes |
|---|---|---|---|
| RT_W_Island | (−22.25, −8.75, 0) | (11.5, 1.5, 8) | top **y = −8** |
| RT_W_Stub | (−22.4, −7.25, 0) | (1.2, 1.5, 1.2) | root stub |
| CE_Island | (0, −9.75, 0) | (16, 1.5, 16) | top **y = −9** |
| CE_W_Barrel | (−5.75, −8.4, 3.75) | (1.5, 1.2, 1.5) |  |

### 5.3 Crown: K1, K2, K3

| Name | Center | Size | Notes |
|---|---|---|---|
| K1_W_Island | (−40.75, 11.25, 19) | (10.5, 1.5, 10) | top **y = 12** |
| K1_W_Crate | (−40.75, 12.6, 17.75) | (1.5, 1.2, 1.5) |  |
| K2_W_Island | (−22.25, 13.25, 22) | (10.5, 1.5, 10) | top **y = 14** |
| K2_W_Parapet | (−22.5, 14.3, 17.35) | (3, 0.6, 0.3) | low sniper parapet |
| K2_W_Hut | (−25, 15.1, 23.5) | (2, 2.2, 2) |  |
| K3_Island | (0, 15.25, 25) | (18, 1.5, 10) | top **y = 16** |
| K3_W_Crate | (−5, 16.6, 24) | (1.2, 1.2, 2) |  |

### 5.4 South: Pier

| Name | Center | Size | Notes |
|---|---|---|---|
| PR_W_Island | (−38, −0.75, −23.5) | (12, 1.5, 9) | top **y = 0** |
| PR_W_Crate | (−40.4, 0.6, −25) | (1.2, 1.2, 2) |  |

### 5.5 The Cracker Bridge (`CrumbleSettings`)
Nine 3 × 3 m stones, 1 m apart, top y 2. They link the two Orchards and pass south of the Donut, under its edge, so the cannon can't see them.

| Name | Center | Size | Notes |
|---|---|---|---|
| CB_W_4 | (−16, 1.75, −14.5) | (3, 0.5, 3) | crumble stone |
| CB_W_3 | (−12, 1.75, −14.5) | (3, 0.5, 3) | crumble stone |
| CB_W_2 | (−8, 1.75, −14.5) | (3, 0.5, 3) | crumble stone |
| CB_W_1 | (−4, 1.75, −14.5) | (3, 0.5, 3) | crumble stone |
| CB_C | (0, 1.75, −14.5) | (3, 0.5, 3) | crumble stone |

- A stone falls **0.8 s after the first foot touches it** and comes back **8 s** later. It shakes as a warning.
- A carrier covers one stone + gap (4 m) in 0.89 s, so the stone drops just as they step off it. A chaser who's 1 second behind finds a hole and must spend fuel.
- Stones have a collider only while whole.

## 6. Center: the Donut and the anti-air cannon

### 6.1 Geometry

| Name | Center | Size | Notes |
|---|---|---|---|
| DO_N | (0, 5, 7) | (22, 2, 8) | top **y = 6** |
| DO_S | (0, 5, −7) | (22, 2, 8) | top y = 6 |
| DO_W_Side | (−7, 5, 0) | (8, 2, 6) | top y = 6. The hole is x −3..3, z −3..3 |
| DO_W_CoverSide | (−8.3, 6.6, 0) | (0.6, 1.2, 3) |  |
| DO_W_CoverS | (−4.5, 6.6, −8) | (3, 1.2, 0.6) |  |
| DO_C_CannonMount | (0, 6.6, 7.5) | (1.2, 1.2, 1.2) | anti-air cannon |

The hole is **6 × 6 m** at the exact center. The cannon is on the north side at (0, 6, 7.5), the same distance from both teams.

### 6.2 Cannon rules (new `NetworkAACannon`, `AACannonSettings`)

| Value | Number |
|---|---|
| Range | 8–38 m, bursts on the aim point or when it passes within 3 m of an enemy in the air |
| Aim limits | pitch −10° to +75°, full 360° |
| Shell speed / reload | 45 m/s / 1.2 s |
| Burst radius | 5 m |
| Damage | **65** at the center → **25** at the edge (3 direct hits kill, as planned at 100 HP) |
| **Fuel drain** | **0.8 s** (half a tank) from normal players, **0.2 s** (a quarter) from a flag carrier |
| Players on the ground | **0 damage, 0 drain** (`groundedMultiplier` 0) |
| Operator | exposed, can't hold the flag (same as the mortar) |

It mostly doesn't kill people, **it makes them fall**.

**Why carriers lose less:** with the full 0.8 s, a carrier hit in about the first half of a Deck or Crown hop always falls (simulated), and without the High-Five nobody can save them. With 0.2 s, one hit never drops a carrier who flies the hop well, but one hit plus starting the thrust 0.3 s late does on every uphill hop. A second hit in the same hop comes too late to matter for fuel (reload 1.2 s), but it still costs up to 65 HP. If the cannon feels harmless against carriers in step 11, raise `carrierFuelDrain` to 0.3. At 0.4 they fall again as with the full drain.

**Aiming needs its own view:** the player camera only looks up 35°, and the cannon aims up to 75°. Use `ThirdPersonCamera.SetExternalViewOverride`, as the mortar does. The touch action button already shows any prompt's short label, but its EXIT label is tied to `IsOperatingMortar`, so the cannon needs the same state.

### 6.3 Range and sightlines (muzzle at (0, 8, 7.5))

| Target | Dist | Pitch | Result |
|---|---|---|---|
| Orchard ↔ Donut gap | 16 m | −7° | ⚠ clear shot |
| K3 → Donut drop | 10 m | +24° | ⚠ clear shot |
| K2 ↔ K3 gap | 23 m | +26° | ⚠ clear shot |
| K1 ↔ K2 gap | 35 m | +12° | partly hidden behind K2 |
| Home ↔ Orchard gap | 37.5 m | −6° | ⚠ at the very edge |
| Ring 3 (center) | 32 m | −5° | ⚠ clear shot |
| Rings 2 and 4 | 34 m | −4° | ⚠ partly covered by the Donut's south cover |
| Rings 1 and 5 | 40 m | −4° | splash only |
| Cracker Bridge | 23 m | −13° | ✅ below the aim limit, and the Donut blocks it |
| Root / Cellar | 28 / 18 m | −33° / −65° | ✅ below the aim limit |
| Whales | 24–35 m | −33° to −53° | ✅ below the aim limit |
| K1 island | 43 m | +7° | splash only |
| Home front edge | 42 m | −10° | splash only, and only in the air |
| Geyser | 50 m | 0° | ✅ out of reach |
| Flag / spawns | 51 / 58 m | −7° | ✅ out of reach |

### 6.4 The center updraft
Column at (0, 0), radius 2.5 m, from the Cellar (y −9) up through the hole to y 8. It rises at 14 m/s: about 1.2 s from Cellar to Donut, then you coast to about y 13. You come out **7.5 m from the operator**.

## 7. Air features

All of these are always on or run on a clock, so players can learn them.

### 7.1 Updrafts (`UpdraftSettings`)

| Name | Center (x, z) | Radius | From y → to y | Rise speed |
|---|---|---|---|---|
| UP_C_Donut | (0, 0) | 2.5 | −9 → 8 | 14 m/s |
| UP_W_Geyser | (−50, 13.5) | 2.5 | −6 → 12 | 14 m/s |
| UP_E_Geyser | (50, 13.5) | 2.5 | −6 → 12 | 14 m/s |

- The geyser's edge touches the home island's north edge. Step off, ride up, steer 4 m east onto K1. You coast to about y 17, so K1 (y 12) is easy, even as a carrier.
- Updrafts refill the jetpack while you're inside.

### 7.2 The Ring Run (`RingSettings`)
Five upright rings, facing along X. Inner radius **2.2 m**, centers at **(−24, 5.5, −24), (−12, 5.5, −24), (0, 5.5, −24), (12, 5.5, −24), (24, 5.5, −24)**. They work in both directions.

Flying through one: fuel is refilled, any falling speed is cancelled, and you're pushed at **16 m/s (carrier 12 m/s) for 0.9 s**. The same player can't use the same ring again for 3 s.

Simulated runs, pier edge to pier edge (64 m):

| Player | Time | Fuel left at each ring | Skips one ring |
|---|---|---|---|
| Carrier | 7.1 s | 0 to 0.13 s | ❌ falls |
| Walking | 4.8 s | 1.0 to 1.2 s | ✅ survives, just (0.15 s of fuel left) |
| Sprinting | 5.0 s | 0.5 to 1.3 s | ✅ survives |

**Measured in the test scene (2027-01-02, with the top flying speed of section 18, 30 runs each):** carrier 7.1 to 7.3 s and falls when one ring is missed (0 of 30 arrive). Walking 4.8 to 4.9 s, sprinting 4.6 to 4.7 s. Both survive a missed ring and then need 1 s longer. During a push the player can look around but not steer.

The first ring is 8 m from the pier, and a carrier gets there with an empty tank. **There's no turning back with the flag.** Bonnie and Clyde pass under ring 3, so a fall there can still be saved.

### 7.3 Bonnie and Clyde (`WhaleSettings`)

| Value | Number |
|---|---|
| Rideable back | flat box 7 m wide × 16 m long, top **y −12**, 5 m thick |
| Path | oval: `x = 34·cos(a)`, `z = 22·sin(a)`, `a = 2π·t / 36` |
| Clyde | the same, half a lap behind (`a + π`) |
| Lap time | **36 s**. Speed 3.8 m/s at the bases, 5.9 m/s at the middle |

- **Every 18 s both bases have a whale below them at the same moment**, so it's fair for both teams.
- The whale stays under the open front edge for about **4 s**. A whale call plays 3 s before.
- **Trust Fall check:** the fall is 12 m and takes 1.1 s. A carrier drifts 4.9 m and lands at x 35.1. The whale's back covers x 30.5–37.5 ✅. A sprinter overshoots (9.9 m), so let go of the stick. That includes touch players without the flag, who sprint at the edge of the stick.
- The ride from one base to the other takes **18 s**, which is faster than walking with the flag. You refuel while you ride.
- Getting off: whale (−12) → Porch (−6) → Home (0). Each climb is 6 m of the carrier's 7.1 m ✅.
- Collision check: the whale plus a 2 m tall rider was tested at 720 points of the lap. It touches nothing ✅. Rocky undersides must stay above y −9 anywhere near the oval.
- **Never drop the flag on a whale:** a flag dropped above one ignores it and gets a balloon instead (7.5).

### 7.4 Backlog: the High-Five (not in this build)
Rishi, 2026-12-31: keep it in the backlog and maybe add it later. The idea: a falling player with under 0.2 s of fuel who passes within 2 m of a teammate in the air takes 0.6 s of fuel from them, with a 3 s cooldown per pair.

**Easy to add later** if two rules are kept: fuel stays one number in its own script (`PlayerJetpack`), and only the owner changes it, through methods like `AddFuel` and `DrainFuel`. The cannon needs `DrainFuel` anyway. What's missing after that is the touch check, one RPC, a sound and a banner. The game also has no "assist" stat today, so a reward would need a new `StatEvent`. If it's added, look at the carrier's cannon drain (6.2) again.

### 7.5 The Balloon Flag (`MapRules_SkyIslands`)
- Carrier dies above an island: the flag drops onto it as usual (the check goes 25 m down).
- Carrier dies over the void, **or falls to their death**: the flag hangs in the air where they were, kept between **y −6 and y 16**, with a balloon. It uses the normal 10 s return time and pickup radius.
- Its owners can also touch it to send it home, so both teams want to fly at it.

## 8. Weapons

Damage gets weaker with distance (`WeaponSettings` falloff). "Kill" = hits needed from the full 160 HP, and the time from the first to the last hit if none miss.

| Weapon | Damage | Falloff | Rate | Range | Ammo | Kill, up close | Notes |
|---|---|---|---|---|---|---|---|
| Pistol | 20 | 12–35 m, down to ×0.45 | 5/s | 60 | ∞ | 8 hits, 1.4 s | existing, everyone |
| **SMG** (new) | 11 | 10–28 m, down to ×0.5 | 13/s | 30 | 40 / 120 | 15 hits, 1.1 s | 3° spread. Best in the air |
| Shotgun | 12 × 8 | 6–20 m, down to ×0.25 | 1.25/s | 22 | 8 / 16 | 2 shots, 0.8 s | existing |
| **Sniper** (new) | 80 | **none, keep it off** | 0.7/s | **55** | 5 / 10 | **2 hits, 1.4 s** | 2.5× zoom, accuracy drops to 4° in the air |
| **Grenade launcher** (new) | 70 → 20 | by blast distance | 1/s | 24 m/s arc | 4 / 8 | 3 direct hits, 2 s | explodes on contact, 3.5 m splash |

- **Sniper:** 2 × 80 is exactly 160. Any falloff, or healing between the hits (starts after 4 s), makes it 3 hits.
- **Launcher:** Rishi chose to keep 70 damage (3 hits). One pickup holds 4 shots, so it can kill about one player alone.
- **Pistol against the cannon operator:** 10 hits from K3 (18 m), 13 from K2 (26.5 m). The sniper needs 2 from either.
- **Zoom button:** right mouse on PC. On touch there's no button for it yet (section 17.6).

Friendly fire is off for all of them and for the cannon. Your own grenades still hurt you at ×0.5.

### 8.1 Pickups (mirrored unless "single")

| Pickup | Blue | Red | Notes |
|---|---|---|---|
| PK_SMG | (−30.5, 2.05, −4) | (30.5, 2.05, −4) | Orchard, first stop from home |
| PK_SMG_Pier | (−34, 0.05, −21) | (34, 0.05, −21) | Pier, start of the Ring Run |
| PK_Shotgun | (−26, −7.95, 0) | (26, −7.95, 0) | Root |
| PK_Sniper | (−19, 14.05, 24.5) | (19, 14.05, 24.5) | K2 |
| PK_GrenadeLauncher | (0, −8.95, −5.5) | single | Cellar, contested |

Respawn 20 s (existing `PickupSettings`). Sniper 40 s: today one `respawnSeconds` covers every pickup, so this needs its own field.

### 8.2 Sniper sightlines (55 m range)

| From → to | Dist | Result |
|---|---|---|
| K2 → enemy flag | 75.6 | ✅ out of range |
| K3 → either flag | 56.4 | ✅ just out of range |
| K3 → home front edge | 48.5 | ⚠ can be hit (intended) |
| K2 ↔ K2 | 44.0 | ⚠ sniper duel across the Crown |
| K2 / K3 → cannon operator | 26.5 / 18.4 | ⚠ the main answer to the cannon |
| K1 above a base → its flag | 23.6 | ⚠ an attacker who gets this far earns it |
| K1, K2, K3 → any of the 9 spawn slots (feet to head) | 19–78 | ✅ always blocked by the spawn room |

## 9. Player counts

| Mode | Works because |
|---|---|
| 1v1 / 2v1 | Whales and rings give a lone carrier a way home. The cannon can only be used by someone who isn't chasing |
| 3v3 | One each for the Crown, Deck and escort |
| 5v5 (Quick Play maximum) | All four layers are active, with a gunner and a sniper per team |
| 6v6 to 8v8 (Private Rooms only, the host picks) | Works on paper: 9 spawn slots per team and six routes. **Not designed for it**, so playtest it and check the frame rate (section 15) |

Private Rooms start with 2 players in total, bots included, and teams can be uneven.

## 10. NavMesh and bots

**Surface:** one `NavMeshSurface` on `Map_SkyIslands`, Physics Colliders, agent 0.5 / 2.0 / 0.3 / 45° (same as Ruined Town).

- **Walkable:** all island tops, pedestals, ramps.
- **Not walkable:** walls, roofs, cover, the cannon mount, **Cracker stones and whales** (they move or vanish).
- **New areas:** `JetHop` (cost 2) and `Updraft` (cost 1).

| ID | Start | End | Width | Bidirectional | Area |
|---|---|---|---|---|---|
| HOP_1 home to Orchard | (−40.7, 0, 0) | (−32.3, 2, 0) | 2.0 | yes | JetHop |
| HOP_2 Orchard to Donut | (−18.7, 2, 0) | (−10.3, 6, 0) | 2.0 | yes | JetHop |
| HOP_3 home to north Porch | (−40.7, 0, 8.5) | (−38, −6, 8.5) | 1.5 | yes | JetHop |
| HOP_4 home to south Porch | (−40.7, 0, −8.5) | (−38, −6, −8.5) | 1.5 | yes | JetHop |
| HOP_5 north Porch to Root | (−36.7, −6, 6) | (−27.3, −8, 3.3) | 1.0 | yes | JetHop |
| HOP_6 south Porch to Root | (−36.7, −6, −6) | (−27.3, −8, −3.3) | 1.0 | yes | JetHop |
| HOP_7 Root to Cellar | (−17.2, −8, 0) | (−7.3, −9, 0) | 2.0 | yes | JetHop |
| HOP_8 K1 to K2 | (−36.2, 12, 20.5) | (−26.8, 14, 20.5) | 1.5 | yes | JetHop |
| HOP_9 K2 to K3 | (−17.7, 14, 23) | (−8.3, 16, 23) | 1.5 | yes | JetHop |
| HOP_10 home to Pier | (−41, 0, −10.3) | (−41, 0, −19.7) | 1.5 | yes | JetHop |
| UP_1 geyser, home to K1 | (−50, 0, 10.3) | (−45.3, 12, 18) | 1.0 | **no** | Updraft |
| DROP_1 K1 to home | (−44, 12, 14.7) | (−44, 0, 9.5) | 1.5 | no | Walkable |
| DROP_2 K2 to Orchard | (−19.5, 14, 17.7) | (−19.5, 2, 6.2) | 1.5 | no | Walkable |
| DROP_3 K3 to Donut | (−5, 16, 20.7) | (−5, 6, 10.2) | 1.5 | no | Walkable |

**Center updraft link** (single): `UP_2 Cellar to Donut`, (0, −9, 0) → (0, 6, −5), width 1, one-way, area Updraft.

With these links the home, Porch, Root, Cellar, Donut, Orchard, Crown and Pier islands on both sides form **one connected graph**.

**How bots fly** (small `BotMotor` addition, no real flight AI):
- `JetHop`: an arc from start to end at the bot's normal speed, peaking 2 m above the higher end. Today's non-ladder link code only falls correctly. Going up, it would slide up a curve, so it needs this arc.
- `Updraft`: reuse the 3-step ladder route (walk to the column, rise at 14 m/s, step off).
- Every link obeys the 80% carrier rule, so bots never make a jump a human carrier couldn't.
- Bots count as "in the air" on links, so the cannon can hurt them. Fuel drain doesn't apply, and bots can't fall.

**Bot behaviour notes**

| Situation | Rule |
|---|---|
| Routes | Deck, Belly and Crown. Never the rings, Cracker Bridge or whales |
| Balloon flag over the void | `NavMesh.SamplePosition` finds nothing within 4 m, so today a bot would stop. New rule: go to the nearest island edge within 15 m and shoot enemies who try for it |
| Weapons | SMG and shotgun. No sniper or grenade launcher in v1. `BotLoadout` only knows rifle and shotgun today, so the SMG must be added |
| Cannon | Bots don't use it in v1 |
| `rallyDistance` 42 | Attackers group up on the Donut. Fine, because the cannon can't hurt players on the ground |

This map is good for bots from the first version: they can run three full capture routes. A bot carrier needs about 21 s for the Deck route.

## 11. Routes (measured pedestal → pedestal, carrier at 4.5 m/s)

| Route | Length | Carrier time | Exposure | Best for |
|---|---|---|---|---|
| Ring Run | ≈ 128 m | **≈ 21 s** | no floor, snipers, some cannon | the brave. Fastest by 2 s |
| Deck (through the Donut) | ≈ 103 m | ≈ 23 s | very high: the middle of everything | team pushes |
| Belly (Root + Cellar) | ≈ 108 m | ≈ 24 s | low: hidden from the cannon | sneaking, shotguns |
| Cracker Bridge | ≈ 113 m | ≈ 25 s | medium, but it cuts off chasers | carriers being chased |
| Crown | ≈ 128 m | ≈ 28 s | high: cannon + snipers | teams that own the high ground |
| **Whale Express** | 18 s ride | ≈ 29 s + up to 18 s wait | low, but you can't leave early | the Trust Fall |

Core tension: **every route home trades floor for time.** The five running routes are within 8 s of each other, so the right choice depends on who's chasing you.

## 12. Tuning knobs (ScriptableObjects in `Assets/_Project/Settings/`)

| Asset | Fields (starting values) |
|---|---|
| `MapRules_SkyIslands` (read by a `MapRulesSource` in the scene. **No source in the scene = today's rules**) | jetpackEnabled true, killY −24, fallKills true, flagBalloonMinY −6, flagBalloonMaxY 16, knockoutCreditSeconds 5 |
| `JetpackSettings` | fuelSeconds 1.6, carrierFuelMultiplier 0.5, thrust 34, maxRiseSpeed 7.5, maxFlySpeed 6, refuelDelay 0.1, refuelPerSecond 4, respawnLockSeconds 0.5, waitForJumpTop true, touchFlyMode (section 17), lowFuelFraction 0.25 |
| `RingSettings` | radius 2.2, boostSpeed 16, carrierBoostMultiplier 0.75, boostSeconds 0.9, reuseSeconds 3 |
| `UpdraftSettings` | riseSpeed 14, refuels true |
| `WhaleSettings` | radiusX 34, radiusZ 22, lapSeconds 36, topY −12, backSize (7, 16), callLeadSeconds 3 |
| `CrumbleSettings` | fallDelay 0.8, returnSeconds 8 |
| `AACannonSettings` | minRange 8, maxRange 38, minPitch −10, maxPitch 75, shellSpeed 45, reloadSeconds 1.2, burstRadius 5, proximityRadius 3, maxDamage 65, minDamage 25, fuelDrain 0.8, carrierFuelDrain 0.2, groundedMultiplier 0, interactRadius 2.6, maxOperateDistance 3.4 |
| `WeaponSettings_SMG`, `_Sniper`, `_GrenadeLauncher` | section 8. Turn `enableDamageFalloff` **off** on the sniper (it's on by default) |
| `PickupSettings` (new field) | sniperRespawnSeconds 40 |
| `MobileControlsSettings` (new fields, all maps) | touchSprintMode Edge, sprintButtonOffset 200, sprintButtonReach 140, sprintButtonAngle 35, sprintButtonSize 120 |
| `BotSettings` (new fields) | jetHopApex 2, updraftSpeed 14, balloonGuardDistance 15 |

If you change `fuelSeconds`, `thrust`, `maxRiseSpeed`, `carrierFuelMultiplier`, the jump height or the walk speed, **recheck section 2.3**. Those numbers decide whether hops are possible.

## 13. Netcode (Fusion 2 Shared Mode)

| System | Owner | Synced data | How |
|---|---|---|---|
| Jetpack | each player | fuel (1 float), `IsAirborne`, `IsThrusting` (for the flame) | Part of client-owned movement |
| Rings, updrafts | each player | none | Pure local checks against their own player. **No network cost** |
| Whales | nobody (calculated) | none | `MapClock` start tick from the Master Client (Desert Rally's train uses the same `MapClock`: build it once, share it). `t = (Runner.Tick − StartTick) × Runner.DeltaTime` |
| Whale riders | each player | none extra | The owner adds the whale's movement to their own each tick |
| Cracker stones | Master Client | 9 "touched" ticks | The player's owner reports the first touch. Lag can only make a stone fall *late*, never early |
| Cannon | Master Client | operator, aim, shell, reload | Same pattern as `NetworkMortar`. Victim's owner applies the damage and drain, and ignores both if it's on the ground |
| Balloon flag | Master Client | existing flag state | Uses the existing `Dropped` state and `WorldAnchorPosition` |
| Falling | each player | existing health | The owner kills itself below `killY` |

- **Known look:** other riders are drawn slightly in the past, so they appear to slide on a whale's back: about 0.7 to 1.1 m at the 189 ms delay measured on 2026-12-30. The back is flat and 16 m long, so they never look like they're floating. If it bothers players, send positions relative to the whale.
- **Kill credit:** an enemy who hurt you in the last 5 s gets the kill when you fall (and the carrier bonus if you had the flag). `NetworkHealth` keeps only the last attacker's name and team today, so it must also remember their id and the time.

## 14. Build instructions

1. **Editor script:** `Assets/_Project/Scripts/Editor/SkyIslandsBlockoutBuilder.cs`, menu `Flag Bandits/Build Sky Islands Blockout`. Same approach as `RuinedTownBlockoutBuilder`: data table, mirrored in code, re-runnable.
2. **Scene:** `Assets/_Project/Scenes/Map_SkyIslands.unity`. Add it to the Build Settings scene list, and to the **end** of `RoomSettings.availableMapScenes` and `availableMapLabels` ("Sky Islands"). Quick Play always loads the first map in that list, so Ruined Town must stay first. Sky Islands is then Private Rooms only until Rishi decides otherwise.
3. **Hierarchy:** the Ruined Town groups (minus `Ladders` and `Doors`) plus `AirFeatures` (rings, updrafts), `Whales`, `CrackerBridge` and `Cannon`.
4. **Colliders:** BoxCollider on everything except wedges (MeshCollider). Whales: one kinematic BoxCollider on a new layer `MovingPlatform`. Rings and updrafts: no colliders, calculated.
5. **Static:** islands and cover. Not whales, stones, rings or pickups.

### Build order

One step per session. Test it, then **play one Ruined Town match (Quick Play, with bots)** before the next step. Steps 1, 2a and 2b come first because every island distance depends on how the jetpack really feels.

| Step | Build | Done when | Could break in Ruined Town | Tier |
|---|---|---|---|---|
| **1** | **Jetpack prototype in a test scene, PC only** (details below) | Every test lane gives the expected result | Jump and gravity: jump height 1.8 m, ladders, late and early jump, jumping off a ladder | STRONG |
| 2a | Jetpack on the phone: fly with the stick and with Jump (17.2, A and B) | Both ways work, and the lanes still pass with each | Move stick, sprint at the edge, the Jump button. A Jump button stuck on after locking the phone | STRONG |
| 2b | Sprint button above the stick (17.2, C; rules in 17.4), in the same test APK | Rishi has tried every mix on his phone and picked one way to fly **and** one way to sprint | **Sprint on every map.** Keep `touchSprintMode` on Edge until Rishi picks, so Ruined Town plays as today. If he picks the button: test sprint, strafing, carriers and the sprint hint there | STRONG |
| 3 | Greybox of the map, bases, spawns, pickup markers. Bots off | 8 test players spawn clear of walls. All of section 2.3 can be flown, with and without the flag | Nothing in play, only the map list: check that Quick Play still opens Ruined Town | FAST |
| 4 | `MapRules` falling: below `killY` you die, "The Void" label, 5 s kill credit | You die every time and nobody goes home with the flag. The right player gets the kill | Falling out of the map must still put you back at spawn there. Kill feed, score and carrier bonus | STRONG |
| 5 | Jetpack online: flame, `IsAirborne`, respawn lock, fuel display (needs the UI_DESIGN additions in 17.6) | Two clients see each other's flames. Picking up the flag cuts the fuel at once | Player prefab and respawn. The fuel display must not show there | STRONG |
| 6 | Balloon flag | Drop it over the void: it hangs 10 s, both teams can touch it, then it goes home | Flag drops on roofs, stairs and ladders. The 10 s return | STRONG |
| 7 | Updrafts (center and both geysers) | They lift a carrier to the Donut and to K1 | Nothing: no shared code outside the jetpack | FAST |
| 8 | NavMesh, links, bot hops, bots on | Bots capture by the Deck, Belly and Crown | Bots on ladders and roof drops, because `BotMotor` handles those links too | STRONG |
| 9 | `MapClock` + whales (reuse Desert Rally's `MapClock` if it exists) | Trust Fall lands 9 of 10. Both clients see the same whale place | Flag drop check and camera collision, if the new layer is set up wrong | STRONG |
| 10 | Rings | Run times match 7.2. A carrier who misses one falls | Nothing | FAST |
| 11 | Anti-air cannon | No effect on grounded players. Carrier loses 0.2 s, others 0.8 s | The mortar, if code is shared with it: mount, exit, touch buttons | STRONG |
| 12 | SMG (and bots use it) | 15 hits kill up close | Rifle and shotgun pickups and ammo. Add new enum values **at the end** of `WeaponType` and `PickupType`, or saved pickups change type | FAST |
| 13 | Sniper: zoom, no falloff, 40 s respawn | 2 hits kill at 50 m | Camera view and sensitivity after zooming. Pickup times must stay 20 s | FAST |
| 14 | Grenade launcher | 3 direct hits kill | Hand grenades: bounce, timer, damage | FAST |
| 15 | Cracker Bridge | Stones fall for everyone at the same time and come back | Nothing | FAST |
| 16 | Full playtest: 5v5, then 8v8, on a cheap phone | The checklist below. Rishi decides on flag throwing and the High-Five | – | Mixed |

### Step 1 in detail: the jetpack prototype

**Goal:** find out if the reach numbers in 2.2 are true in the game. No network, no map, no art.

**Before starting:** Unity must be free (the Desert Rally session uses it too), and the open changes in `PlayerMovement.cs` should be committed first.

1. **New files**
   - `Scripts/Player/JetpackSettings.cs` + `Settings/JetpackSettings.asset`: the values in section 12.
   - `Scripts/Player/PlayerJetpack.cs`: holds the fuel and nothing else. It gives `Fuel`, `IsThrusting`, `AddFuel`, `DrainFuel`, and one method that takes the current vertical speed and returns the new one.
   - `Scripts/Gameplay/MapRules.cs` (ScriptableObject, only `jetpackEnabled` for now) and `MapRulesSource.cs` (scene component that points to it).
   - `Scripts/Editor/JetpackTestSceneBuilder.cs`, menu `Flag Bandits/Build Jetpack Test Scene`, makes `Scenes/Test_Jetpack.unity`. Copy the light, camera and `Player` prefab setup of `OfflineTest.unity`, which already runs the player without Photon.
2. **Change in `PlayerMovement` (small):**
   - If the scene has a `MapRulesSource` with `jetpackEnabled`, add `PlayerJetpack` to the player at runtime. **Otherwise nothing changes**, so the prefab and Ruined Town are untouched.
   - Read "Jump held" next to the existing "Jump pressed". Ignore it while `IsEditingLayout`.
   - In `HandleJumpAndGravity`, after gravity is added: `speed = max(speed, min(speed + thrust × dt, maxRiseSpeed))` while Jump is held, fuel is left, the player is off the ground, and the jump has reached its top (`waitForJumpTop`). It must never slow down a rise that is already faster, such as the jump itself.
   - Only with a jetpack: set upward speed to 0 when the body hits a ceiling.
   - No thrust on ladders or while operating the mortar.
3. **Test scene:** start pads are 8 × 1 × 8 with the top at y = 20 and the front edge at x = 0. Landing pads are 8 × 1 × 8 and start at x = gap. Lanes are 14 m apart in z. A miss falls to y −10, where the existing reset puts you back at the start.

| Lane | Gap | Landing top y | Stands for | Carrier | Normal player |
|---|---|---|---|---|---|
| 1 | 7.0 | 22 | Home → Orchard | lands | lands |
| 2 | 7.0 | 24 | Orchard → Donut | lands | lands |
| 3 | 8.0 | 22 | K1 → K2 → K3 | lands | lands |
| 4 | 8.0 | 20 | Home → Pier | lands | lands |
| 5 | 8.5 | 19 | Root → Cellar, and back | lands both ways | lands |
| 6 | 8.1 | 18 | Porch → Root, and back | lands both ways | lands |
| 7 | 12.0 | 20 | too far for a carrier (reach 11.0) | **must fall** | lands (reach 21) |
| 8 | 0 | 26 | Porch → Home climb (6 m) | lands | lands |
| 9 | 0 | 32 | 12 m climb | **must fall short** (7.3 m) | lands (13 m) |
| 10 | 2.5 | 8, pad 7 × 1 × 16 | Trust Fall: walk off, no jump | lands about 4.9 m out | sprinting overshoots |
| 11 | – | ceiling underside at y 24 over the start pad | ceiling test | drops at once, never sticks | same |

4. **Debug keys and text (test scene only):** a key that switches carrier on and off (`SetCarryingFlag`), and on-screen fuel, height, highest point and distance of the last flight.
5. **Done when:**
   - [ ] Every lane gives the result in the table, **by just holding Jump from the ground**. Carrier lanes: 9 of 10 tries.
   - [ ] Highest climb is about 13 m normal and 7 m carrier.
   - [ ] A carrier who takes off again at once, without waiting 0.7 s, falls on lanes 1 to 6.
   - [ ] Results are the same at 30 and 60 FPS (offline movement runs per frame, online at 32 ticks/s).
   - [ ] Ruined Town: jump height, ladders and a full bot match feel exactly as before. 0 console errors.
6. **If a lane fails:** first change `JetpackSettings`, then re-measure. Move islands (2.3) only if no setting feels good, and write the new numbers into this spec before step 3.

**Steps 2a and 2b** add the touch controls to the same scene, in their own test APK (don't leave the test scene in the Build Settings list). Put two switches on the test screen, one for the flying mode and one for the sprint mode, so Rishi can compare without a new APK. Not checked yet: whether `GameHUD.prefab` with its touch controls runs in a scene without Photon. If it doesn't, use `NetworkTest.unity` as the base instead.

### ⚠ Existing code that must change first (found while checking the code)

| File | Today | Needed |
|---|---|---|
| `PlayerMovement.CheckFallReset` | Falling below y −10 **teleports you to your own spawn, alive, still holding the flag** | Must kill instead. Otherwise jumping off the map is a free trip home with the flag. Also, −10 is above the whales (−12) |
| `NetworkFlag.TryResolveGroundDropPosition` | Over a void the flag already hangs in the air, but below y −5 it goes straight home, and between −5 and 0 it's moved up to y 0 | Use the balloon limits (−6 to 16), and ignore `MovingPlatform` and Cracker stones |
| `PlayerMovement` vertical speed | Hitting a ceiling doesn't stop upward speed, so a jetpack would stick to island undersides | Set upward speed to 0 on a ceiling hit |
| `PlayerMovement` input | Jump is a single press | Also read "Jump held" (keyboard + `MobileInputState`) |
| `BotMotor.TickDrop` | Only made for falling | Add the `JetHop` arc |
| `NetworkHealth.ResolveAttackerName` | A death with no attacker shows as "Self". The last attacker's id isn't kept | Add a "The Void" label and the 5 s kill credit |
| `WeaponLoadout.GrantPickup`, `NetworkPickup`, `BotLoadout` | Know only rifle, shotgun and grenades. An unknown pickup gives nothing | Add the SMG, sniper and launcher |
| `PlayerSettings.fallResetY` | One value (−10) for all maps, and the whales swim at −12 | `MapRules.killY` replaces it on this map only |

All of these were checked again in the code on 2026-12-31. The HUD needs a fuel display. **That needs a UI_DESIGN.md addition first** (section 17.6).

### Acceptance checklist
- [ ] 0 console errors with 2 MPPM players.
- [ ] A carrier can finish all six routes in section 11, in both directions.
- [ ] A carrier who takes off again without refuelling falls.
- [ ] Falling kills every time. Nobody is ever teleported home with the flag.
- [ ] Flag dropped over the void hangs, can be grabbed from the air, and returns after 10 s.
- [ ] Trust Fall lands on the whale 9 out of 10 times inside the 4 s window.
- [ ] Both clients see the whales within 1 m of each other.
- [ ] A carrier who misses a ring falls. A sprinter without the flag can skip one.
- [ ] The cannon does nothing to players standing on islands, and can't aim at the Belly.
- [ ] No spawn slot can be hit from K1, K2 or K3.
- [ ] One cannon hit never drops a carrier who flies the hop well. A hit plus a late start on an uphill hop does.
- [ ] 8v8: 16 players and bots spawn without overlapping, in both bases.
- [ ] Touch: a player can take off, fly to the next island and shoot on the way.
- [ ] Ruined Town: no jetpack, no fuel display, and Quick Play still opens it.
- [ ] NavMesh links form one graph. Bots capture by the Deck, Belly and Crown routes.
- [ ] Under 150 draw calls from K3 looking across the whole map.

## 15. Performance (low-end Android)

- 78 boxes from 42 table rows: the lightest of the three maps. Estimate for 5v5, to be checked with the Frame Debugger:

| Item | Draw calls (estimate) |
|---|---|
| Islands + cover (static batching) | 15–25 |
| 10 players + weapons + jet flames | 25–35 |
| 2 whales (one mesh, one material, moved in code) | 2–4 |
| 5 rings, 9 stones, 3 updrafts (instanced) | 5–8 |
| Flags, balloons, pickups, VFX | 15–20 |
| UI | 15–20 |
| Sky dome + cloud cards | 3–5 |
| **Total, 5v5** | **≈ 80–117 of 150** |
| **Total, 8v8** (16 players ≈ 40–56) | **≈ 95–138 of 150**. Tight, so measure it on a cheap phone |

- The whole map can be visible at once, so there's no occlusion to rely on. Keep island undersides under 300 triangles and use an LOD at 50 m.
- Clouds: at most 12 see-through cards, never in front of the play area (overdraw is what kills low-end phones).
- Whale swimming: a small sine wave in the shader, no bones.
- No real-time shadows. A **blob shadow under every player in the air** is required, because it's how you judge landings.
- Final art keeps these colliders.

## 16. Rishi's answers (all given 2026-12-31)

| # | Question | Answer |
|---|---|---|
| 1 | High-Five (a teammate's touch gives fuel) | **Not now. Backlog**, maybe later (7.4) |
| 2 | Balloon flag: it hangs in the air for 10 s instead of going straight home | **Yes** |
| 3 | The cannon only affects players in the air | **Yes**, with damage raised to 65 for 160 HP |
| 4 | Flag carriers may ride the whales | **Yes**. If it's too safe, make the lap slower |
| 5 | Sniper: 2 hits to kill, back every 40 s | **Yes**, to start |
| 6 | Names Bonnie, Clyde, Donut, Cracker Bridge | **Keep them** |
| 7 | Jetpack only on this map | **Yes** |
| 8 | Throwing the flag to a teammate | **Decide after the first playtest.** Backlog, affects all maps |

Extra decisions from the update, same day:

| Topic | Answer |
|---|---|
| Cannon drain on a flag carrier | **0.2 s** instead of the whole tank |
| Grenade launcher at 160 HP | **Keep 70** damage (3 direct hits) |
| Jetpack on touch | **Open.** Rishi wants the left thumb to fly, like Mini Militia. Decided on the phone after build step 2b (section 17) |
| Sprint button like CoD Mobile | **Build it for the phone test** (step 2b). Whether it replaces sprint at the edge of the stick is decided there, because it would change every map |

## 17. Jetpack on touch (proposal, decide on the phone after build step 2b)

### 17.1 The problem
Fire and Jump both belong to the right thumb. If flying means holding Jump, you can't aim or shoot while the jetpack burns. Rishi's idea (2026-12-31): fly with the **left** thumb on the move stick, like Mini Militia.

Mini Militia is 2D, so stick up can mean "fly". Here stick up means "run forward", and the edge of the stick is already sprint. So the stick may only fly **in the air**.

### 17.2 The options to try on the phone

| | How it works | Good | Bad |
|---|---|---|---|
| **A. Stick** | Tap Jump. In the air, stick at the edge = jetpack on, ease back = off | The right thumb stays free to aim and shoot. Closest to Mini Militia | You can't fly straight up. Every sprint jump burns some fuel |
| **B. Hold Jump** | Hold Jump to fly, drag the same thumb to look around | Same as PC. Can go straight up | No shooting while it burns: let go, then press Fire |
| **A + B** (my pick to try first) | Both work at the same time | Stick for fighting, Jump for going straight up | Two ways to explain to new players |
| **C. Sprint button** (Rishi's idea, like CoD Mobile) | A sprint button above the stick: drag up to it to sprint. Goes together with A, B or A + B | Sprint and flying are clearly apart. Harder to sprint by accident | Changes sprint on **every map**. Sprinting needs a longer drag |

**All of them get built and compared (Rishi, 2026-12-31).** Two settings, so switching takes no code:
- `JetpackSettings.touchFlyMode`: Stick / HoldJump / Both
- `MobileControlsSettings.touchSprintMode`: Edge (today's sprint, stays the default until Rishi picks) / Button

Try them in this order: Both + Edge, then Both + Button, then Stick or HoldJump alone.

### 17.3 Exact rules for flying

| Topic | Rule |
|---|---|
| Stick on / off | The sprint values that exist: on at 0.80, off under 0.70 (`MobileControlsSettings`) |
| Needs a Jump press first | The stick flies only after Jump was pressed since you last stood on the ground, on take-off or in the air. So running off the base edge for a Trust Fall burns nothing |
| Top of the jump | The same as PC: nothing burns until the jump stops rising |
| Speed | Sprint mode Edge: stick at the edge = 9 m/s in the air, as today. Sprint mode Button: see 17.4. A carrier always flies at 4.5 |
| Jump button drag (B) | Turns the camera exactly like the Fire button drag: same gain, same Fire drag slider, no drag threshold |
| Let go of everything | Locking the phone, opening pause or the layout editor stops the thrust (`MobileInputState.ResetAll` must also clear "Jump held") |

### 17.4 Exact rules for the sprint button

| Topic | Rule |
|---|---|
| Look | A round 120 px button with a running-man icon, 200 px straight above the center of the stick. It shows only while a thumb is on the stick, and moves with the stick, because the stick appears where the thumb lands |
| Start | The thumb is 140 px or more from the stick's center and within 35° of straight up. The knob itself still stops at 96 px |
| Lock | Once on, sprint stays on in **any direction** while the stick is pushed. It stops when the stick comes back under 0.70 or the thumb lifts. Without this lock, touch players could only sprint forwards, while PC players sprint in every direction |
| Stick at the edge, on the ground | Walks (6 m/s). It no longer sprints by itself in this mode |
| In the air | The edge **and** the sprint button both fly. A thumb that was sprinting is already up at the button, so "fly only below the button" would stop the jetpack on every sprint jump |
| Speed in the air | What you had at take-off: 9 if sprint was on, 6 if not. Easing back stops the thrust but keeps that speed until you land |
| Flag carrier | Button greyed out with a lock icon. Carriers can't sprint, but they fly with the edge of the stick as usual |
| Room on screen | At the default spot, and in the Claw layout, it clears the other buttons. If the thumb lands high up, draw the button inside the safe area. The 140 px distance still decides |
| Layout editor | The button belongs to the stick: no new entry, and saved layouts keep working |

### 17.5 Fuel display
- A thin arc on the right side of the crosshair, all platforms. It empties downwards, and hides when the tank is full and you're on the ground.
- Under 25% fuel it turns `danger` **and blinks**, so it doesn't depend on color alone. Empty = one short click sound.
- A carrier's arc is half as long, so half fuel is visible without text.
- With option B or A + B, the Jump button also shows the fuel as a ring around it. With option A, the move stick's sprint arrow becomes a flame while it burns.
- Colors and sizes come from `UITheme`. Shown only on maps with a jetpack.

### 17.6 What `UI_DESIGN.md` needs before step 5 (not edited here)

Only the options Rishi picks go in.

| Section | Addition |
|---|---|
| 6 In-Game HUD | The fuel arc. The rule "the HUD must never cover the crosshair" needs an exception for it: thin, beside the crosshair, only in the air |
| 7.2 Layout | The Jump button keeps its place and id (`jump`), so saved layouts and presets still work |
| 7.3 Move stick | Edge of the stick in the air = jetpack (option A). The sprint button and its lock, instead of sprint at the edge (option C) |
| 7.7 Other controls | Jump: hold and drag (option B). Action button labels `USE CANNON` and `EXIT` |
| 7.8 State rules | New rows: "In the air", "Out of fuel" and "Cannon" (same as Mortar) |
| 7.12 Hints | With option C, the sprint hint changes from "Push to the edge to sprint" to "Drag up to the button to sprint", on every map. A flying hint that shows only on this map, for example "Tap JUMP, then push the stick to the edge to fly" |
| 7.7 / 7.8 Sniper zoom | **No touch button exists for zoom.** This map has no hand grenade pickups, so the Grenade button could become ZOOM while you hold the sniper. Rishi to decide before step 13 |

## 18. After Rishi's first try of the jetpack (2027-01-02, PC)

**Good:** the jetpack feels right. **Problem:** without the flag you can fly over two platforms at once. **Wish:** the tank should refill much faster.

**Why:** a sprinting player flies about 32 m, but the gaps are 7 to 8.5 m. On the real map that skips whole islands: Home → Donut is 29 m and K1 → K3 is 26.5 m.

| Value | Was | New start value [T] | Result (calculated) |
|---|---|---|---|
| Top flying speed (new field `maxFlySpeed`) | 9 when sprinting | **6 m/s**, from the moment the jetpack burns until you land | Reach about 21 to 23 m, so no island can be skipped |
| `refuelDelay` | 0.2 s | **0.1 s** | |
| `refuelPerSecond` | 1.6 | **4** | Full after 0.5 s (normal), 0.3 s (carrier) |

- A carrier's reach stays 11 m, so the hops in 2.3 and the half-fuel rule don't change.
- A jump **without** the jetpack keeps the sprint speed. Boost rings are faster than the limit on purpose.
- Where this file says a carrier has to wait 0.7 s before the next hop, it is now 0.3 s.
- **Measure again in the test scene:** lanes 1 to 9, and "takes off again at once and falls". **Calculate again before step 10:** the Ring Run times for sprinting (7.2).

**Measured in the test scene (2027-01-02, real player and colliders, same results at 30, 60 and 32 steps/s):**

| What | Carrier | Walking | Sprinting |
|---|---|---|---|
| Reach, landing at the same height | 10.9–11.0 m | 21.1–21.2 m | **22.4–22.5 m** (was about 32) |
| Speed while the jetpack has burned | 4.5 m/s | 6 m/s | **6 m/s** |
| Sprint jump without the jetpack | – | – | 9 m/s, unchanged |
| Tank full after landing | 0.3 s | 0.5 s | 0.5 s |
| Highest climb | 7.2–7.3 m | 13.2–13.3 m | same |

| Lane | Carrier | Normal (walking and sprinting) |
|---|---|---|
| 1 to 6 (5 and 6 also back) | lands 10/10 | lands 10/10 |
| 7 (12 m) | falls 10/10. Crosses only when Jump is pressed up to about 0.08 s **after** leaving the edge | lands 10/10 |
| 8 (6 m climb) | lands | lands |
| 9 (12 m climb) | falls short | lands |

- **"Takes off again at once and falls":** true on lanes 1 to 6 with up to 0.15 s on the ground (0 of 10). With 0.2 s some hops work, from 0.25 s all of them do.
- **Trust Fall (lane 10):** a sprinter lands 0.1 to 0.3 m before the far edge instead of overshooting, and stays on when they let go of the stick.
- **Ceiling (lane 11):** a hit stops the thrust until Jump is pressed again or the player lands. Without that, holding Jump would press them against the ceiling until the tank is empty.
- **Step 2a is built:** `touchFlyMode` Stick, HoldJump and Both follow 17.3 and pass lanes 1 to 6 (10 of 10 each, with and without the flag). Opening pause also lets go of all touches, but only on maps with a jetpack. Not tried on a phone yet.
- **`GameHUD.prefab` doesn't show its touch controls without Photon,** so the test scene takes only `MobileControls` out of it. Rebuild the test scene after changing the touch controls.

**Orchard made thinner (Claude, 2027-01-02, Rishi can change it):** with 3 m a flag carrier who holds Jump hits its underside on the way Porch ↔ Root and falls. With 1 m all three flights tried in the editor landed, Porch → Root only just. Recheck it when testing the combined version.

**Steps 4, 5, 6, 7, 10 and 11 are built (2027-01-02).** Tested in the editor with one client and a bot, on the Ruined Town map with these rules switched on. Not tested yet: two real clients, a phone, the real map.

| Step | How it works in the code | Measured |
|---|---|---|
| 4 Falling | `MapRules.fallKills`, `killY`, `knockoutCreditSeconds`. `NetworkHealth.ApplyFallDeath` | Hit 1.9 s before: the attacker gets the kill. 6.5 s before: "The Void" |
| 5 Online | `NetworkPlayer.IsAirborne`, `IsThrusting`, `JetpackFuel`. Flames of all players are one particle system | First thrust 0.48 s after a respawn |
| 6 Balloon | `NetworkFlag` + `FlagBalloon`. Skips the layer `MovingPlatform` | Hangs at y −6 and y 16, home after 10.0 s, can be grabbed in the air |
| 7 Updrafts | `Updraft`, `UpdraftSettings` | Donut after 1.1 s, then up to y 12.8. Geyser: 16.8 m above home |
| 10 Rings | `BoostRing`, `RingSettings`, `RingBoost` | See 7.2 |
| 11 Cannon | `NetworkAACannon`, `AACannonOperator`, `AACannonView`, `AACannonSpawnPoint` | Direct hit 65, 2 m beside 51, on the ground 0. Drain 0.8 and 0.2 s. 5 shots in 6 s |

- **Cannon, how a shell bursts:** at the closest point to an enemy in the air if that is within 3 m, otherwise at the aim point, at the latest after 38 m. The burst itself can reach someone who stands closer than 8 m.
- **For the map builder:** `AirFeatureBuilder.CreateRing`, `AirFeatureBuilder.CreateUpdraft` and `AACannonSetup.AddSpawnPoint(mount, 0.6f)`.

**Falling kills (confirmed to Rishi):** the map is separate islands at different heights, with nothing between them. Build step 4 adds it. The test scene only puts you back at the start.

**Slower with a big gun (PROGRESS.md → Backlog):** it also counts in the air. With a shotgun the reach is about 19 m, which is enough for every gap.
**Carriers may hold big guns (Rishi, 2027-01-02):** at 3.7 to 3.8 m/s their reach drops to about 9 m, and hops of 8 m or more are no longer safe. So on this map a carrier in the air must always move at 4.5 m/s, whatever they hold.
