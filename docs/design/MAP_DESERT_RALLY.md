# Map 2 — Desert Rally (spec v1, build-ready, by Claude)

> Post-MVP map. Build it **exactly** after Rishi approves section 16. If a number
> looks wrong or two objects overlap badly, write it under PROGRESS.md → "Open
> Questions" and ask Rishi. Don't improvise.

## 0. Signature Clip-Worthy Moments

**The pitch:** two bandit crews fight over a railway that runs through the skull of a dead giant worm. Its living child is still under the sand.

| Moment | What happens | Why it's different |
|---|---|---|
| **Beat the Train** | Every 40 s a 48 m freight train bursts out of the Skull's jaws and cuts the map in half for 3 s. Cross just ahead of it with the flag and everyone chasing you is stuck behind a moving wall | The map itself saves or kills your escape, and everyone hears it coming |
| **The Jawbreaker Jump** | A boosted 11.5 m highway jump **over the train tracks**. Time it right and you fly over a moving train | Miss the boost and you land on the tracks |
| **Ride the Worm** | The sand bulges, then the worm breaches and throws everything above it into the air. On foot, one breach throws you **onto the Skull**, next to the mortar operator | The worst hazard on the map is also its best shortcut |
| **Yoinked** | A player on foot pulls a crane lever. A giant magnet lifts an enemy buggy, crew and flag included, holds it for 2.5 s, then drops it | One player on foot beats a two-seat vehicle |
| **The Matador** | A normal jump clears a charging buggy with about 0.1 s to spare | Vehicle against foot is a duel, not an execution |

Everything here runs on clocks and warnings players can learn. Nothing is random.

---

## 1. Conventions (read first)

- Same conventions as `MAP_RUINED_TOWN.md` section 1: meters, +Y up, map center = (0,0,0), ground top y = 0.
- **Blue (Team A) = West (−X). Orange (Team B) = East (+X).** North = +Z (highway). South = −Z (dunes).
- **Mirror rule:** every `_W_` object has an `_E_` twin at **(−x, y, z)**. rotY → −rotY, rotZ → −rotZ. Wedges flip their high edge. Objects without `_W_` are single.
- Boxes are **Center** + **Size**, axis-aligned. Wedges use the same bounds, and the notes say which edge is high.
- Player pivot = capsule center, so **spawn y = 1.1**. Pickup, pad and link points use ground height.
- **Every number in this file that affects gameplay is a tuning knob** in a ScriptableObject (section 12). The numbers here are the starting values. Damage values assume 100 HP: if player HP changes in Phase 9, scale them by the same factor.

## 2. Metrics → geometry rules

### 2.1 On foot (current `PlayerSettings` / `CTFSettings`)

| Value | Number | Rule on this map |
|---|---|---|
| Walk / sprint / carrier | 6 / 9 / 4.5 m/s | Route times in section 11 |
| Jump | 1.8 m high. Sprint 7.6 m far | The 11.5 m highway gap can't be jumped on foot |
| Cover / wall heights | ≤ 1.2 m can be vaulted, ≥ 2.2 m is a wall | Exceptions: wrecks (1.5 m) and dune crests (1.5 m) can be climbed on purpose |
| Capsule | radius 0.5, height 2 | **Foot slots are 1.6 m wide** |
| Flag pickup / capture radius | 1.8 / 2.2 m | You must be on the pedestal, so you must leave the vehicle |

### 2.2 Buggy (new `VehicleSettings`)

| Value | Number | Rule on this map |
|---|---|---|
| Body (W × H × L) | 2.2 × 1.5 × 3.4 m. Gunner's head at 2.4 m | Foot slots (1.6 m) stop it. Narrowest vehicle path: 6 m. Lowest clearance: 4.4 m |
| Top speed / with the flag aboard | 18 / 13.5 m/s (×0.75, same rule as on foot) | |
| Acceleration | 12 m/s² | 13.5 m of road to reach top speed. The highway gives 36 m before the boost pad |
| Turn rate at top speed | 110°/s | 9.4 m turn radius |
| Boost pad speed / with the flag | 26 / 22 m/s for 1.2 s | End of the pad → lip is 12.25 m = 0.47 s, so boost is still active at the lip |
| Gravity | 20 m/s² (same as players) | Jumps are plain ballistics and can be calculated |
| Max step / slope | 0.5 m / 30° | Can't climb pedestals (1 m), curbs (0.8 m) or cover. Steepest vehicle ramp is 18° |

### 2.3 Jump math (range = v² · sin 2θ / 20, measured lip to lip at the same height)

The highway gap is **11.5 m**. The rear axle also has to clear it, so a safe jump needs **≥ 12.7 m**.

| Approach at the 18° lip | Range | Result |
|---|---|---|
| Boosted, 26 m/s | 19.9 m | ✅ clears by 7.2 m |
| Boosted with the flag, 22 m/s | 14.2 m | ✅ clears by 1.5 m. Tight on purpose |
| No boost, 18 m/s | 9.5 m | ❌ 2 m short, falls onto the tracks |
| No boost with the flag, 13.5 m/s | 5.4 m | ❌ |
| Dune crest (14°), 18 / 13.5 m/s | 11.6 / 7.7 m to the ground | Fun hop, never required |

## 3. Top view (schematic, not to scale)

```
 z=+50 ═════════════════ CLIFF (12 m) ═══════╡ ▓ ╞═════════════════ CLIFF ═════════════
 z=+30        ⟋on-ramp▔▔▔ HIGHWAY y5 »boost» ◢ │▓│ ◣ «boost« HIGHWAY ▔▔▔on-ramp⟍
 z=+21        ├slot  RIBCAGE (foot only, roofed) ┤▓├  RIBCAGE (foot only, roofed)  slot┤
 z=+16 ┌──gate──┐   [scrap]                      │▓│                     [scrap]   ┌──gate──┐
       │ bay    │                    N fork ⟶    │▓│   ⟵ N fork                    │    bay │
 z=0   │▣ ◆flag gate   (MAGNET)     (WORM 3)  [ SKULL y10 ]  (WORM 3)    (MAGNET)   gate flag▲ ▣│
       │ bay    │      lever⌂        S fork ⟶ [ + MORTAR ] ⟵ S fork         ⌂lever │    bay │
 z=−16 └──gate──┘                                │▓│                               └──gate──┘
 z=−20         ▬▬▬ ridge ▬▬▬   gap   ▬▬ ridge ▬▬ │▓│ ▬▬ ridge ▬▬   gap   ▬▬▬ ridge ▬▬▬
 z=−36        (WORM 1)  ◢dune◣  (WORM 2)         │▓│        (WORM 2)  ◢dune◣  (WORM 1)
 z=−50 ══════════════════════════════════════════╡ ▓ ╞═════════════════════════════════
      x=−90     −60      −40       −20         −3 0 +3        +20       +40      +60    +90
```
`▓` = train track (x −2..2, the full length of the map).

**The four lanes, north to south:**

| Lane | Who | Feel |
|---|---|---|
| Highway | vehicles (players can walk it, but can't cross the gap) | Speed and the big jump. Exposed to the mortar |
| Ribcage | **foot only** | Roofed, mortar-proof, close quarters |
| Scrap Road | everyone | Shortest route. Magnet, worm and the Skull all sit on it |
| Dune Sea | vehicles mostly | Wide and fast with little cover, and two worm holes per side |

## 4. Global geometry

| Name | Center | Size | Notes |
|---|---|---|---|
| ENV_Ground | (0, −0.25, 0) | (184, 0.5, 104) | top y = 0 |
| ENV_W_Wall_N | (−46.5, 6, 50.25) | (87, 12, 0.5) | leaves the 6 m train portal at x −3..3 |
| ENV_W_Wall_S | (−46.5, 6, −50.25) | (87, 12, 0.5) | same portal |
| ENV_PortalTop_N | (0, 8.75, 50.25) | (6, 6.5, 0.5) |  |
| ENV_PortalTop_S | (0, 8.75, −50.25) | (6, 6.5, 0.5) |  |
| ENV_W_Wall_End | (−90.25, 6, 0) | (0.5, 12, 101) |  |
| ENV_W_Cliff_N | (−46.5, 6, 44) | (87, 12, 12) | solid cliff behind the highway. The track runs through the 6 m cut |
| ENV_PortalBlock_N | (0, 2.75, 50.25) | (6, 5.5, 0.5) | **invisible**, stops players and vehicles. The train ignores it |
| ENV_PortalBlock_S | (0, 2.75, −50.25) | (6, 5.5, 0.5) | same |

Playable area: x −90..90, z −50..38 (180 × 88). The 12 m walls can't be cleared: a worm launch peaks at 11.5 m (section 8.2), and the mortar plinth (12 m + 1.8 m jump) is 35 m from the nearest cliff.

## 5. Bases (Blue shown. Orange = mirror)

Compound: **x −90..−60, z −16..16** (30 × 32). Main gate (east) is 9 m wide, the north and south gates are 6 m wide.

| Name | Center | Size | Notes |
|---|---|---|---|
| B_W_WallE_N | (−60.25, 1.5, 10.25) | (0.5, 3, 11.5) |  |
| B_W_WallE_S | (−60.25, 1.5, −10.25) | (0.5, 3, 11.5) |  |
| B_W_WallN_1 | (−80, 1.5, 16.25) | (20, 3, 0.5) |  |
| B_W_WallN_2 | (−62, 1.5, 16.25) | (4, 3, 0.5) |  |
| B_W_WallS_1 | (−80, 1.5, −16.25) | (20, 3, 0.5) |  |
| B_W_WallS_2 | (−62, 1.5, −16.25) | (4, 3, 0.5) |  |
| B_W_Pedestal | (−76, 0.5, 0) | (5, 1, 5) | top **y = 1.0** |
| B_W_RampE | (−72.25, 0.5, 0) | (2.5, 1, 2.5) | wedge. High edge x = −73.5, low edge x = −71. 21.8° |
| B_W_RampS | (−76, 0.5, −3.75) | (2.5, 1, 2.5) | wedge. High edge z = −2.5, low edge z = −5 |
| B_W_ShedRoof | (−85, 3.15, 0) | (10, 0.3, 17) | spawn shed |
| B_W_ShedScreen | (−81.25, 1.2, 0) | (0.5, 2.4, 12) | front wall. Leaves a 2 m exit at each end |
| B_W_ShedN | (−85, 1.5, 8.25) | (10, 3, 0.5) |  |
| B_W_ShedS | (−85, 1.5, −8.25) | (10, 3, 0.5) |  |
| B_W_ShedLip | (−80.25, 2.7, 0) | (0.5, 0.6, 16) | stops high shots into the shed |
| B_W_Cover_N | (−69.3, 0.6, 4) | (0.6, 1.2, 3) | defender half-cover, watches the main gate |
| B_W_Cover_S | (−69.3, 0.6, −4) | (0.6, 1.2, 3) |  |

**Vehicle-only blockers** (invisible, new layer `VehicleBlocker`, players walk through):

| Name | Center | Size | Why |
|---|---|---|---|
| VB_W_Pedestal | (−76, 1.5, 0) | (10.5, 3, 10.5) | Closest a buggy's center can get to the flag is 6.35 m. Radii are 1.8 and 2.2, so there are **no drive-by grabs or captures** |
| VB_W_Shed | (−85, 1.5, 0) | (10, 3, 17) | No running over players as they spawn |

**TeamBaseZone:** `Base_TeamA` at (−76, 0, 0), `FlagPedestal` at **(−76, 1.0, 0)**. `Base_TeamB` at (76, 0, 0), `FlagPedestal` at (76, 1.0, 0).

**Spawns** (inside the shed, in index order):

| Index | Blue (yaw 90) | Orange (yaw −90) |
|---|---|---|
| 0 | (−84, 1.1, 0) | (84, 1.1, 0) |
| 1 | (−84, 1.1, 2.2) | (84, 1.1, 2.2) |
| 2 | (−84, 1.1, −2.2) | (84, 1.1, −2.2) |
| 3 | (−84, 1.1, 4.4) | (84, 1.1, 4.4) |
| 4 | (−84, 1.1, −4.4) | (84, 1.1, −4.4) |

**Vehicle bays** (2 per team, 4 buggies in total):

| Bay | Blue | Orange | Faces |
|---|---|---|---|
| BAY_1 | (−67, 0, 10) yaw 0 | (67, 0, 10) yaw 0 | north gate → highway |
| BAY_2 | (−67, 0, −10) yaw 180 | (67, 0, −10) yaw 180 | south gate → dunes |

## 6. Lanes (Blue half shown. Orange = mirror)

### 6.1 Highway (north), deck z 26..34, y 5
Route: north gate → on-ramp → boost pad → kicker → **gap over the tracks** → land on the enemy's kicker or deck → their boost pad throws you onward.

| Name | Center | Size | Notes |
|---|---|---|---|
| HW_W_OnRamp | (−48, 2.5, 30) | (20, 5, 8) | wedge. Low edge x = −58, high edge x = −38. 14.0° |
| HW_W_Deck | (−25, 4.7, 30) | (26, 0.6, 8) | top **y = 5.0**, 4.4 m of clearance below |
| HW_W_Kicker | (−8.875, 6.015, 30) | (6.25, 2.03, 7.4) | wedge. Low edge x = −12, **lip x = −5.75, y = 7.03**. 18.0° |
| HW_W_KickerBase | (−8.875, 4.7, 30) | (6.25, 0.6, 8) | slab under the kicker |
| HW_W_PierA | (−36.5, 2.2, 30) | (1, 4.4, 2) |  |
| HW_W_PierB | (−22.5, 2.2, 30) | (1, 4.4, 2) |  |
| HW_W_PierC | (−7.5, 2.2, 30) | (1, 4.4, 6) |  |
| HW_W_RailN | (−25, 5.4, 33.85) | (26, 0.8, 0.3) | curb. Vehicles can't mount it, players can hop it |
| HW_W_RailS | (−25, 5.4, 26.15) | (26, 0.8, 0.3) |  |
| HW_W_KickerWallN | (−8.875, 6.4, 33.85) | (6.25, 2.8, 0.3) | keeps vehicles lined up with the gap |
| HW_W_KickerWallS | (−8.875, 6.4, 26.15) | (6.25, 2.8, 0.3) |  |

- **BP_W_Boost** pad: (−20, 5.05, 30), size (4, 0.1, 7), yellow. It pushes along the direction the buggy is already driving, so it works both ways.
- The gap: x −5.75..5.75, open down to the tracks. Train roof y 4.0, lip y 7.03, so a clean jump clears the train by **3 m**.
- Under the deck is an open, mortar-proof underpass with 4.4 m of clearance.
- Dropping from the deck onto the ribcage roof (y 4.4) is allowed for players on foot.

### 6.2 Ribcage (foot only), z 17..26
Route: slot at x −54 → rib hall → slot at x −8 → tracks → mirror. Side slots: x −36 and x −18 (to Scrap Road), x −27 (to the underpass). All slots are 1.6 m wide.

| Name | Center | Size | Notes |
|---|---|---|---|
| RB_W_WallS_1 | (−45.4, 2, 17.5) | (17.2, 4, 1) |  |
| RB_W_WallS_2 | (−27, 2, 17.5) | (16.4, 4, 1) |  |
| RB_W_WallS_3 | (−12.6, 2, 17.5) | (9.2, 4, 1) |  |
| RB_W_WallN_1 | (−40.9, 2, 25.5) | (26.2, 4, 1) |  |
| RB_W_WallN_2 | (−17.1, 2, 25.5) | (18.2, 4, 1) |  |
| RB_W_CapW_S | (−54.25, 2, 18.85) | (0.5, 4, 3.7) |  |
| RB_W_CapW_N | (−54.25, 2, 24.15) | (0.5, 4, 3.7) |  |
| RB_W_CapE_S | (−7.75, 2, 18.85) | (0.5, 4, 3.7) |  |
| RB_W_CapE_N | (−7.75, 2, 24.15) | (0.5, 4, 3.7) |  |
| RB_W_Roof | (−31, 4.2, 21.5) | (46, 0.4, 9) | ribcage skin. **Blocks mortar** |
| RB_W_Rib_1 | (−48, 2, 19.25) | (1, 4, 2.5) |  |
| RB_W_Rib_2 | (−42, 2, 23.75) | (1, 4, 2.5) |  |
| RB_W_Rib_3 | (−32, 2, 19.25) | (1, 4, 2.5) |  |
| RB_W_Rib_4 | (−22, 2, 23.75) | (1, 4, 2.5) |  |
| RB_W_Rib_5 | (−13, 2, 19.25) | (1, 4, 2.5) |  |

### 6.3 Scrap Road (center), z −17..17
Route: main gate → magnet zone → worm hole 3 → fork around the Skull (N fork z 10..17, S fork z −18..−10) → tracks → mirror.

| Name | Center | Size | Notes |
|---|---|---|---|
| SC_W_PileN | (−40, 1.5, 11) | (10, 3, 8) | scrap heap. 2 m foot path stays open behind it |
| SC_W_CranePlatform | (−40, 1.5, −10) | (4, 3, 4) | lever platform, top **y = 3.0** |
| SC_W_CraneMast | (−40, 7, −11.5) | (1, 8, 1) |  |
| SC_W_CraneBoom | (−40, 11.3, −5.5) | (0.8, 0.6, 13) | magnet hangs at (−40, 10.5, 0) |
| SC_W_PileS | (−43.5, 1.5, −9.5) | (3, 3, 5) |  |
| SC_W_Wreck_1 | (−52, 0.75, −5.5) | (4, 1.5, 2) |  |
| SC_W_Wreck_2 | (−28, 0.75, 4.5) | (4, 1.5, 2) |  |
| SC_W_Wreck_3 | (−26, 0.75, −7) | (4, 1.5, 2) |  |

### 6.4 Ridge and Dune Sea (south)

| Name | Center | Size | Notes |
|---|---|---|---|
| RG_W_1 | (−46, 2.5, −19.5) | (16, 5, 3) |  |
| RG_W_2 | (−19, 2.5, −19.5) | (22, 5, 3) |  |
| DN_W_Up | (−36, 0.75, −36) | (6, 1.5, 16) | wedge. Low x = −39, crest x = −33. 14.0° |
| DN_W_Down | (−30, 0.75, −36) | (6, 1.5, 16) | wedge. Crest x = −33, low x = −27 |
| DN_W_Bone_1 | (−52.5, 0.6, −30) | (3, 1.2, 0.8) |  |
| DN_W_Bone_2 | (−14.5, 0.6, −28) | (3, 1.2, 0.8) |  |
| DN_W_Bone_3 | (−10.5, 0.6, −42) | (3, 1.2, 0.8) |  |

The ridge has an 8 m opening at x −38..−30, so vehicles can switch lanes behind the crane.

### 6.5 Ladders

| ID | Where | Blue mesh center | Mesh size | Trigger center / size | Bottom → top (Blue) | Climb time |
|---|---|---|---|---|---|---|
| L1 | ground → crane lever | (−41.2, 1.5, −12.1) | (1, 3, 0.2) | (−41.2, 2, −12.5) / (1.2, 4, 0.8) | (−41.2, 0, −12.8) → (−41.2, 3, −11.3) | 0.9 s |
| L2 | road → Skull top | (−10.1, 5, −3) | (0.2, 10, 1) | (−10.5, 5.5, −3) / (0.8, 11, 1.2) | (−10.8, 0, −3) → (−9, 10, −3) | 2.9 s |

Ladder rules are the same as Ruined Town section 7.

## 7. Center: the Skull and the mortar

### 7.1 Geometry

| Name | Center | Size | Notes |
|---|---|---|---|
| SK_W_Main | (−7.5, 5, 0) | (5, 10, 20) | top **y = 10.0** |
| SK_W_InnerN | (−4, 5, 5.75) | (2, 10, 8.5) | tunnel wall |
| SK_W_InnerS | (−4, 5, −5.75) | (2, 10, 8.5) | tunnel wall |
| SK_W_NicheLintel | (−4, 6.3, 0) | (2, 7.4, 3) | leaves a niche 2 m deep, 3 m wide, 2.6 m high |
| SK_C_TunnelRoof | (0, 7.75, 0) | (6, 4.5, 20) | train tunnel is 6 m wide, 5.5 m high |
| SK_W_HornN | (−7.5, 10.6, 6.5) | (1, 1.2, 3) | cover on the skull |
| SK_W_HornS | (−7.5, 10.6, −6.5) | (1, 1.2, 3) |  |
| SK_C_Plinth | (0, 11, 0) | (5, 2, 5) | top **y = 12.0**. Raised so the operator can be shot from below |
| SK_W_PlinthRamp | (−5, 11, 0) | (5, 2, 2.5) | wedge. Low edge x = −7.5, high edge x = −2.5. 21.8° |
| SK_C_MortarMount | (0, 12.6, 0) | (1.2, 1.2, 1.2) | mortar |

- The train tunnel runs through the jaws (x −3..3, height 5.5 m). The two **niches** are the only safe spots inside it: stand in one and the train passes 1 m from your face.
- **Vehicles can't get up here** (worm throws them 6.4 m, the Skull is 10 m), so you must leave your buggy to use the mortar.
- Operator visibility, checked by line of sight: visible from Scrap Road at 40 m or more, from the highway deck, and from the dunes at z ≤ −36. Close to the Skull you can't see them, so you have to climb or ride the worm.

### 7.2 Mortar (existing `NetworkMortar`, new asset `MortarSettings_DesertRally`)
**Reload 3.5 s, min range 16 m, max range 46 m, splash 4.5 m, flight 2.0 s.** Hits land 16–46 m out, splash reaches 11.5–50.5 m. At 18 m/s a buggy travels 36 m during the flight, so you have to lead it. `overheadCameraHeight` ≈ 44 for the bigger ring.

| Point | Coords (x, z) | Dist | Result |
|---|---|---|---|
| Skull base / N fork crossing | (−3, 13.5) | 13.8 | splash only |
| Worm hole 3 | (−18, 0) | 18.0 | ⚠ can be hit |
| Rocket pad | (−14, −14) | 19.8 | ⚠ can be hit (intended risk) |
| Highway lip | (−5.75, 30) | 30.5 | ⚠ can be hit |
| Rifle pad (ribcage) | (−27, 21.5) | 34.5 | ✅ under the roof |
| Magnet zone | (−40, 0) | 40.0 | ⚠ can be hit. **A lifted buggy is an easy target** |
| Worm hole 2 | (−22, −38) | 43.9 | ⚠ can be hit |
| Dune crest / oil pad | (−33, −36) | 48.8 | splash only |
| Mines pad | (−52, 2) | 52.0 | ✅ out of reach |
| Base main gate | (−60, 0) | 60.0 | ✅ out of reach |
| Vehicle bays | (−67, ±10) | 67.7 | ✅ out of reach |
| Flag / spawns | (−76, 0) / (−84, 0) | 76 / 84 | ✅ out of reach |

### 7.3 Other sightlines

| From → to | Dist | Result |
|---|---|---|
| Main gate → enemy main gate | 120 | ✅ blocked by the Skull |
| Skull top → flag pedestal | 67.2 | Pistol/MG (60 m) can't reach. Rifle (75 m) can, with 1.5° spread. Acceptable |
| Skull top → spawns | 75.2 | ✅ blocked by the shed screen |
| Highway deck end → spawns (all 5, feet to head) | ~53 | ✅ blocked by the shed screen |

## 8. Dynamic hazards

**One rule makes all of this cheap and fair online:** the Master Client only stores a start tick (`MapClock`, section 13). Every client works out where the train and worm are from that tick, and **each owner checks hazards against their own player or vehicle**. Nothing is streamed, and what you see is what hits you.

`t` = seconds since the round started.

### 8.1 The train (`TrainSettings`)

| Value | Number |
|---|---|
| Size (W × H × L) | 4 × 4 × 48 m, on x −2..2 |
| Speed / period / first pass | 16 m/s / 40 s / t = 25 s |
| Direction | alternates: south → north, then north → south |
| Warning | 4 s of bells and flashing lights at every crossing before the nose enters the map |
| Damage | 200 to players (dead), 9999 to vehicles |

Nose reaches a crossing at `(z + 50) / 16` s after entering (northbound). Each crossing is **blocked for 3.0 s**, and the train is gone 9.25 s after entering. A 6-minute match has 9 passes.

| Crossing | z | Nose arrives (northbound / southbound) |
|---|---|---|
| Dune Sea | −34 | 1.0 / 5.3 s |
| S fork | −14 | 2.3 / 4.0 s |
| Skull niche | 0 | 3.1 / 3.1 s |
| N fork | 13.5 | 4.0 / 2.3 s |
| Ribcage | 21.5 | 4.5 / 1.8 s |
| Under the jump | 30 | 5.0 / 1.3 s |

Time inside the danger strip: carrier on foot 5 m = **1.1 s**. Buggy with the flag 7.4 m = **0.55 s**.

### 8.2 The worm (`WormSettings`)
Three hole pairs. **Both sides breach at the same moment**, so it's always fair.

| Hole | Blue / Orange | What it's for |
|---|---|---|
| WORM_1 | (∓44, 0, −34) | Punishes camping the dune entrance |
| WORM_2 | (∓22, 0, −38) | Launch from the dunes toward the tracks |
| WORM_3 | (∓18, 0, 0) | **The Skull launch** |

- Order: 1 → 2 → 3 → repeat. First breach t = 15 s, then every **12 s**. Each hole breaches every 36 s.
- Warning: **2.5 s**. The sand bulge travels from the last hole to the next one, then the ground shakes.
- Radius **4 m**, active for 0.3 s, and it only hits feet or wheels at y ≤ 0.5. So **a well-timed jump dodges it** (feet stay above 0.5 m for 0.72 s). 35 damage to players, 100 to vehicles, plus a straight-up launch (you keep your air control).

| Launch | Up speed | Height | Air time | Check |
|---|---|---|---|---|
| Player | 21 m/s | 11.0 m | 2.1 s | Passes y 10 on the way down at 1.37 s: walking covers 8.2 m, sprinting 12.3 m. The Skull edge is 8 m from the center of WORM_3 ✅ |
| Vehicle | 16 m/s | 6.4 m | 1.6 s | Can't reach the Skull (10 m) or clear the 12 m walls ✅ |

Wall check: the highest possible launch is 0.5 + 11.0 = 11.5 m, under the 12 m walls ✅.

### 8.3 The magnet (`MagnetSettings`)
Pull zone: circle at **(∓40, 0, 0), radius 4 m**, painted on the road. The road is 14 m wide here, so a careful driver has a 3 m lane on each side (buggy = 2.2 m). Lever at (∓40, 3, −8.5), use radius 2 m, on foot only.

1. Pull the lever → 0.6 s hum, the ring turns red.
2. The nearest buggy in the zone with an **enemy inside, or nobody inside**, is lifted to y 7 in 0.5 s. Buggies with your own team inside are ignored, so there's no griefing.
3. It hangs for **2.5 s**. The gunner can still shoot and both players can bail out.
4. It drops (0.84 s fall) for **150 damage**.
5. Cooldown **15 s**. The same buggy can't be grabbed again for 10 s.

Either team can use either crane. A lifted buggy's roof is at y 9.4 and the magnet hangs at 10.5, so nothing clips.

## 9. Vehicles, gadgets and foot counterplay

### 9.1 Buggy rules
- 2 seats: **driver + gunner**. Any team can take an **empty** buggy, including from the enemy's bays.
- HP **400**. Destroyed = **the flag drops**, both players are thrown out (6 m/s up) with 40 damage. The buggy comes back at its bay after 20 s. An empty buggy left away from its bay returns after 25 s.
- **Flag carrier:** can drive or ride, and the buggy slows to 13.5 m/s. In the gunner seat the carrier uses the basic pistol, not the MG (locked carrier rule).
- The gunner can be hit. The driver is protected by the cage, so shots at them damage the buggy.
- Exit: 1.8 m to the side, with a capsule check. If both sides are blocked, exit on top.

### 9.2 Weapons against a buggy (400 HP)

| Source | Damage to buggy | To destroy it | Damage to players |
|---|---|---|---|
| Mounted MG | 10 × 12/s, 60 m, overheats after 4 s | 3.3 s | 10 |
| Pistol / rifle / shotgun | ×0.5 (`smallArmsMultiplier`) | pistol 8 s | normal |
| Rockets (gunner, 2 per pad) | 200 direct, 3.5 m splash, 40 m/s | 2 hits | 80 max |
| Mine (driver, 2 per pad) | 250, 2.5 m trigger, arms in 1 s, lasts 45 s | 2 mines | 90 |
| Magnet drop / worm | 150 / 100 | — | — / 35 |
| Oil slick (driver, 1 per pad) | none: 3 m radius, 1.2 s spin-out, lasts 12 s | — | Players slide (no sudden turns), no damage |
| Train | 9999 | instant | 200 |

Friendly fire is **off** for all of it, including mines, oil and roadkill. Your own rocket or mine still hurts you at ×0.5, like the grenade.

### 9.3 Roadkill and the Matador
- A buggy going **≥ 9 m/s** that hits an enemy's body does **100 damage**. Teammates are passed through.
- Only the body (0–1.5 m) counts, not the gunner. A player's feet stay above 1.5 m for **0.35 s** during a jump. The buggy needs 4.4 m to pass:

| Buggy speed | Time to pass | Margin |
|---|---|---|
| 26 (boosted) | 0.17 s | 0.18 s |
| 18 | 0.24 s | 0.10 s |
| 13.5 (with flag) | 0.33 s | 0.02 s: easier to sidestep |

### 9.4 Pads (mirrored)

| Pad | Blue | Orange | Notes |
|---|---|---|---|
| GP_Rockets | (−14, 0.05, −14) | (14, 0.05, −14) | drive-through, S fork, in mortar range |
| GP_Mines | (−52, 0.05, 2) | (52, 0.05, 2) | drive-through, safe, near home |
| GP_Oil | (−33, 1.55, −36) | (33, 1.55, −36) | drive-through, on the dune crest |
| PK_Rifle | (−27, 0.05, 21.5) | (27, 0.05, 21.5) | foot only, middle of the ribcage |
| PK_Shotgun | (−4, 0.05, 0) | (4, 0.05, 0) | **in the train tunnel niche.** Humans only, bots skip it |

Gadget pads: radius 2 m, respawn 20 s, one gadget slot per buggy (a new one replaces the old). Foot pads use the existing `PickupSettings`.

## 10. NavMesh and bots

**Surface:** one `NavMeshSurface` on `Map_DesertRally`, Physics Colliders, agent 0.5 / 2.0 / 0.3 / 45° (same as Ruined Town).

- **Walkable:** ground, pedestals, ramps, highway, crane platforms, Skull top + plinth, dunes.
- **Not walkable:** all other boxes, and a `NavMeshModifierVolume` over the track: center (0, 3, 0), size (7, 6, 100). Bots cross the track **only through links**.

| ID | Start | End | Width | Bidirectional | Area |
|---|---|---|---|---|---|
| LINK_L1 | (−41.2, 0, −12.8) | (−41.2, 3, −11.3) | 0.8 | yes | Ladder |
| LINK_L2 | (−10.8, 0, −3) | (−9, 10, −3) | 0.8 | yes | Ladder |
| DROP_1 Skull to road | (−9.3, 10, 3.5) | (−11.6, 0, 3.5) | 1.0 | **no** | Walkable |
| DROP_2 crane to road | (−38.7, 3, −9) | (−36.8, 0, −9) | 1.0 | no | Walkable |

**Track crossings** (single, not mirrored, bidirectional, area Walkable, width 2, 9 m long):

| ID | Start | End |
|---|---|---|
| CROSS_N | (−4.5, 0, 13.5) | (4.5, 0, 13.5) |
| CROSS_RIB (width 1) | (−4.5, 0, 21.5) | (4.5, 0, 21.5) |
| CROSS_S | (−4.5, 0, −14) | (4.5, 0, −14) |
| CROSS_DUNE | (−4.5, 0, −34) | (4.5, 0, −34) |

**Train safety for bots:** `TrainCrossingLink` turns a link off from **2.5 s** before the nose arrives until 0.3 s after the tail leaves. A bot already on it needs 1.4 s (1.9 s with the flag), so it always gets across. Links are closed about 15% of the time.

The existing `BotMotor` already walks flat non-ladder links, so crossings need no motor change.

**Bot stages** (each one is playable by itself):

| Stage | Bots can | Code | Tier |
|---|---|---|---|
| A | Walk every lane, fight, capture, avoid the train. Take worm damage but aren't launched | links only | FAST |
| B | **Ride as gunner** when a human teammate is driving, and get out to grab or capture the flag | `BotGoal` for a free seat within 12 m, MG through `BotCombat` | STRONG |
| C | Drive: second NavMesh agent type `Buggy` (radius 1.6, step 0.5, slope 30°) over Scrap Road and dunes. No highway jump | `BotDriver` | STRONG |

A bot carrier on foot needs about 32 s for the trip home (Ruined Town: about 14 s). **Keep this map out of Quick Play until stage B works.** Private Rooms are fine from stage A. Bots never use the magnet, mortar or gadget pads in v1.

## 11. Routes (measured pedestal → pedestal)

| Route | Length | Carrier on foot | Buggy with flag* | Exposure | Best for |
|---|---|---|---|---|---|
| Scrap Road (N fork) | ≈ 156 m | ≈ 35 s | ≈ 12 s | very high: magnet, worm, mortar, train | the bold straight run |
| Ribcage | ≈ 178 m | ≈ 40 s | — (foot only) | low: roofed, buggy-proof | sneaking home alone |
| Highway | ≈ 184 m | can't cross the gap | ≈ 14 s | high: mortar, and the jump itself | stunt escapes |
| Dune Sea | ≈ 188 m | ≈ 42 s | ≈ 14 s | medium: worms, no cover | outrunning everyone |

*Driving time at 13.5 m/s. Add about 3 s for getting in, out and up to speed.

Core tension: **buggies are 3× faster, but you must leave them to grab the flag, capture, or use the mortar.** Every flag run therefore has two moments on foot where one defender can stop it.

## 12. Tuning knobs (ScriptableObjects in `Assets/_Project/Settings/`)

| Asset | Fields (starting values) |
|---|---|
| `VehicleSettings` | maxSpeed 18, flagSpeedMultiplier 0.75, acceleration 12, brake 24, reverseSpeed 7, turnRate 110, boostSpeed 26, flagBoostSpeed 22, boostSeconds 1.2, gravity −20, maxStep 0.5, maxSlope 30, maxHealth 400, smallArmsMultiplier 0.5, ejectUpSpeed 6, ejectDamage 40, respawnSeconds 20, abandonedReturnSeconds 25, enterRadius 2.5, exitOffset 1.8, roadkillMinSpeed 9, roadkillDamage 100, roadkillHeight 1.5 |
| `WeaponSettings_VehicleMG` | damage 10, fireRate 12, maxRange 60, spread 1.5, overheatSeconds 4, cooldownSeconds 2.5 |
| `GadgetSettings` | padRadius 2, padRespawnSeconds 20, rocketCount 2, rocketSpeed 40, rocketVehicleDamage 200, rocketPlayerDamage 80, rocketSplash 3.5, mineCount 2, mineVehicleDamage 250, minePlayerDamage 90, mineTriggerRadius 2.5, mineArmSeconds 1, mineLifeSeconds 45, oilCount 1, oilRadius 3, oilSpinSeconds 1.2, oilLifeSeconds 12, selfDamageMultiplier 0.5 |
| `TrainSettings` | speed 16, length 48, width 4, height 4, period 40, firstPass 25, warningSeconds 4, playerDamage 200, vehicleDamage 9999, botLinkCloseLead 2.5, botLinkOpenDelay 0.3 |
| `WormSettings` | firstBreach 15, interval 12, warningSeconds 2.5, radius 4, activeSeconds 0.3, maxTriggerHeight 0.5, playerLaunchSpeed 21, vehicleLaunchSpeed 16, playerDamage 35, vehicleDamage 100 |
| `MagnetSettings` | zoneRadius 4, windupSeconds 0.6, liftSeconds 0.5, liftHeight 7, holdSeconds 2.5, dropDamage 150, cooldownSeconds 15, regrabImmunitySeconds 10, leverRadius 2, ownerRangeTolerance 1.5 |
| `MortarSettings_DesertRally` | copy of `MortarSettings` with reloadSeconds 3.5, minRange 16, maxRange 46, splashRadius 4.5, flightDuration 2, overheadCameraHeight 44 |

Positions (worm holes, pads, bays, crane zones) are scene markers, not knobs.

## 13. Netcode (Fusion 2 Shared Mode)

| System | Owner | Synced data | How |
|---|---|---|---|
| `MapClock` | Master Client | 1 start tick, reset every round | `t = (Runner.Tick − StartTick) × Runner.DeltaTime`. Survives the host leaving |
| Train, worm | nobody (calculated) | none | Each owner tests its own player/buggy in `FixedUpdateNetwork` and applies damage or launch to itself |
| Buggy | **driver**. Master Client while empty | position, HP, driver id, gunner id, gadget | See below |
| MG, rockets | the gunner's client reports hits | RPC | The buggy's owner or the victim's owner validates, as with guns today |
| Magnet | Master Client | state, tick, grabbed buggy id | The buggy's owner sees its id, checks the distance, and moves **itself** |
| Mines, oil, pads | Master Client | position, team, armed tick | Victim's owner reports the touch, Master removes the mine |
| Flag drop on wreck | Master Client | — | `NetworkFlag.TickCarried` also drops when the carrier's buggy is destroyed |

**Buggy ownership:**
1. The prefab has *Allow State Authority Override* **on**, *Destroy When State Authority Leaves* **off**, and *Is Master Client Object* **off**.
2. Entering: RPC to the current owner. The first request gets the seat, then the new driver calls `RequestStateAuthority()`.
3. Leaving, dying or disconnecting: the Master Client sees an empty driver seat or an orphaned buggy and calls `RequestStateAuthority()`.
4. The buggy is an **arcade controller** (box cast + ground snap), not a Rigidbody. That keeps the jump math in section 2.3 exact and needs no physics add-on.
5. Seated players turn off their `CharacterController` and follow the seat. The flag already follows the carrier's transform, so it rides along.

**Prove these two things first, before building on them:** (a) two clients agree on train position within 1 m, (b) a buggy survives its driver closing the game.

## 14. Build instructions

1. **Editor script:** `Assets/_Project/Scripts/Editor/DesertRallyBlockoutBuilder.cs`, menu `Flag Bandits/Build Desert Rally Blockout`. Same approach as `RuinedTownBlockoutBuilder`: data table, mirrored in code, re-runnable.
2. **Scene:** `Assets/_Project/Scenes/Map_DesertRally.unity`. Add it to `RoomSettings.availableMapScenes` and `availableMapLabels` ("Desert Rally").
3. **Hierarchy:** the Ruined Town groups (`Walkable`, `Blockers`, `Cover`, `Ladders`, `Pickups`, `Bases`, `Mortar`, `NavLinks`) plus `VehicleBlockers`, `VehicleBays`, `Hazards` (Train, Worm holes, Magnets) and `BoostPads`.
4. **Colliders:** BoxCollider on every box. MeshCollider only on wedges. The train and worm have **no** physics colliders, their hits are calculated.
5. **Static:** everything except `Hazards`, `Pickups` and vehicles.

### Build order (stop at any line and the map still works)

| Step | Work | Tier |
|---|---|---|
| 1 | Greybox, bases, NavMesh, bots stage A | FAST |
| 2 | `MapClock` + train + crossing links | STRONG |
| 3 | Buggy: drive, seats, ownership, HP, flag drop | STRONG |
| 4 | Boost pads, highway jump, mounted MG, roadkill | STRONG |
| 5 | Mortar asset, bots stage B | STRONG |
| 6 | Worm | FAST |
| 7 | Rockets, mines, oil | FAST |
| 8 | Magnet | STRONG |

### Code changes in existing files
- `PlayerMovement`: `Launch(float upSpeed)` for worm and ejection, and a seated state.
- `NetworkFlag`: drop when the carrier's buggy is destroyed.
- `NetworkHealth.ResolveAttackerName`: hazards need their own label. Today a hazard death would show as "Self".
- `NetworkMortar`: damage buggies as well as players.
- UI: speed/HP/gadget widget and mobile driving controls. **These need a UI_DESIGN.md addition first.**

### Acceptance checklist
- [ ] 0 console errors with 2 MPPM players and 4 buggies.
- [ ] Boosted buggies clear the gap 10 out of 10 times, with and without the flag. Unboosted ones never do.
- [ ] Buggies can't enter the ribcage, climb the Skull, or touch a pedestal.
- [ ] Both clients see the train at the same crossing within 1 m.
- [ ] The niche is safe during a train pass. The rest of the tunnel isn't.
- [ ] Sprinting out of WORM_3 lands a player on the Skull.
- [ ] Flag drops on: train, magnet drop kill, mine, MG kill, driver disconnecting.
- [ ] The driver closing the game leaves a usable buggy.
- [ ] 10 train passes with 6 bots: no bot dies on a crossing.
- [ ] Nobody can get stuck (behind scrap heaps, under the kicker, in the track cut).
- [ ] Under 150 draw calls on the busiest view.

## 15. Performance (low-end Android)

- 144 static boxes from 76 table rows, 8 blockout materials + 1 sand. Estimate, to be checked with the Frame Debugger:

| Item | Draw calls (estimate) |
|---|---|
| Environment (static batching) | 20–30 |
| 4 buggies (body + instanced wheels) | 8–12 |
| 10 players + weapons | 20–30 |
| Train (instanced wagons), worm, 2 magnets | 6–10 |
| Pads, flags, VFX | 15–20 |
| UI | 15–20 |
| **Total** | **≈ 85–120 of 150** |

- No real-time shadows. Blob shadow quads under buggies and in-air players (they also help judge landings).
- Worm sand burst: one pooled particle system per side, 60 particles max.
- The Skull and the 12 m cliffs are strong occluders. Bake occlusion for this map.
- Final art keeps these footprints and the greybox colliders.

## 16. Open Questions (Rishi to approve before building)

| # | Question | My recommendation |
|---|---|---|
| 1 | AGENTS.md lists only vehicle weapons for this map. Are rifle and shotgun pads for players on foot OK? | Yes. Without them, players on foot only have a pistol against buggies |
| 2 | Can the flag carrier **drive**, or only ride? | Allow driving. Otherwise 1v1 and 2v2 can't use buggies for captures |
| 3 | When a buggy is destroyed, do its players die or get thrown out? | Thrown out with 40 damage. More second chances, more clips |
| 4 | Can either team steal empty buggies? | Yes |
| 5 | Is 100 roadkill damage (instant kill at 100 HP) OK? | Yes to start, because the jump dodge exists. Drop it to 60 if new players hate it |
| 6 | Build all three hazards, or cut one? | Build train first, then worm. The magnet is last and is the one to cut |
| 7 | Bots can't use buggies until stage B. Keep the map Private Room only until then? | Yes |
| 8 | Optional extra, not in this spec: shooting an oil slick sets it on fire for 4 s | Decide after the first playtest |
