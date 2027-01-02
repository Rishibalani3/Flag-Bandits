# Map 1 — Ruined Town (spec v2, build-ready, by Claude)

> Phase 4b builds this spec **exactly**. If any number looks wrong or two
> objects overlap in a bad way, write it under PROGRESS.md → "Open Questions"
> and ask Rishi. Don't improvise.
>
> **Team size (Rishi, 2027-01-02):** at most 5v5 on this map, also in Private Rooms.
>
> **Flag carriers may hold big guns (Rishi, 2027-01-02):** then they walk at 3.7 to 3.8 m/s, not 4.5. The route times in
> section 11 and the carrier jump in section 2 count for pistol and knife only.

## 0. Changes from v1

| # | Change | Why |
|---|---|---|
| 1 | All geometry now has exact coordinates (sections 4–10) | Phase 4b needs zero guesswork |
| 2 | Route table now uses **measured** lengths (section 11). The street is the shortest carrier route. The rooftop lane is the high-ground / flank lane, not the fastest carrier route | The center lane is always shortest in a 3-lane mirror map. The old "rooftops fastest" claim can't hold for a slowed carrier who has to climb a ladder |
| 3 | Mortar gets a **max range of 27 m** and a **splash radius of 3.5 m** (v1 only had a min range) | Keeps flags and spawns out of mortar reach (section 8.3) |
| 4 | Ladders get exact rules: climb 3.5 m/s, ×0.75 for the carrier, no shooting while climbing | A ladder system doesn't exist yet. These rules define it |
| 5 | 5 spawn points per team (supports 3v3 to 5v5) | The current code has 1 spawn point per base |

---

## 1. Conventions (read first)

- Units are meters. **+Y is up. Center of the map = (0,0,0).** The ground top is at y = 0.
- **Blue (Team A) = West (−X). Red (Team B) = East (+X).** North = +Z (rooftop lane). South = −Z (alleys).
- **Mirror rule:** every `_W` (Blue/West) object has an `_E` (Red/East) twin at **(−x, y, z)**.
  For rotations: **rotY → −rotY** and **rotZ → −rotZ**. Ramps and wedges flip their high edge to match.
  Objects named `C_` (center) are single and already symmetric.
- Boxes are written as **Center (x, y, z)** + **Size (x, y, z)**, with world-axis-aligned edges unless a rotation is given.
  For a box standing on the ground, center y = height / 2.
- Ranges like "x −28..−21" are the box's edges, given so you can check them.
- Player pivot = capsule center (CharacterController center 0, height 2), so **spawn y = 1.1** (ground + 1 + 0.1 margin).

## 2. Player metrics → geometry rules

Taken from `PlayerSettings.asset`, `CTFSettings.asset`, and `Player.prefab`:

| Value | Number | Map rule it creates |
|---|---|---|
| Walk / Sprint / Carrier speed | 6 / 9 / 4.5 m/s (the carrier can't sprint) | Route times in section 11 |
| Jump height (gravity −20) | 1.8 m, 0.85 s in the air on flat ground | **≤ 1.2 m = vaultable cover. ≥ 2.2 m = can't be jumped (walls).** Nothing walkable goes between 1.3 and 2.1 m except where stated |
| Flat jump distance | walk 5.1 m, sprint 7.6 m, carrier 3.8 m | Plank gaps of 2–3 m can be jumped by everyone, but the carrier has little margin, so the planks stay |
| Capsule | radius 0.5, height 2 | Narrowest walkable path: **1.6 m** (planks). Door openings: 2.4 m |
| Step offset / slope limit | 0.3 m / 45° | Ramps ≤ 22°. Planks ≤ 18.5°. Steps ≤ 0.25 m |
| Flag pickup / return radius | 1.8 m (horizontal), height diff ≤ 2.5 | Pedestal top is 5×5: you have to be **on** the platform to grab the flag |
| Flag capture radius | 2.2 m (horizontal) | The nearest ground spot is 3.0 m from the anchor (2.5 half-width + 0.5 radius), so you have to **stand on the platform** to capture |
| Pistol range | 60 m | Tower ↔ any rooftop ≤ 40 m, so rooftop counter-sniping works |
| fallResetY | −10 | There are no pits. Every gap you can fall into opens onto walkable ground |

## 3. Top view (schematic, not to scale)

```
 z=+25 ═══════════════════════ PERIMETER WALL (10 m) ════════════════════════
 z=+18 ████████████████ ENV_Backdrop_N (9 m, unreachable) ████████████████████
       [LOOKOUT 4.5 ][N1 4.5][gap][N2 5.5][s][ TOWN HALL 5.0 ][s][N2][gap][N1][LOOKOUT]
 z=+11 [  (L1 ▼)    ][      ]P2  [      ]P3[     L3▼         ]P3[  ]P2  [  ][  (L1▼) ]
 z=+6  |BLUE BASE   | L2▼ ......  MAIN STREET ...... SQUARE ...... MAIN STREET | RED  |
 z=0   |  ▣spawns ◆flag  ⇢front   car  rubble   car  [TOWER]  car rubble car front⇠  ◆ ▣|
 z=−6  |            | [SHOP1] |X| [SHOP2]  ¦ square ¦  [SHOP2] |X| [SHOP1]  |      |
 z=−11 |__side_gap__|                       ¦_pillars_¦                       |__gap_|
 z=−14   ALLEY YARD   ══D1══ CORRIDOR (roofed) ══D2══ MARKET HALL ══D2══ CORRIDOR ══D1══  YARD
 z=−18 ████████████████ ENV_BackRow_S (6 m, unreachable) █████████████████████████
 z=−25 ═══════════════════════ PERIMETER WALL ═══════════════════════════════
       x=−40      −28   −21 −18 −12   −10          0          +10  +12 +18 +21  +28     +40
```
`|X|` = open cross-alley. `D1/D2` = lockable doors. `s` = 2 m slot under plank P3 (it opens onto the square).

## 4. Global geometry

| Name | Center | Size | Notes |
|---|---|---|---|
| ENV_Ground | (0, −0.25, 0) | (82, 0.5, 52) | top y = 0 |
| ENV_Wall_N | (0, 5, 25.25) | (81, 10, 0.5) | perimeter, 10 m (highest reachable point = 9.8 m) |
| ENV_Wall_S | (0, 5, −25.25) | (81, 10, 0.5) | |
| ENV_Wall_W | (−40.25, 5, 0) | (0.5, 10, 51) | |
| ENV_Wall_E | (40.25, 5, 0) | (0.5, 10, 51) | |
| ENV_Backdrop_N | (0, 4.5, 21.5) | (80, 9, 7) | z 18..25, ruined facades, unreachable (max roof 5.5 + jump 1.8 = 7.3 < 9) |
| ENV_BackRow_S | (0, 3, −21.5) | (56, 6, 7) | x −28..28, z −25..−18, unreachable |

Arena bounds: x −40..40, z −25..25 (80 × 50).

## 5. Bases (Blue shown. Red = mirror)

Courtyard footprint: **x −40..−28, z −11..11** (12 × 22). The north side is the Lookout building's south face (z = 11). Walls are **3 m** (can't be jumped).

| Name | Center | Size | Notes |
|---|---|---|---|
| B_W_WallE_N | (−28.25, 1.5, 6.75) | (0.5, 3, 8.5) | east wall, z 2.5..11 |
| B_W_WallE_S | (−28.25, 1.5, −6.75) | (0.5, 3, 8.5) | east wall, z −11..−2.5 |
| *(gap)* | x −28.25, z −2.5..2.5 | 5 m wide | **Front entrance** (onto the street) |
| B_W_WallS_W | (−37.75, 1.5, −11.25) | (4.5, 3, 0.5) | south wall, x −40..−35.5 |
| B_W_WallS_E | (−30.25, 1.5, −11.25) | (4.5, 3, 0.5) | south wall, x −32.5..−28 |
| *(gap)* | z −11.25, x −35.5..−32.5 | 3 m wide | **Side entrance** (onto the alley yard) |
| B_W_Pedestal | (−34, 0.5, 0) | (5, 1, 5) | top **y = 1.0**, x −36.5..−31.5 |
| B_W_RampE | bounds (−30.25, 0.5, 0) | (2.5, 1, 2.5) | wedge. High edge at x = −31.5 (y 1), low edge at x = −29 (y 0). 21.8° |
| B_W_RampS | bounds (−34, 0.5, −3.75) | (2.5, 1, 2.5) | wedge. High edge at z = −2.5, low edge at z = −5. Lines up with the side entrance |
| B_W_Cover_N | (−30.5, 0.6, 6) | (0.6, 1.2, 3) | defender half-cover facing the front entrance |
| B_W_Cover_S | (−30.5, 0.6, −6) | (0.6, 1.2, 3) | |
| B_W_FloorTint | (−34, 0.005, 0) | (11.5, 0.01, 21.5) | team-color quad, **no collider** |

**TeamBaseZone hierarchy (per base):**
- `Base_TeamA` at (−34, 0, 0), with `TeamBaseZone`, team = TeamA
  - `FlagPedestal` at world **(−34, 1.0, 0)**. This is the flag anchor and the capture point.
  - `SpawnPoint_A_0..4` (see below)
- `Base_TeamB` at (34, 0, 0), team = TeamB, `FlagPedestal` at (34, 1.0, 0).

**Spawns:** these sit 2 m behind the pedestal, 2.5 m apart. Use them in index order: a 3v3 uses 0–2, a 5v5 uses 0–4.

| Index | Blue (yaw 90) | Red (yaw −90) |
|---|---|---|
| 0 | (−38.5, 1.1, 0) | (38.5, 1.1, 0) |
| 1 | (−38.5, 1.1, 2.5) | (38.5, 1.1, 2.5) |
| 2 | (−38.5, 1.1, −2.5) | (38.5, 1.1, −2.5) |
| 3 | (−38.5, 1.1, 5) | (38.5, 1.1, 5) |
| 4 | (−38.5, 1.1, −5) | (38.5, 1.1, −5) |

## 6. Lanes (Blue half shown. Red = mirror)

### 6.1 Rooftop lane (north)
Route: base ladder L1 → Lookout/N1 roof (4.5) → plank P2 → N2 roof (5.5, rifle perch) → plank P3 → Town Hall roof (5.0, shared center) → mirror.

| Name | Center | Size | Roof y | Notes |
|---|---|---|---|---|
| R_W_Lookout | (−34, 2.25, 14.5) | (12, 4.5, 7) | 4.5 | x −40..−28, z 11..18. Its south face is the base's north edge |
| R_W_N1 | (−24.5, 2.25, 12) | (7, 4.5, 12) | 4.5 | x −28..−21, z 6..18. Flush with the Lookout = one continuous roof |
| *(gap alley)* | x −21..−18, z 6..18 | — | — | open to the street at z = 6, dead end at the backdrop. Anyone who falls in can walk out |
| R_W_N2 | (−15, 2.75, 12) | (6, 5.5, 12) | 5.5 | x −18..−12 |
| C_TownHall | (0, 2.5, 13.5) | (20, 5, 9) | 5.0 | x −10..10, z 9..18 |
| P_W2 (plank) | (−19.5, 4.9, 12) | (3.8, 0.2, **1.6**) | 4.5→5.5 | **rotZ +18.4°** (Red −18.4°). Overlaps 0.3 m onto each roof |
| P_W3 (plank) | (−11, 5.15, 12) | (2.7, 0.2, 2.0) | 5.5→5.0 | **rotZ −14.0°** (Red +14.0°). The slot underneath opens onto the square |

Roof cover (center y = roof y + half height):

| Name | Center | Size | Notes |
|---|---|---|---|
| RC_W_Tank | (−37, 5.5, 15) | (2, 2, 2) | full cover on the Lookout |
| RC_W_Hut | (−25.5, 5.6, 14) | (2.5, 2.2, 2.5) | stair hut on N1 |
| RC_W_Chimney | (−15.5, 6.25, 15) | (1, 1.5, 1) | N2 |
| RC_W_Parapet | (−14, 5.8, 6.3) | (3, 0.6, 0.3) | low parapet at the N2 front edge, beside the rifle |
| RC_W_Skylight | (−5, 5.4, 14) | (2, 0.8, 2) | Town Hall roof (Red twin at x = +5) |

No continuous parapets on the roof edges. You can drop down from any edge (no fall damage).

### 6.2 Main street (center), x −28..−12, z −6..6

| Name | Center | Size | Notes |
|---|---|---|---|
| ST_W_Car1 | (−25, 0.75, 3.2) | (4.2, 1.5, 1.9) | cover outside the front entrance |
| ST_W_Car2 | (−17, 0.75, −3.2) | (4.2, 1.5, 1.9) | |
| ST_W_Rubble | (−21, 0.5, 0) | (1, 1, 3) | half cover, vaultable |

### 6.3 Market alleys (south)
Route: base side entrance → alley yard → door D1 → roofed corridor (z −18..−14, 4 m wide) → door D2 → Market Hall (shared center) → mirror. The open cross-alley X lets you bail out to the street between the doors.

| Name | Center | Size | Notes |
|---|---|---|---|
| AL_W_Shop1 | (−24.75, 2.25, −10) | (6.5, 4.5, 8) | x −28..−21.5, z −14..−6, unreachable roof |
| *(cross-alley X_W)* | x −21.5..−18.5, z −14..−6 | 3 m wide | open-air, connects the corridor to the street |
| AL_W_Shop2 | (−15.25, 2.25, −10) | (6.5, 4.5, 8) | x −18.5..−12 |
| AL_W_CorridorRoof | (−20, 4.1, −16) | (16, 0.2, 4) | bottom y 4.0. **Blocks mortar** |
| AL_W_Crate | (−23.5, 0.5, −17.2) | (1.2, 1, 1.2) | leaves a 2.8 m path |
| AL_W_DoorFrame1_A | (−26, 2, −17.6) | (0.4, 4, 0.8) | frame stub |
| AL_W_DoorFrame1_B | (−26, 2, −14.4) | (0.4, 4, 0.8) | frame stub |
| AL_W_DoorFrame1_Top | (−26, 3.3, −16) | (0.4, 1.4, 2.4) | lintel, y 2.6..4.0 |
| AL_W_DoorFrame2_A/B/Top | same as above with **x = −14** | | |
| YD_W_Cover | (−34, 0.6, −17) | (3, 1.2, 0.6) | alley yard (x −40..−28, z −25..−11, open-air) |
| YD_W_Crate | (−30.5, 0.75, −21.5) | (1.5, 1.5, 1.5) | |

### 6.4 Lockable doors (4)

| ID | Blue | Red | Panel size | Interact trigger |
|---|---|---|---|---|
| D1 (yard end) | (−26, 1.3, −16) | (26, 1.3, −16) | (0.15, 2.6, 2.4) | box (3, 2.6, 3.6) at the same center |
| D2 (hall end) | (−14, 1.3, −16) | (14, 1.3, −16) | (0.15, 2.6, 2.4) | same |

Behavior (from v1): either team can lock a door from either side. It stays **locked for 5 s**, then has a **10 s cooldown**. Locked = panel collider on + `NavMeshObstacle` (carve). Open = no collider. The door state is owned by the **Master Client**. Timings go in a settings ScriptableObject. **The door logic is built later (Phase 5/6).** Phase 4b only places the panels, left open: collider disabled, NavMeshObstacle added and disabled.

## 7. Ladders (8 total)

Mesh = a thin box against the wall. Trigger = a box in front of it, from the ground to the top + 1 m.

| ID | Where | Blue mesh center | Red mesh center | Mesh size | Bottom nav point (Blue) | Top nav point (Blue) | Top y |
|---|---|---|---|---|---|---|---|
| L1 | inside base → Lookout roof | (−37, 2.25, 10.9) | (37, 2.25, 10.9) | (1, 4.5, 0.2) | (−37, 0, 10.2) | (−37, 4.5, 11.8) | 4.5 |
| L2 | street → N1 roof | (−22, 2.25, 5.9) | (22, 2.25, 5.9) | (1, 4.5, 0.2) | (−22, 0, 5.2) | (−22, 4.5, 6.8) | 4.5 |
| L3 | square → Town Hall roof | (−6, 2.5, 8.9) | (6, 2.5, 8.9) | (1, 5, 0.2) | (−6, 0, 8.2) | (−6, 5, 9.8) | 5.0 |
| L4 | square → tower top | (−2.6, 4, 0) | (2.6, 4, 0) | (0.2, 8, 1) | (−3.3, 0, 0) | (−1.6, 8, 0) | 8.0 |

Ladder triggers (Blue; Red = mirror x): L1 (−37, 2.75, 10.5) size (1.2, 5.5, 0.8) · L2 (−22, 2.75, 5.5) size (1.2, 5.5, 0.8) · L3 (−6, 3, 8.5) size (1.2, 6, 0.8) · L4 (−3.0, 4.5, 0) size (0.8, 9, 1.2).

**Ladder rules:**
- Walk into the trigger facing the ladder to attach.
- W/S climb at `ladderClimbSpeed` = **3.5 m/s** (new PlayerSettings field). The flag carrier climbs ×0.75 (2.6 m/s).
- At the top you auto-step onto the roof. Jump detaches you. No shooting while attached.
- Climb times: 4.5 m ladder = 1.3 s (carrier 1.7 s). Tower = 2.3 s (carrier 3.0 s).
- Movement stays client-owned (it's normal CharacterController movement inside `FixedUpdateNetwork`).

## 8. Center: Square, Clock Tower, Market Hall

### 8.1 Square: x −12..12, z −9..9 (open-air)
| Name | Center | Size | Notes |
|---|---|---|---|
| SQ_W_LowWall | (−8, 0.5, 4) | (0.6, 1, 3) | mirror at x = +8 |
| SQ_W_Crate | (−8, 0.75, −5) | (1.5, 1.5, 1.5) | mirror at x = +8 |

### 8.2 Clock Tower
| Name | Center | Size | Notes |
|---|---|---|---|
| C_Tower | (0, 4, 0) | (5, 8, 5) | top = **platform y 8.0**. Can't be jumped onto from any roof (5.5 + 1.8 = 7.3) |
| C_Parapet_N | (0, 8.3, 2.35) | (5, 0.6, 0.3) | |
| C_Parapet_S | (0, 8.3, −2.35) | (5, 0.6, 0.3) | |
| C_Parapet_W_N | (−2.35, 8.3, 1.45) | (0.3, 0.6, 1.5) | z 0.7..2.2. Mirror E |
| C_Parapet_W_S | (−2.35, 8.3, −1.45) | (0.3, 0.6, 1.5) | z −2.2..−0.7. Mirror E |
| *(ladder gaps)* | x = ±2.35, z −0.7..0.7 | 1.4 m | where L4 West/East come out |
| C_MortarMount | (0, 8.6, 0) | (1.2, 1.2, 1.2) | placeholder only. The mortar is built in Phase 6 |
| C_ClockFace ×4 | on each tower face, y 6.5 | (2, 2, 0.1) | visual only, **no collider** (optional) |

The 0.6 m parapet only covers the operator's legs, so the operator stays exposed (v1 intent). Line-of-sight check: from the Lookout, N1, and N2 roofs to the tower top, every sightline passes over the lower roofs (they clear N2 by ≥ 1.3 m). Town Hall eaves don't block (the lines cross z < 9).

### 8.3 Mortar range check (horizontal distance from the tower center)
Mortar tuning (goes into the Phase 6 `MortarSettings` SO): **reload 3 s, min range 15 m, max range 27 m, splash radius 3.5 m.** Impacts can only land in the ring 15–27 m. Splash can reach 11.5–30.5 m.

| Point | Coords | Dist | Result |
|---|---|---|---|
| Square center → edge | (−12, 0) | 12.0 | ✅ safe (only splash bleeds in, within 0.5 m of the street mouths) |
| Square corner | (−12, 9) | 15.0 | edge of the impact ring. Corners can take splash (intended: the square's edges aren't fully safe) |
| Grenade pickup | (−13.5, −4.5) | 14.2 | ✅ safe |
| Rifle pickup (N2 roof) | (−13.5, 8) | 15.7 | ⚠ can be hit (intended risk) |
| Street middle | (−20, 0) | 20 | ⚠ can be hit |
| Shotgun (corridor) | (−16.5, −16) | 23.0 | ✅ under the roof, blocked |
| Base front entrance | (−28, 0) | 28 | splash only (27 + 3.5) |
| Pedestal edge / flag | (−31.5, 0) / (−34, 0) | 31.5 / 34 | ✅ out of reach |
| Spawns | (−38.5, ±5) | ≥ 38.5 | ✅ out of reach |
| Lookout roof / alley yard (nearest corner) | (−28, ±11) | 30.1 | ✅ out of reach |

So the mortar covers the street, N1/N2 roofs, and the base doorways. It can never hit the square's interior, the flags, the spawns, or the roofed alleys. ✔ This matches v1's counterplay.

### 8.4 Market Hall: x −12..12, z −18..−9 (roofed z −18..−10)
| Name | Center | Size | Notes |
|---|---|---|---|
| C_HallRoof | (0, 4.1, −14) | (24, 0.2, 8) | bottom y 4.0 |
| C_HallPillar ×4 | (x, 2, −10.3), x ∈ {−10.5, −3.5, 3.5, 10.5} | (0.6, 4, 0.6) | open front onto the square |
| C_HallStall_W | (−5, 0.5, −15) | (3, 1, 1.2) | mirror at x = +5 |
| C_HallStall_C | (0, 0.6, −14) | (1.5, 1.2, 1.5) | |

## 9. Weapon pickups (mirrored)

Pad = (1.2, 0.1, 1.2) box. Trigger = sphere with r = 1.0, at the pad + 1 m. Respawn: **20 s**. The Master Client owns all pickups. **Pickup logic is built in Phase 5.** Phase 4b only places the pads/markers.

| Pickup | Blue | Red | Notes |
|---|---|---|---|
| PK_Shotgun | (−16.5, 0.05, −16) | (16.5, 0.05, −16) | corridor, between cross-alley and D2 |
| PK_Rifle | (−13.5, 5.55, 8) | (13.5, 5.55, 8) | N2 roof front corner |
| PK_Grenades (x2) | (−13.5, 0.05, −4.5) | (13.5, 0.05, −4.5) | street mouth, by the square |
| Melee | — | — | everyone has it by default |

## 10. NavMesh

**Surface:** one `NavMeshSurface` on `Map_RuinedTown`. Collect Objects = Current Object Hierarchy. Use Geometry = **Physics Colliders**. Agent: radius **0.5**, height **2.0**, step **0.3**, max slope **45°** (matches the CharacterController). Default voxel size.

**Not walkable:** put a `NavMeshModifier` (Override Area → Not Walkable, applies to children) on the `Blockers/` and `Cover/` groups. That covers walls, backdrop, back row, shop rows, roof slabs, door frames, parapets, and every cover box.

**Walkable:** ground, base pedestals + ramps, Lookout/N1/N2/Town Hall roofs, planks, and the tower top.

**Custom area:** `Ladder` (cost 3).

**NavMeshLinks** (Blue listed. Red = same with x negated):

| ID | Start | End | Width | Bidirectional | Area |
|---|---|---|---|---|---|
| LINK_L1 | (−37, 0, 10.2) | (−37, 4.5, 11.8) | 0.8 | yes | Ladder |
| LINK_L2 | (−22, 0, 5.2) | (−22, 4.5, 6.8) | 0.8 | yes | Ladder |
| LINK_L3 | (−6, 0, 8.2) | (−6, 5, 9.8) | 0.8 | yes | Ladder |
| LINK_L4 | (−3.3, 0, 0) | (−1.6, 8, 0) | 0.8 | yes | Ladder |
| DROP_1 Lookout → courtyard | (−32, 4.5, 11.4) | (−32, 0, 9.6) | 1.0 | **no** | Walkable |
| DROP_2 N2 → street | (−16, 5.5, 6.4) | (−16, 0, 4.6) | 1.0 | no | Walkable |
| DROP_3 N2 → square | (−12.4, 5.5, 7.5) | (−10.8, 0, 7.5) | 1.0 | no | Walkable |
| DROP_4 Town Hall → square | (−3, 5, 9.4) | (−3, 0, 7.8) | 1.0 | no | Walkable |
| JUMP_P2 *(only if the bake breaks on the plank)* | (−21.6, 4.5, 12) | (−17.4, 5.5, 12) | 1.0 | yes | Walkable |
| JUMP_P3 *(only if needed)* | (−12.6, 5.5, 12) | (−9.4, 5, 12) | 1.0 | yes | Walkable |

Doors: `NavMeshObstacle` (box, carve, "carve only stationary") on each door panel, enabled only while the door is locked.

## 11. Routes (measured, flag carrier at 4.5 m/s)

| Route | Path length (pedestal → pedestal) | Carrier time | Exposure | Best for |
|---|---|---|---|---|
| Main street | ≈ 70 m | ≈ 16 s | high: open square, under the tower, mortar ring | team pushes, the fastest capture |
| Market alleys | ≈ 93 m (+ doors) | ≈ 21 s | low: roofed, mortar-proof, doors can stall you 5 s | shotguns, sneaky carries |
| Rooftops | ≈ 96 m + 2 ladders | ≈ 24 s | high to rifles/mortar, but **no ground crossfire**. Drop straight into your own courtyard at the end | rifles, flankers. An attacker can drop into the enemy base from the Lookout |

Core tension (updated): **street = short but deadly**, **alleys = safe but slow and blockable**, **rooftops = height + flanking, exposed to the tower**. If playtests show the rooftop lane is never used for carries, the Phase 9 fix is a zipline from the Town Hall to each Lookout. Don't build it now.

## 12. Phase 4b build instructions

1. **Install ProBuilder** (`com.unity.probuilder`). It isn't in the manifest yet. AI Navigation 2.0.16 is already installed.
2. **Build with an editor script, not by hand:** `Assets/_Project/Scripts/Editor/RuinedTownBlockoutBuilder.cs`, menu `Flag Bandits/Build Ruined Town Blockout`.
   - Put every box from sections 4–9 in a data table (name, center, size, rotation, group, material). Generate each box with ProBuilder `ShapeGenerator.GenerateCube(PivotLocation.Center, size)`. Generate wedges with `ShapeGenerator.GenerateStair` or a 1-step wedge (bounds as given).
   - Generate the `_E` twins in code using the mirror rule. Don't type them out twice.
   - Re-runnable: delete the existing `Map_RuinedTown` root first. (AGENTS rule: no raw `.unity` edits.)
3. **Scene:** `Assets/_Project/Scenes/Map_RuinedTown.unity`. Add the network objects the same way `NetworkSetup.cs` does for `NetworkTest.unity` (bootstrap, MatchManager, flag spawning via `TeamBaseZone`).
4. **Hierarchy:**
   ```
   Map_RuinedTown            (NavMeshSurface)
   ├─ Walkable/              ground, roofs, pedestals, ramps, planks, C_Tower
   ├─ Blockers/              (NavMeshModifier: Not Walkable) ENV walls, backdrop, back row, shops, roof slabs, door frames, parapets, base walls
   ├─ Cover/                 (NavMeshModifier: Not Walkable) cars, rubble, crates, low walls, roof cover, stalls
   ├─ Ladders/               L1–L4 W/E: mesh + trigger (layer "Ladder", trigger tag "Ladder")
   ├─ Doors/                 D1/D2 W/E panels (NOT static)
   ├─ Pickups/               PK_* pads (NOT static)
   ├─ Bases/                 Base_TeamA, Base_TeamB (TeamBaseZone + FlagPedestal + SpawnPoint_x_0..4)
   ├─ Mortar/                C_MortarMount
   └─ NavLinks/              all NavMeshLink objects
   ```
5. **Materials (8 total, URP Simple Lit, SRP Batcher on):** `M_Ground` (dark grey), `M_Wall` (mid grey), `M_Roof` (light grey), `M_Cover` (brown), `M_Wood` (ladders/planks/doors, tan), `M_TeamBlue`, `M_TeamRed` (base floor tints + pedestals), `M_Interact` (pickups/mortar, yellow). Save them in `Assets/_Project/Materials/Blockout/`.
6. **Colliders:** use a **BoxCollider** on every box and plank (delete ProBuilder's default MeshCollider). Only the 4 ramp wedges keep a MeshCollider (static, non-convex). Ladder/door/pickup triggers are separate BoxColliders with `isTrigger` on.
7. **Static flags:** everything except `Doors/` and `Pickups/` → Static (Batching + Navigation + Occluder/Occludee).
8. **Bake** the NavMesh. Then check: one connected island covering both bases, all 3 routes, and the tower top (through the links).

### Code changes Phase 4b needs (small, FAST tier)
- `TeamBaseZone`: change `spawnPoint` → `Transform[] spawnPoints`. Keep a `SpawnPoint` getter that returns index 0 so the old code still works. Add `GetSpawnPoint(int slot)`. `NetworkBootstrap` uses the player's team slot index.
- `PlayerSettings.ladderClimbSpeed = 3.5` + `LadderClimb` behavior (section 7). Netcode is unchanged: it's client-owned movement.
- Doors, pickups, and the mortar: **markers only** in 4b. Their logic comes in Phases 5/6.

### Phase 4b acceptance checklist
- [ ] 0 console errors. The scene opens and plays with 2 MPPM players spawning at Blue/Red spawn 0.
- [ ] Each team captures the enemy flag along all 3 routes (street, alleys, rooftops).
- [ ] You can't jump onto: perimeter walls, base walls, the backdrop, shop roofs, or the tower top from the roofs.
- [ ] You can't capture or grab the flag from the ground next to the pedestal. It works on the platform.
- [ ] Carrier (×0.75) can cross planks P2/P3 and climb every ladder.
- [ ] Nobody can get stuck anywhere (gap alley, slot under P3, behind cars).
- [ ] NavMesh baked as one island + all links connect (check the Navigation gizmos).
- [ ] Frame Debugger: under 40 draw calls for the environment.

## 13. Performance (low-end Android)

- Expected ≈ 110 static objects × 8 materials. With static batching + the SRP Batcher that's ≈ 15–25 environment draw calls, far under the 150 budget. That leaves room for players, VFX, and UI.
- No real-time shadows on the mobile quality tier. One directional light. No lightmap bake for the greybox.
- Colliders are boxes only (except 4 wedges). No MeshColliders on detailed meshes later: when final art replaces the greybox, **keep the greybox colliders** and put the art meshes on top with their colliders removed.
- Final art goes on these exact footprints. Art must not change walkable surfaces, heights, or gaps without a spec update.
- Occlusion culling: not needed for the greybox. Re-check in Phase 10 (the backdrop and back row make good occluders).

## 14. Out of scope here
- Fall damage (none right now; the drops are 4.5–5.5 m).
- Respawning near a living teammate (spawn logic, later).
- Mortar damage numbers, door and pickup scripts (Phases 5–6).
- Final art pass (after the MVP playtest).
