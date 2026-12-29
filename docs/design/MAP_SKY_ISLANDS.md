# Map 3 — Sky Islands (spec v1, build-ready, by Claude)

> Post-MVP map. Build it **exactly** after Rishi approves section 16. If a number
> looks wrong or two objects overlap badly, write it under PROGRESS.md → "Open
> Questions" and ask Rishi. Don't improvise.

## 0. Signature Clip-Worthy Moments

**The pitch:** two bandit hideouts float above nothing, and two giant sky whales named **Bonnie and Clyde** circle underneath them.

| Moment | What happens | Why it's different |
|---|---|---|
| **The Trust Fall** | You grab the flag, run off the front of the enemy base and drop 12 m into empty sky… onto the back of a passing whale. It carries you home | The best escape on the map looks like a mistake. It only works if you know the timing |
| **The High-Five** | You're out of fuel and falling. A teammate flies into you, and the touch gives you their fuel | A mid-air rescue that needs no button. It's how half-fuel carriers survive |
| **The Balloon Flag** | A carrier dies over the void. The flag pops a balloon and **hangs in mid-air for 10 s** | Both teams jump into nothing to grab it |
| **Burn the Bridge** | The Cracker Bridge falls apart 0.8 s behind whoever crosses it | The carrier's escape destroys the chasers' path |
| **Pop-Up Surprise** | An updraft shoots you from the lowest island through the hole in the Donut, right beside the anti-air gunner | The deadliest gun on the map has a hole in the floor next to it |
| **The Ring Run** | Five boost rings over open void. Each one refuels and slingshots you. Miss one with the flag and you fall | The fastest way home has no floor |

Falling always kills. Everything above is a way to *almost* fall.

---

## 1. Conventions (read first)

- Same conventions as `MAP_RUINED_TOWN.md` section 1, but **y = 0 is the top of the home islands**. There is no ground.
- **Blue (Team A) = West (−X). Orange (Team B) = East (+X).** North = +Z (Crown). South = −Z (Ring Run).
- **Mirror rule:** every `_W_` object has an `_E_` twin at **(−x, y, z)**. rotY → −rotY, rotZ → −rotZ. Wedges flip their high edge. Objects without `_W_` are single.
- Boxes are **Center** + **Size**, axis-aligned. The box is the collider. Rocky undersides are **visual only, no collider**.
- Player pivot = capsule center: **spawn y = surface + 1.1**. Pad and link points use surface height.
- **Kill plane: y = −24** (`killY`). It's instant death, not a teleport.
- **Every number that affects gameplay is a tuning knob** in a ScriptableObject (section 12). Damage values assume 100 HP: scale them if player HP changes in Phase 9.

## 2. Metrics → geometry rules

### 2.1 Jetpack (new `JetpackSettings`)

| Value | Number | Notes |
|---|---|---|
| Control | jump, then **hold Jump in the air** | Same button on mobile, so no new control |
| Fuel | **1.6 s** of thrust. **Carrier 0.8 s** (locked half-fuel rule) | |
| Thrust / gravity | 34 up / −20 m/s² | |
| Max climb speed | 7.5 m/s | |
| Refuel | only while grounded: after 0.2 s, at 1.6 fuel-seconds per second | A carrier is full after 0.7 s, a normal player after 1.2 s |
| Speed in the air | unchanged: 6 / 9 / 4.5 m/s | |

Picking up the flag cuts your fuel to 0.8 s at once if you have more.

### 2.2 Reach (simulated at 64 ticks/s: full jump, then thrust from the top of the jump)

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

**Fall times:** Home deck → kill plane 1.55 s. Home deck → whale 1.1 s. Crown (y 12) → kill plane 1.9 s. That's how long a teammate has for a High-Five.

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

## 4. Bases (Blue shown. Orange = mirror)

Home island: **x −60..−40, z −11..11**, top y 0. The front edge (x −40) between the two porches is open. That's where Trust Falls start.

| Name | Center | Size | Notes |
|---|---|---|---|
| HM_W_Island | (−50, −1.5, 0) | (20, 3, 22) | top **y = 0** |
| B_W_Pedestal | (−50, 0.5, 0) | (5, 1, 5) | top **y = 1.0** |
| B_W_RampE | (−46.25, 0.5, 0) | (2.5, 1, 2.5) | wedge. High edge x = −47.5, low edge x = −45. 21.8° |
| B_W_RampS | (−50, 0.5, −3.75) | (2.5, 1, 2.5) | wedge. High edge z = −2.5, low edge z = −5 |
| HM_W_SpawnScreen | (−54.75, 1.2, 0) | (0.5, 2.4, 15) | front wall of the spawn room. Leaves a 3 m exit at each end |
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

**Spawns** (inside the spawn room, in index order):

| Index | Blue (yaw 90) | Orange (yaw −90) |
|---|---|---|
| 0 | (−57, 1.1, 0) | (57, 1.1, 0) |
| 1 | (−57, 1.1, 2.5) | (57, 1.1, 2.5) |
| 2 | (−57, 1.1, −2.5) | (57, 1.1, −2.5) |
| 3 | (−57, 1.1, 5) | (57, 1.1, 5) |
| 4 | (−57, 1.1, −5) | (57, 1.1, −5) |

The jetpack stays off for 0.5 s after a respawn, so nobody launches into the roof.

## 5. Islands (Blue half shown. Orange = mirror)

### 5.1 Deck: Orchard

| Name | Center | Size | Notes |
|---|---|---|---|
| OR_W_Island | (−25.5, 0.5, 0) | (15, 3, 14) | top **y = 2** |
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
| Damage | 40 at the center → 15 at the edge |
| **Fuel drain** | **0.8 s**: half a normal tank, or **a carrier's whole tank** |
| Players on the ground | **0 damage, 0 drain** (`groundedMultiplier` 0) |
| Operator | exposed, can't hold the flag (same as the mortar) |

It doesn't really kill people, **it makes them fall**. That's what the High-Five and the whales are for.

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
- **Trust Fall check:** the fall is 12 m and takes 1.1 s. A carrier drifts 4.9 m and lands at x 35.1. The whale's back covers x 30.5–37.5 ✅. A sprinter overshoots (9.9 m), so let go of the stick.
- The ride from one base to the other takes **18 s**, which is faster than walking with the flag. You refuel while you ride.
- Getting off: whale (−12) → Porch (−6) → Home (0). Each climb is 6 m of the carrier's 7.1 m ✅.
- Collision check: the whale plus a 2 m tall rider was tested at 720 points of the lap. It touches nothing ✅. Rocky undersides must stay above y −9 anywhere near the oval.
- **Never drop the flag on a whale:** a flag dropped above one ignores it and gets a balloon instead (7.5).

### 7.4 The High-Five (`JetpackSettings`)
When two teammates pass within **2 m** in the air and one has **less than 0.2 s** of fuel:
- the one who's low gains **0.6 s** (never above their own maximum) and stops falling for a moment,
- the other loses 0.6 s (never below 0),
- the same pair can't do it again for 3 s. Big clap sound, "SAVED!" banner, and it counts as an assist.

For a carrier, 0.6 s is three quarters of a tank. **Escorts are worth more here than on any other map.**

### 7.5 The Balloon Flag (`MapRules_SkyIslands`)
- Carrier dies above an island: the flag drops onto it as usual (the check goes 25 m down).
- Carrier dies over the void, **or falls to their death**: the flag hangs in the air where they were, kept between **y −6 and y 16**, with a balloon. It uses the normal 10 s return time and pickup radius.
- Its owners can also touch it to send it home, so both teams want to fly at it.

## 8. Weapons

| Weapon | Damage | Rate | Range | Ammo | Notes |
|---|---|---|---|---|---|
| Pistol | 20 | 5/s | 60 | ∞ | existing, everyone |
| **SMG** (new) | 11 | 13/s | 30 | 40 / 120 | 3° spread. Best in the air |
| Shotgun | 12 × 8 | 1.25/s | 22 | 8 / 16 | existing |
| **Sniper** (new) | 80 | 0.7/s | **55** | 5 / 10 | 2.5× zoom, accuracy drops to 4° in the air |
| **Grenade launcher** (new) | 70 → 20 | 1/s | 24 m/s arc | 4 / 8 | explodes on contact, 3.5 m splash |

Friendly fire is off for all of them and for the cannon. Your own grenades still hurt you at ×0.5.

### 8.1 Pickups (mirrored unless "single")

| Pickup | Blue | Orange | Notes |
|---|---|---|---|
| PK_SMG | (−30.5, 2.05, −4) | (30.5, 2.05, −4) | Orchard, first stop from home |
| PK_SMG_Pier | (−34, 0.05, −21) | (34, 0.05, −21) | Pier, start of the Ring Run |
| PK_Shotgun | (−26, −7.95, 0) | (26, −7.95, 0) | Root |
| PK_Sniper | (−19, 14.05, 24.5) | (19, 14.05, 24.5) | K2 |
| PK_GrenadeLauncher | (0, −8.95, −5.5) | single | Cellar, contested |

Respawn 20 s (existing `PickupSettings`). Sniper 40 s.

### 8.2 Sniper sightlines (55 m range)

| From → to | Dist | Result |
|---|---|---|
| K2 → enemy flag | 75.6 | ✅ out of range |
| K3 → either flag | 56.4 | ✅ just out of range |
| K3 → home front edge | 48.5 | ⚠ can be hit (intended) |
| K2 ↔ K2 | 44.0 | ⚠ sniper duel across the Crown |
| K2 / K3 → cannon operator | 26.5 / 18.4 | ⚠ the main answer to the cannon |
| K1 above a base → its flag | 23.6 | ⚠ an attacker who gets this far earns it |
| K1, K2, K3 → any of the 5 spawns (feet to head) | 29–63 | ✅ always blocked by the spawn room |

## 9. Player counts

| Mode | Works because |
|---|---|
| 1v1 / 2v1 | Whales and rings give a lone carrier a way home. The cannon can only be used by someone who isn't chasing |
| 3v3 | One each for the Crown, Deck and escort |
| 5v5 | All four layers are active, with a gunner and a sniper per team |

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
| Weapons | SMG and shotgun. No sniper or grenade launcher in v1 |
| Cannon | Bots don't use it in v1 |
| High-Five | Bots can **give** one. They don't fly out to do it |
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
| `MapRules_SkyIslands` | killY −24, fallKills true, jetpackEnabled true, flagBalloonMinY −6, flagBalloonMaxY 16, knockoutCreditSeconds 5 |
| `JetpackSettings` | fuelSeconds 1.6, carrierFuelMultiplier 0.5, thrust 34, maxRiseSpeed 7.5, refuelDelay 0.2, refuelPerSecond 1.6, respawnLockSeconds 0.5, highFiveRadius 2, highFiveFuel 0.6, highFiveLowFuel 0.2, highFiveCooldown 3 |
| `RingSettings` | radius 2.2, boostSpeed 16, carrierBoostMultiplier 0.75, boostSeconds 0.9, reuseSeconds 3 |
| `UpdraftSettings` | riseSpeed 14, refuels true |
| `WhaleSettings` | radiusX 34, radiusZ 22, lapSeconds 36, topY −12, backSize (7, 16), callLeadSeconds 3 |
| `CrumbleSettings` | fallDelay 0.8, returnSeconds 8 |
| `AACannonSettings` | minRange 8, maxRange 38, minPitch −10, maxPitch 75, shellSpeed 45, reloadSeconds 1.2, burstRadius 5, proximityRadius 3, maxDamage 40, minDamage 15, fuelDrain 0.8, groundedMultiplier 0, interactRadius 2.6, maxOperateDistance 3.4 |
| `WeaponSettings_SMG`, `_Sniper`, `_GrenadeLauncher` | section 8 |
| `BotSettings` (new fields) | jetHopApex 2, updraftSpeed 14, balloonGuardDistance 15 |

If you change `fuelSeconds`, `thrust`, `carrierFuelMultiplier` or the walk speed, **recheck section 2.3**. Those numbers decide whether hops are possible.

## 13. Netcode (Fusion 2 Shared Mode)

| System | Owner | Synced data | How |
|---|---|---|---|
| Jetpack | each player | fuel (1 float), `IsAirborne`, `IsThrusting` (for the flame) | Part of client-owned movement |
| Rings, updrafts | each player | none | Pure local checks against their own player. **No network cost** |
| Whales | nobody (calculated) | none | `MapClock` start tick from the Master Client. `t = (Runner.Tick − StartTick) × Runner.DeltaTime` |
| Whale riders | each player | none extra | The owner adds the whale's movement to their own each tick |
| Cracker stones | Master Client | 9 "touched" ticks | The player's owner reports the first touch. Lag can only make a stone fall *late*, never early |
| Cannon | Master Client | operator, aim, shell, reload | Same pattern as `NetworkMortar`. Victim's owner applies the damage and drain, and ignores both if it's on the ground |
| High-Five | the player who's low | RPC to the helper | The falling player's owner detects the touch, refuels itself, and tells the helper's owner to lose 0.6 s |
| Balloon flag | Master Client | existing flag state | Uses the existing `Dropped` state and `WorldAnchorPosition` |
| Falling | each player | existing health | The owner kills itself below `killY` |

- **Known look:** other riders are drawn slightly in the past, so at 100 ms delay they appear to slide up to about 0.6 m on a whale's back. The back is flat and 16 m long, so they never look like they're floating. If it bothers players, send positions relative to the whale.
- **Kill credit:** an enemy who hurt or drained you in the last 5 s gets the kill when you fall.

## 14. Build instructions

1. **Editor script:** `Assets/_Project/Scripts/Editor/SkyIslandsBlockoutBuilder.cs`, menu `Flag Bandits/Build Sky Islands Blockout`. Same approach as `RuinedTownBlockoutBuilder`: data table, mirrored in code, re-runnable.
2. **Scene:** `Assets/_Project/Scenes/Map_SkyIslands.unity`. Add it to `RoomSettings.availableMapScenes` and `availableMapLabels` ("Sky Islands").
3. **Hierarchy:** the Ruined Town groups (minus `Ladders` and `Doors`) plus `AirFeatures` (rings, updrafts), `Whales`, `CrackerBridge` and `Cannon`.
4. **Colliders:** BoxCollider on everything except wedges (MeshCollider). Whales: one kinematic BoxCollider on a new layer `MovingPlatform`. Rings and updrafts: no colliders, calculated.
5. **Static:** islands and cover. Not whales, stones, rings or pickups.

### Build order (stop at any line and the map still works)

| Step | Work | Tier |
|---|---|---|
| 1 | Greybox, bases, `MapRules`: falling kills, balloon flag | STRONG |
| 2 | Jetpack + carrier half fuel + fuel ring on the HUD | STRONG |
| 3 | Updrafts, then NavMesh links + bot hops | STRONG |
| 4 | `MapClock` + whales | STRONG |
| 5 | Rings | FAST |
| 6 | Anti-air cannon | STRONG |
| 7 | High-Five | STRONG |
| 8 | SMG, sniper, grenade launcher | FAST |
| 9 | Cracker Bridge | FAST |

### ⚠ Existing code that must change first (found while checking the code)

| File | Today | Needed |
|---|---|---|
| `PlayerMovement.CheckFallReset` | Falling below y −10 **teleports you to your own spawn, alive, still holding the flag** | Must kill instead. Otherwise jumping off the map is a free trip home with the flag. Also, −10 is above the whales (−12) |
| `NetworkFlag.TryResolveGroundDropPosition` | Over a void the flag already hangs in the air, but below y −5 it goes straight home, and between −5 and 0 it's moved up to y 0 | Use the balloon limits (−6 to 16), and ignore `MovingPlatform` and Cracker stones |
| `PlayerMovement` vertical speed | Hitting a ceiling doesn't stop upward speed, so a jetpack would stick to island undersides | Set upward speed to 0 on a ceiling hit |
| `PlayerMovement` input | Jump is a single press | Also read "Jump held" (keyboard + `MobileInputState`) |
| `BotMotor.TickDrop` | Only made for falling | Add the `JetHop` arc |
| `NetworkHealth.ResolveAttackerName` | A death with no attacker shows as "Self" | Add a "The Void" label and the 5 s kill credit |

The HUD needs a fuel ring around the crosshair. **That needs a UI_DESIGN.md addition first.**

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
- [ ] No spawn can be hit from K1, K2 or K3.
- [ ] High-Five works between two real clients, and with a bot giving.
- [ ] NavMesh links form one graph. Bots capture by the Deck, Belly and Crown routes.
- [ ] Under 150 draw calls from K3 looking across the whole map.

## 15. Performance (low-end Android)

- 78 boxes from 42 table rows: the lightest of the three maps. Estimate, to be checked with the Frame Debugger:

| Item | Draw calls (estimate) |
|---|---|
| Islands + cover (static batching) | 15–25 |
| 10 players + weapons + jet flames | 25–35 |
| 2 whales (one mesh, one material, moved in code) | 2–4 |
| 5 rings, 9 stones, 3 updrafts (instanced) | 5–8 |
| Flags, balloons, pickups, VFX | 15–20 |
| UI | 15–20 |
| Sky dome + cloud cards | 3–5 |
| **Total** | **≈ 80–117 of 150** |

- The whole map can be visible at once, so there's no occlusion to rely on. Keep island undersides under 300 triangles and use an LOD at 50 m.
- Clouds: at most 12 see-through cards, never in front of the play area (overdraw is what kills low-end phones).
- Whale swimming: a small sine wave in the shader, no bones.
- No real-time shadows. A **blob shadow under every player in the air** is required, because it's how you judge landings.
- Final art keeps these colliders.

## 16. Open Questions (Rishi to approve before building)

| # | Question | My recommendation |
|---|---|---|
| 1 | The High-Five is a new rule that isn't in AGENTS.md. Approve it? | Yes. It's the heart of this map, and it makes half fuel a team problem |
| 2 | The balloon flag changes "flag falls = back to base". Approve it? | Yes. Most of it already exists in the code |
| 3 | The cannon drains fuel and can't hurt players on the ground. OK? | Yes. It keeps the cannon scary without making the Donut unplayable |
| 4 | Should carriers be allowed on whales (18 s home, hard to reach)? | Yes. If it's too safe, raise the whale's lap time |
| 5 | Is a 40 s sniper respawn, 2-shot kill OK? | Yes to start |
| 6 | Friendly names: Bonnie, Clyde, Donut, Cracker Bridge. Keep them? | Yes, they make callouts easy |
| 7 | Jetpack only on this map, or everywhere? (The backlog mentions a booster) | Only here for now. Ruined Town's walls and spawns weren't checked for flying |
| 8 | Optional extra, not in this spec: throwing the flag to a teammate | Decide after the first playtest. It would affect all maps |
