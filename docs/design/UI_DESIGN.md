# UI Design — Flag Bandits (spec v1, by Claude; §7 Mobile Controls v2)

## Principles
1. **Thumb-first:** designed for a 5–6" phone in landscape, then
   scaled up for desktop.
2. **2 taps to a match:** Main Menu → Quick Play → playing.
3. **Readable in chaos:** big, bold, high-contrast; the HUD only shows
   what matters right now.
4. **Cartoony and bouncy:** rounded shapes, thick outlines, playful
   motion.

## Theme
### Colors (UITheme.asset)
| Token | Hex | Use |
|---|---|---|
| bg | #1B1F3B | Menu backgrounds |
| panel | #2A2F5A | Cards, panels, popups |
| panelLight | #3A4075 | Hover/pressed, input fields |
| accent | #FFC93C | Main buttons (PLAY), highlights |
| text | #FFFFFF | Primary text |
| textDim | #B8C0E0 | Secondary text, hints |
| success | #3DDC84 | Ready, capture, positive |
| danger | #FF4D5E | Errors, low health, leave |
| teamBlue | #2D8CFF | Blue team |
| teamOrange | #FF8A1F | Orange team |

**Teams are Blue vs Orange (not red)**, because that pair stays
distinguishable for colorblind players. Teams also get a shape:
Blue = ◆ diamond, Orange = ▲ triangle, used on flags, badges, and
markers.

### Fonts (free, OFL license — record in docs/ASSETS.md)
- Headings and buttons: **Lilita One** (bold, rounded, cartoony)
- Body and numbers: **Nunito Bold / ExtraBold**
- Both as TextMeshPro font assets with a dark outline (0.2) for
  in-game text.

### Sizes (reference 1920×1080)
| Element | Size |
|---|---|
| Min touch target | 120×120 px |
| Main button (PLAY) | 520×160 px |
| Standard button | 360×120 px |
| Heading text | 72 px |
| Body text | 40 px |
| Smallest text allowed | 32 px |
| Corner radius | 28 px |
| Screen edge padding | 48 px (inside the safe area) |

- Landscape only. All screens respect the safe area (notches).
- Canvas Scaler: Scale With Screen Size, 1920×1080, match 0.5.

## Screen Flow
```
Splash/Loading → Main Menu
Main Menu → Quick Play → Matchmaking → Match
Main Menu → Private Room → (Create → Lobby) or (Join code → Lobby) → Match
Main Menu → Settings
Match → Results → (Play Again → Matchmaking) or (Main Menu)
Any screen → Error/Reconnect popup
```

## Screens

### 1. Splash / Loading
- Logo centered, loading bar below, a random tip at the bottom
  ("Flag carriers are slow — escort them!").

### 2. Main Menu
```
┌──────────────────────────────────────────────┐
│ [Player name ✎]                  [⚙ Settings]│
│                                              │
│   (3D character idle, left half)   FLAG      │
│                                   BANDITS    │
│                              [  ▶ PLAY   ]   │ ← accent, biggest
│                              [ PRIVATE ROOM ]│
│                                              │
│ [Shop🔒] [Pass🔒] [Profile🔒]   v0.1         │ ← post-MVP, locked
└──────────────────────────────────────────────┘
```
- PLAY = Quick Play. The character does a fun idle animation.
- Locked buttons show "Coming soon" when tapped.

### 3. Matchmaking
- Big spinner (a spinning flag), "Finding players… 0:12"
- Player slots fill in as people join; empty slots say "Bot" when
  the match starts.
- [CANCEL] button at the bottom.

### 4. Private Room
**Choice:** two big cards, [CREATE ROOM] and [JOIN ROOM].
**Join:** 5 large letter boxes (auto-uppercase, paste supported),
then [JOIN].
**Lobby:**
```
┌──────────────────────────────────────────────┐
│ Room code: KQXZP [📋 Copy] [Share]   [Leave] │
│ ┌── BLUE ◆ ──┐            ┌── ORANGE ▲ ──┐   │
│ │ Rishi 👑 ✓ │  [⇄ Swap]  │ Aman      ✓  │   │
│ │ Priya   ✓  │            │ (empty)      │   │
│ └────────────┘            └──────────────┘   │
│ Host settings: Map [Ruined Town ▾]           │
│  Time [− 6 min +]  Captures [− 3 +]          │
│  Team size [− 3 +]  Bots [on/off]            │
│                [ READY ]  [ START ] (host)   │
└──────────────────────────────────────────────┘
```
- Only the host can edit settings; others see them read-only.
- START is enabled when there are at least 3 players and everyone
  is ready. Uneven teams are allowed.

### 5. Settings
Tabs: **Controls** (desktop: mouse sensitivity, invert Y; touch: see
§7.12 incl. [EDIT LAYOUT]), **Audio** (master, music, SFX), **Graphics** (Low/Med/High,
FPS 30/60), **Account** (name).

### 6. In-Game HUD
```
┌──────────────────────────────────────────────┐
│ kill feed      ◆ 2  [ 4:32 ]  1 ▲     [⏸]   │
│ (top-left)     ◆ status   ▲ status           │
│                                              │
│                      +  ← crosshair          │
│  ◄ off-screen flag arrows on screen edges ►  │
│                                              │
│  (move stick)    ████ 100 HP   [ctx] 💣  ⇄   │
│                  [1][2][3] dock     ⬆  (FIRE) │
└──────────────────────────────────────────────┘
```
- **Top center:** score + timer. Under each score, a flag status
  icon: At base 🏳 / Taken (carrier name) / Dropped (return
  countdown ring).
- **Off-screen arrows:** always point to both flags (team colored).
- **Bottom center:** health bar (turns danger red below 30%) + weapon
  and ammo.
- **Context button:** appears only when relevant ("Pick up", "Lock
  door", "Use mortar", "Exit"). See §7.7 for touch; desktop shows the
  text prompt.

### 7. Mobile Controls (spec v2, Phase 10)

This section replaces the v1 mobile table. Implement it exactly. Every
number marked **[T]** is a tuning value: it lives in
`Assets/_Project/Settings/MobileControlsSettings.asset` (7.13), never in code.

#### 7.1 Feel goals
1. **Your thumbs never let go.** The left thumb moves the whole match. The
   right thumb aims and fires in one motion and never has to lift to keep
   tracking a target.
2. **Precise when small, fast when big.** A small drag gives fine aim, and
   pulling to the edge spins the camera.
3. **Effortless strafing.** Moving, sprinting, and firing at the same time
   is the default state. It takes no extra input.
4. **Your layout is yours.** Any control can be moved and resized, saved
   per device, and it survives different screen shapes.

#### 7.2 Default layout ("Thumbs" preset, reference 1920×1080)
```
┌────────────────────────────────────────────────────────────────┐
│ kill feed            ◆ 2 [4:32] 1 ▲                     [⏸]    │
│                                                                │
│                                                                │
│   MOVE ZONE                   +              LOOK ZONE         │
│   (left 36%, bottom 72%)  (crosshair)   (drag = look only)     │
│                                                                │
│                                          [USE MORTAR]  (💣)  (⇄)│
│      ( ◯ )            ████ HP ████                             │
│    move stick        [1][2][3] dock          (⬆)      ( FIRE ) │
└────────────────────────────────────────────────────────────────┘
```
Positions are the control **center**, in reference px, measured from the
bottom edge and the named side edge of the SafeArea. The SafeArea already
includes the 48 px edge padding.

| Control | id | Side | x | y | Visual size | Hit radius |
|---|---|---|---|---|---|---|
| Move stick home | `move` | L | 260 | 230 | base 240, knob 100 | (whole move zone) |
| Fire / Aim stick | `fire` | R | 190 | 190 | 200 | 140 |
| Jump | `jump` | R | 420 | 110 | 140 | 90 |
| Grenade stick | `grenade` | R | 380 | 340 | 130 | 85 |
| Swap weapon | `swap` | R | 200 | 420 | 120 | 80 |
| Context (pill) | `context` | R | 620 | 330 | 240×110 | rect + 20 |

- **Hit radius** is what actually takes touches. It uses a circle raycast
  filter (`ICanvasRaycastFilter`), not the square rect. Rule:
  `hit = max(visualRadius × scale + 20, 60)`. The 60 keeps the
  120 px minimum touch target even at 65% scale. Fire uses +40 instead of
  +20.
- The **Reload button is removed.** Weapons have no magazines (ammo is one
  pool), so reload did nothing. **Swap** takes its place.
- The move zone is the left 36% of the SafeArea, from the bottom to 72% of
  its height (anchors `(0,0)–(0.36,0.72)`). It stays clear of the weapon dock
  (bottom center), which v1 overlapped, and of the kill feed.
- The look zone is the rest of the lower screen on the right
  (`(0.36,0)–(1,0.85)`). It sits behind all buttons.
- Protected zones (no control may overlap them; see 7.10): the crosshair
  box (400×300 centered), the score header (700×200 top-center), and the
  pause button (160×160 top-right).

#### 7.3 Move stick (left thumb)
| Behaviour | Value |
|---|---|
| Mode | **Floating** (default): the base appears where the thumb lands in the move zone. **Fixed**: the base stays at home and any touch in the zone drives it (Settings option). |
| Max knob travel | 100 ref px **[T]** |
| Dead zone | 0.12 **[T]** |
| Speed | Past the dead zone you always move at full walk speed. No analog creep: this is an arcade game. |
| **Auto-sprint** | Deflection ≥ 0.80 sprints (`sprintSpeed`, same as desktop Shift). Sprint stops below 0.70 (hysteresis). **[T]** Flag carriers never sprint (existing rule). |
| Base follows thumb | If the thumb goes past max travel, the base slides after it so the knob stays on the rim. You never "fall off" the stick. The base stays inside the move zone. |
| Direction snap | Within ±8° **[T]** of straight forward, back, left, or right, the input snaps to that axis, so straight runs don't drift. |
| Release | Movement stops at once. The base fades back to the home ghost in 0.12 s. |
| Rest look | A ghost ring at home at 50% of the control opacity, so new players see where to put their thumb. |
| Sprint look | The knob turns `accent` and a small `»` chevron appears in the move direction. |

> **Built (2026-12-31):** floating stick with auto-sprint at 0.80 / 0.70. While sprinting the ring
> turns `accent` and an arrow sits outside the knob. Not built: Fixed mode, base follows thumb, axis snap.

- Every stick and the look zone set `eventData.useDragThreshold = false`
  in `OnInitializePotentialDrag`. Otherwise uGUI's 10 px drag threshold adds
  a dead start to every touch, which is a v1 bug.

#### 7.4 Fire / Aim stick (right thumb), the core control
One touch does both jobs. **Touch down = start firing at once. Drag =
aim while firing.** Aiming has two layers that add together:

**A. Drag aim (precision).** Every frame, the thumb's movement in
reference px rotates the camera 1:1, like the look zone:
```
yaw   += Δx × lookDegPerPx × fireDragMul × userLookSens × assistFriction
pitch += Δy × lookDegPerPx × pitchRatio × fireDragMul × userLookSens × assistFriction   (sign per Invert Y)
```
**B. Edge turn (big turns).** Let `o` be the touch-down point and `d` the
thumb minus `o`, with `r = |d|`. When `r > edgeStart`:
```
t        = clamp01((r − edgeStart) / (edgeFull − edgeStart))
yawRate  = (d.x / r) × edgeYawMax × t² × userTurnSpeed × assistFriction
pitchRate= sign(d.y) × max(0, (|d.y|/r − 0.5) / 0.5) × edgePitchMax × t² × userTurnSpeed
```
(Pitch only turns when the pull is more vertical than 30° above or below
horizontal, so a sideways spin doesn't drift up or down.)
If `r > edgeFull`, the origin `o` is dragged along so `r = edgeFull`. Pulling
back inward then slows the turn right away.

| [T] value | Default |
|---|---|
| `lookDegPerPx` | 0.20 °/ref px (a 3 cm thumb drag is about 65°) |
| `pitchRatio` | 0.75 |
| `fireDragMul` | 0.85 (a bit steadier than the look zone while shooting) |
| `edgeStart` / `edgeFull` | 90 / 170 ref px |
| `edgeYawMax` / `edgePitchMax` | 180 / 60 °/s |

- All touch deltas are converted to **reference px**
  (`delta / canvas.scaleFactor`) before any gain is applied. v1 used raw
  device pixels, so the same swipe turned about twice as far on a
  2400-px-wide phone as on a 1280-px one.
- No smoothing or filtering of drag aim (it adds lag). Edge turn is
  rate-based and smooth by nature.
- Release stops firing and edge turn on the same frame.
- Semi-auto weapons (shotgun, knife) keep firing at their `fireRate`
  while held (existing hold-to-fire rule).
- **When firing is blocked** (climbing a ladder, match freeze), the stick
  is dimmed to 25% but **still aims**. Only firing is off.
- **Why a hybrid and not v1's pure rate stick:** Mini Militia is 2D, so
  stick direction can be the aim direction there. In a 3D orbit camera,
  a pure rate stick (deflection = turn speed) is hard to track with,
  because you steer a velocity, not the crosshair. Drag aim gives
  Mini Militia's "the thumb is the gun" directness. Edge turn gives the
  "pull the stick and keep turning" feel for 180° turns.

**Visuals**
- At rest: a circle at `danger` fill, ring outline, and the **current
  weapon's silhouette** (pistol, rifle, shotgun, knife). Under the icon:
  special-weapon ammo (`24`). Nothing is shown for infinite ammo. The
  ammo text turns `danger` at ≤ 25% of max.
- Held: the button goes to 100% alpha. Centered on the **touch origin**:
  an inner ring (radius `edgeStart`, white 35%), an outer ring (radius
  `edgeFull`, `accent` 70%), a 72 px knob under the thumb, and a thin line
  from the origin to the knob. While edge turn is on, the outer ring glows
  (`accent` alpha 0.4 → 1.0 with `t`) and an arrow chevron sits on the ring
  in the turn direction.
- Each shot: the button pulses scale 1.0 → 1.06 → 1.0 over 0.08 s.

> **Built (2026-12-31, Rishi's decision, replaces A/B and the held visuals above):**
> the Fire button drag is a plain look swipe, like CoD Mobile. The camera follows
> the thumb with the same gain and Sensitivity as the look zone and stops when the
> thumb stops. **No edge turn, no joystick ring or knob.** The button stays in place
> and only brightens. Speed relative to a swipe: `fireDragMultiplier` (default 1.0)
> × the player's **Fire drag** slider (0.3–2.0×). Rejected on the phone: v1 rate
> stick (every version) and the edge turn from branch `phase10/mobile-controls-v2`.

#### 7.5 Look zone
- Drag = look only (never fires). One pointer at a time. A tap does nothing.
- Gain: `lookDegPerPx × userLookSens × assistFriction`, plus mild
  acceleration for flick turns:
  `gain × lerp(1.0, 1.35, InverseLerp(800, 2400, dragSpeed ref px/s))` **[T]**.
  Acceleration is on the look zone only. The fire stick stays linear so
  tracking is consistent.

#### 7.6 Touch aim assist (`TouchAimAssist.cs`)
Only on touch input. **Never** for mouse, never in mortar view, and never
through walls or at teammates. Settings: **Off / Light (default) / Strong**.

> **Tuned down (2026-12-30, Rishi: "aim assist too strong"):** pull ≤ 6 °/s,
> cone 1.5–5°, max 35 m, line of sight required, paused 0.25 s after the
> player's own aim passes 45 °/s. **No friction and no tracking.** Don't add
> them back without asking Rishi. Values: `MobileControlsSettings`.

**Target pick (each frame a finger is on the fire stick, grenade stick, or look zone):**
- Candidates: `NetworkPlayer.ActivePlayers` (bots included) that are on
  the enemy team and alive.
- Aim point = the target's collider `bounds.center` + 0.2 m up (chest).
- Range ≤ the current weapon's `maxRange` (knife: 4 m).
- Line of sight: one raycast from the camera to the aim point, ignoring
  your own root and triggers. Anything else in the way = no target.
- Assist cone half-angle `= clamp(atan(1.0 m / dist), 2°, 8°)` **[T]**.
  Pick the candidate with the smallest angle off the crosshair.

| Effect | When | Light | Strong |
|---|---|---|---|
| **Friction** (slowdown) | Target inside a 0.6 m-radius cone | sens × 0.60 | × 0.45 |
| **Tracking** (follows target motion) | Firing or moving, target in the assist cone | adds 35% of the target's angular velocity | 55% |
| **Pull** (gentle magnet) | Firing, target in the assist cone | ≤ 10 °/s toward the target | ≤ 18 °/s |

- Tracking: angular velocity = the frame-to-frame change in the
  camera→aim-point direction (yaw and pitch), clamped to 90 °/s. This
  counters both the target's movement and your own strafing, and it is
  what makes "walk and shoot" stick.
- Pull is suppressed for 0.25 s after your own aim input passes 150 °/s, so
  a deliberate flick away is never fought.
- Replaces v1's `ApplyLightTouchAimAssist`, which pulled at an exponential
  rate of 3.5/s with no line-of-sight check (it pulled toward enemies
  behind walls).
- **Crosshair feedback (all platforms):** `CrosshairUI` tints `danger`
  while an enemy with line of sight sits inside the friction cone. Desktop
  uses one center raycast for this.

#### 7.7 Other controls
| Control | Behaviour |
|---|---|
| **Jump** | Tap. Movement buffers jump input 0.12 s before landing and allows 0.10 s of coyote time after walking off a ledge (`PlayerSettings.jumpBufferTime`, `coyoteTime`, shared with desktop). On a ladder, jump = jump off. |
| **Grenade stick** | **Quick tap** (released in < 0.18 s and moved < 20 px): throw straight along the crosshair. **Hold**: the arc preview shows at once, and dragging aims the camera exactly like the fire stick (drag aim + edge turn, no firing). **Release** throws. While held, a ✕ cancel chip (120 px, `danger`) appears 170 px above the button. Releasing on it cancels without throwing. Label = grenade count. Disabled (25%) with a lock icon at 0 grenades or while carrying the flag. |
| **Swap** | Tap = `WeaponLoadout.CycleWeapon(+1)` (pistol → special → knife, skipping empty). The icon shows the weapon you **will switch to**. Locked (lock icon, 25%) while carrying the flag. Dock cards stay tappable too. |
| **Context** | A pill that appears only when there is an action. It pops in (`panelPop`, 0.2 s). The label comes from the prompt's `mobileLabel` (7.14): `PICK UP`, `LOCK DOOR`, `UNLOCK DOOR`, `USE MORTAR`, `EXIT` (`danger` fill). Prompts without a `mobileLabel` (e.g. "Climb ladder") show no button. |

> **Built (2026-12-31):** the grenade drag is a plain look swipe, the same as the Fire button (7.4), with
> no edge turn. The cancel button goes below the grenade button when there is no room above it.
> Pickups are automatic, so they never show a Context button. `LOCK DOOR` shows only on an open door.

#### 7.8 State rules
| State | Move | Fire stick | Jump | Grenade | Swap | Context |
|---|---|---|---|---|---|---|
| Normal | ✓ | ✓ | ✓ | ✓ | ✓ | if prompt |
| Flag carrier (**changed 2027-01-02, 15.3**) | ✓ (no sprint) | every weapon | ✓ | **DROP FLAG** | ✓ | if prompt |
| On ladder | climbs | aims only (dim) | jump off | 🔒 | ✓ | hidden |
| Mortar | moves reticle | **tap = fire mortar**; drag moves the reticle (`delta × 0.6`, existing mortar gain); no edge turn | hidden | hidden | hidden | **EXIT** |
| Dead / respawn | hidden | hidden | hidden | hidden | hidden | hidden |
| Match ended | hidden | hidden | hidden | hidden | hidden | hidden |
| Pause popup open | `MobileInputState.ReleaseAll()` when it opens; the popup scrim blocks touches | | | | | |
| Layout editor | no gameplay input (existing `IsEditingLayout`) | | | | | |

**Stuck-input guards (required):** call `ReleaseAll()` on
`OnApplicationPause(true)` and `OnApplicationFocus(false)`. Every frame,
each control checks that its `pointerId` is still a pressed touch on
`Touchscreen.current`, and releases it if not. Pulling down the
notification shade must never leave you firing or walking.

#### 7.9 Opacity and look
- One global **Controls opacity** setting: 20–100%, default 60%. This is the
  rest alpha of every control. Pressed = 100%. Disabled = 25% of the rest
  alpha. The move ghost = 50% of the rest alpha.
- Colors come from UITheme: Fire `danger`, Jump `panelLight`,
  Grenade/Swap `panel`, Context `accent` (EXIT `danger`), rings and knobs
  `accent`/`text`.
- Mobile controls get their **own nested Canvas + GraphicRaycaster**, so
  knob motion every frame doesn't rebuild the HUD canvas. Budget: ≤ 6 draw
  calls and **zero GC allocations per frame**.
- On touch devices, hide the grenade card in the bottom weapon dock (the
  grenade button shows the count). The dock keeps pistol, special, and knife.

> **Built (2026-12-31):** the opacity slider is in the layout editor only, not in Settings. Disabled
> controls use 42% of the chosen opacity (25% alpha at the default 60%), the resting move stick 40%.

#### 7.10 Control layout editor (`MobileLayoutEditorUI`)
**Entry points:** Settings → Controls → **[EDIT LAYOUT]** (main menu and
in-game), and Pause → **EDIT CONTROLS** (existing). In a match the toolbar
shows a small `danger` note: "Match is still running".

```
┌────────────────────────────────────────────────────────────────┐
│ [↶ UNDO] [PRESET: Thumbs ▾] [GRID ▣]     [RESET] [CANCEL] [SAVE] │ ← all ≥120 px tall
│                                                                │
│   ┌ ─ move zone ─ ┐            ┌──────────────────────────┐    │
│     ( ◯ home )                 │ FIRE / AIM               │    │ ← selection card:
│   └ ─ ─ ─ ─ ─ ─ ─ ┘            │ Size  [−] ━━━●━━ [+] 110% │    │   opposite half from
│                                │ Opacity (all) ━━●━━  60% │    │   the selected control
│                     (💣) (⇄)   └──────────────────────────┘    │
│                  (⬆)    ( FIRE )                                │
└────────────────────────────────────────────────────────────────┘
```
- The backdrop dims to 50%, and the real controls show at full alpha with
  a handle outline and a name tag. The Context pill is always shown here.
- **Drag** moves a control with zero lag. **Grid** (on by default) snaps
  centers to 20 px. When a center lines up within 8 px of another control's
  center, it snaps and shows a thin `accent` guide line.
- **Size:** a slider plus −/+ steps (5%), 65–160%. Pinching on the selected
  control also resizes (step E polish). The hit radius never drops below
  60 px (7.2).
- **Opacity (all):** 20–100%, with a live preview.
- **Validation (live):** a control turns red with a ⚠ when its hit area
  overlaps another control's hit area, leaves the SafeArea, or touches a
  protected zone (7.2). **SAVE is disabled while anything is red.** Tapping
  it then shows the toast "Fix red controls first".
- **Undo:** 20 steps (each drag end, size change, preset change).
- **Preset dropdown:** Thumbs / Claw / Lefty / Custom (7.11). Choosing a
  preset after edits asks first ("Replace your layout?").
- **RESET** = the defaults of the preset you started from (asks first).
  **CANCEL** = restore the snapshot taken on open. **SAVE** = persist, toast
  "Controls saved".
- Toolbar buttons are ≥ 120×120 px (v1's were 96 px tall, which broke the
  minimum touch target).
- The editor works without a match. The Main Menu instantiates the same
  `MobileControls.prefab` in preview mode (7.14).

**Storage:** PlayerPrefs key `FB_MobileLayout_v2`, JSON:
`{ presetId, opacity, entries:[{ id, side(0=L,1=R), x, y, scale }] }`.
`x` is the distance from the control's side edge, `y` from the bottom, in ref
px, inside the SafeArea. At save time, `side` = the half its center is in.
This keeps controls thumb-relative on 16:9, 20:9, and 4:3 screens (v1
saved raw anchored positions, which drift on other aspect ratios). On load,
clamp each control into the SafeArea. A control that is still invalid falls
back to its preset default. Ignore and delete v1 data (`FB_MobileControlLayout_v1`,
which never shipped).

#### 7.11 Presets (data in `MobileControlsSettings.presets`)
| id | Thumbs (default) | Claw (4-finger) | Lefty |
|---|---|---|---|
| move | L 260,230 | L 260,230 | R 260,230 |
| fire | R 190,190 | R 220,220 | L 190,190 |
| jump | R 420,110 | R 190,640 (right index) | L 420,110 |
| grenade | R 380,340 | L 230,620 (left index) | L 380,340 |
| swap | R 200,420 | R 420,640 | L 200,420 |
| context | R 620,330 | L 470,620 | L 620,330 |

- The move zone and look zone follow the `move` entry's side: Lefty puts
  the move zone on the right 36% and the look zone on the left.
- Editing any preset saves as **Custom** (one custom slot for MVP).

#### 7.12 Settings → Controls tab (touch devices)
| Row | Range | Default | Store key |
|---|---|---|---|
| Look sensitivity | 0.3–2.0× | 1.0 | `FB_TouchLookSens` |
| Fire drag (compared to a look swipe) | 0.3–2.0× | 1.0 | `FB_FireDragSpeed` |
| Aim assist | Off / Light / Strong | Light | `FB_AimAssist` |
| Move stick | Floating / Fixed | Floating | `FB_MoveStickMode` |
| Controls opacity | 20–100% | 60% | (in layout JSON) |
| Invert Y | toggle | off | `FB_InvertY` (shared) |
| [EDIT LAYOUT] | button | | |

Desktop keeps the existing mouse **Sensitivity** row. Touch rows are
hidden on desktop and the mouse row on touch. All labels go in
`UIStrings`.

**First-match hints (touch, first 2 matches):** a coach bubble by the fire
stick, "Hold & drag to aim + shoot", which disappears on the first shot. A
second bubble by the move zone, "Push to the edge to sprint", disappears on
the first sprint. Flag in PlayerPrefs `FB_TouchHintsShown`.

> **Built (2026-12-31):** each hint leaves for good once the player has done it, and none show after 2
> completed matches. The fire text is "Hold FIRE and drag to aim + shoot", because the bubble sits above
> the whole button group and does not touch the Fire button. Texts are in `UIStrings`.

#### 7.13 Tuning asset: `MobileControlsSettings` (ScriptableObject)
`Assets/_Project/Settings/MobileControlsSettings.asset`, loaded like
`UITheme` (a `Resources` fallback is allowed). It holds **every [T] value
above**: move stick (travel, dead zone, sprint on/off thresholds, snap
angle, home fade), fire/grenade stick (`lookDegPerPx`, `pitchRatio`,
`fireDragMul`, edge start/full, edge yaw/pitch max), look acceleration
(min/max speed, max gain), aim assist (per level: friction cone, friction
mult, tracking share, pull rate; plus the cone formula, LOS, and the flick
suppress threshold and time), grenade (quick-tap time and distance,
cancel chip offset), visuals (sizes, hit padding, per-shot pulse,
disabled alpha), and the preset table. Mobile control **sizes and
positions** live here, not in UITheme. Colors and fonts still come from
UITheme.

#### 7.14 Architecture (what to keep from the v1 draft)
| File | Action |
|---|---|
| `UI/Mobile/MobileInputState.cs` | **Keep, extend.** The look delta unit becomes **ref px**. Add `SprintHeld`, `EdgeTurn` (Vector2, already curved and signed), `ConsumeSwapPressed()`, `CancelGrenade()`, `ReleaseAll()`. Remove `AimStickVector`. |
| `UI/Mobile/FloatingJoystickUI.cs` | **Keep, refine** per 7.3 (follow, fixed mode, sprint, snap, drag threshold off, ref px). |
| `UI/Mobile/FireAimJoystickUI.cs` | **Replace** with `AimStickUI.cs` (`Kind = Fire \| Grenade`) per 7.4 / 7.7. Delete the old file and its .meta. It was only added at runtime, so no prefab references break. |
| `UI/Mobile/TouchLookAreaUI.cs` | **Keep, refine** (ref px, acceleration, drag threshold off). |
| `UI/Mobile/MobileActionButton.cs` | **Keep, refine:** circular hit filter, opacity from settings, lock icon, disabled alpha. |
| `UI/Mobile/MobileControlsUI.cs` | **Keep, refine:** the state table (7.8), swap, context via `mobileLabel` (delete the string parsing in `IsActionablePrompt`/`ShortenContextLabel`), apply presets and side, stuck-input guards, preview mode for the menu editor. |
| `UI/Mobile/MobileControlLayoutStore.cs` | **Keep, rewrite schema** to v2 (7.10). |
| `UI/Mobile/MobileLayoutEditorUI.cs` | **Keep, extend** per 7.10. |
| `Player/ThirdPersonCamera.cs` | Consume the ref-px look delta and `EdgeTurn` with the gains from settings. Call `TouchAimAssist`. Delete `ApplyLightTouchAimAssist`. |
| `Player/TouchAimAssist.cs` | **New** (7.6). No allocations; `RaycastNonAlloc`. |
| `Player/PlayerMovement.cs` | Mobile sprint from `SprintHeld`. Jump buffer and coyote time. |
| `Player/PlayerSettings.cs` | Add `jumpBufferTime = 0.12`, `coyoteTime = 0.10`. |
| `Combat/WeaponLoadout.cs` | Swap and grenade cancel. Remove the "AUTO-RELOAD ACTIVE" reload handler. |
| `UI/HudEvents.cs` | `ReportPrompt(id, text, priority, mobileLabel = null)`. `NetworkDoor`, `NetworkPickup`, and `NetworkMortar` pass their labels. |
| `UI/CrosshairUI.cs` | Enemy-under-crosshair tint (7.6). |
| `UI/SettingsStore.cs`, `UI/Menu/SettingsPanelUI.cs`, `Editor/Step6UiSetup.cs` | Touch rows (7.12). |
| `Editor/GameHudSetup.cs` | Build `Prefabs/UI/MobileControls.prefab` (nested Canvas) and nest it in GameHUD. New zone anchors. Hide the grenade dock card on touch. |
| `UI/HUD/GameHudUI.cs` | `ReleaseAll()` when pause opens. Keep the EDIT CONTROLS button. |

#### 7.15 Build order (Phase 10). Test on the phone after each step.
- **A.** `MobileControlsSettings` + SettingsStore keys + ref-px look pipeline
  + move stick (7.3) + stuck-input guards + jump buffer/coyote.
- **B.** `AimStickUI` fire mode + camera edge turn + fire stick visuals (7.4).
- **C.** `TouchAimAssist` + crosshair tint (7.6).
- **D.** Grenade stick, Swap, context `mobileLabel`, state table, dock and ammo HUD tweaks (7.7–7.9).
- **E.** Layout store v2, presets, editor rework, Settings Controls rows,
  `MobileControls.prefab` split + menu preview, first-match hints (7.10–7.12).
- **F.** APK, phone playtest, tuning pass (change values in the asset only).

**Acceptance checks (phone):**
1. Hold full move + fire for 30 s: input never drops, and you sprint while
   firing (9 m/s; carrier 4.5 m/s walk).
2. A 3 cm fire-stick drag turns about 65°. Holding the thumb at the outer
   ring spins about 180°/s. Releasing stops firing and turning on the same
   frame.
3. Strafing while tracking a strafing bot at 15 m: Light keeps the
   crosshair on it noticeably better than Off. A bot behind a wall gets no
   pull and no tint.
4. Pull the notification shade mid-fire: on return you are not firing or
   moving.
5. Editor: move Fire to the left, save, kill the app, relaunch: the layout
   persists. Overlap → red and SAVE disabled. CANCEL restores. Lefty
   mirrors the zones.
6. Grenade: tap = quick throw. Hold and drag = aimed arc. Releasing on ✕ =
   no throw.
7. Swap cycles pistol → special → knife and is locked while carrying the flag.
8. Mortar: tap fires, drag moves the reticle, Context = EXIT.
9. Device Simulator 20:9 phone and 4:3 tablet: no control off-screen, and
   every hit area is ≥ 120 ref px wide.
10. Profiler: mobile controls ≤ 6 draw calls and 0 B GC per frame.

#### 7.16 Desktop
WASD, mouse, Shift, Space, G, E, 1/2/3 and scroll. Key hints show only on
desktop. Touch controls stay hidden unless touch is detected (existing
`ShouldShowTouchControls`).

### 8. Flag Carrier State
- Screen border glows in the enemy flag's color.
- Top banner: "YOU HAVE THE FLAG — GET HOME!"
- Big arrow to your base. Since 2027-01-02 a carrier may use every weapon
  and drop the flag, see 15.3. Grenades stay locked.

### 9. Feedback
- Hit marker: white X; red X + "ding" on a kill
- Damage direction: red arc on the screen edge
- Capture: full-width banner "◆ BLUE CAPTURED!" + confetti + sound
- Flag taken or dropped: short banner + sound
- Low health: red vignette pulse

### 10. Mortar View
- Camera switches to a top-down map view.
- Drag to aim; the landing circle shows the splash radius and turns
  red inside the 15m minimum range.
- Reload ring (3s) around the Fire button; [EXIT] top-right.
- While in the mortar the player is exposed: show a warning icon if
  an enemy is aiming at you.

### 11. Death / Respawn
- Killed-by card: "Killed by Aman (Shotgun)", 1.5s.
- **Respawn choice** (5s timer, auto-picks base):
  `[🏠 Base]` or a living teammate's card `[Priya — near mid]`.

### 12. Scoreboard (hold Tab / tap score)
- Two team columns: name, kills, deaths, captures, ping.

### 13. Results
- Huge "VICTORY" (success) / "DEFEAT" (danger) / "DRAW".
- MVP player card, team stats, coins earned.
- [2× COINS — watch ad] (post-MVP, opt-in), [PLAY AGAIN], [MENU].

### 14. Popups
- Error / Reconnect / Confirm leave: centered panel, title, message,
  max 2 buttons. Dim the background to 60% black.
- Toasts (small, top center, 2s) for minor info ("Code copied").

### 15. Additions of 2027-01-02 (exact spec, overrides older sections)
Sizes are reference px at 1920×1080. [T] values live in a settings asset. Colors and fonts come from `UITheme`, texts from `UIStrings`.

#### 15.1 Sprint you can see
| Part | Rule |
|---|---|
| Camera | While you really sprint (sprint on and faster than 7 m/s), the field of view grows by **8°** [T] in 0.2 s and goes back in 0.25 s. Never while aiming the mortar or sitting in a buggy. Aiming gain stays the same |
| Dust | A small puff at the feet every 0.3 s on the ground, for every sprinting player within 25 m. One shared pool, at most 24 pieces, no light |
| Sprint button | Rules and sizes: `MAP_SKY_ISLANDS.md` 17.4. It counts for **every** map |
| Setting | Settings → Controls (touch only), new row under "Move stick": **Sprint: Stick edge / Sprint button**. Default Stick edge. Key `FB_SprintMode` |
| Hint | With the button on, the sprint hint says "Drag up to the button to sprint" |

#### 15.2 Weapon dock with four weapons
- Order and desktop keys: **1 pistol, 2 rifle, 3 shotgun, 4 knife**, G grenade. The knife moves from key 3 to key 4. Q and the mouse wheel go through all owned weapons.
- Same card size as today. The dock grows by one card and stays centered.
- **Desktop:** all cards show, a missing gun is dimmed with "EMPTY", as today. **Touch:** a card for a gun you don't own is hidden, so there are 2 to 4 cards.
- Swap (touch) goes through pistol → rifle → shotgun → knife and skips what you don't own.
- When a gun is empty, you switch to the other big gun if it has ammo, otherwise to the pistol.
- Picking up a gun you don't own puts it in your hand. The "Swap gun" prompt is gone, because both fit.

#### 15.3 Flag carrier
- All weapon cards work. A rifle or shotgun card shows a small "SLOW" tag (32 px, `accent`) while you carry the flag.
- If `carrierCanUseBigGuns` is off, rifle and shotgun get the lock icon as today.
- **Drop flag, touch:** the Grenade button becomes DROP FLAG while you carry (flag icon, label "DROP", ring in `accent`). **Hold 0.4 s** [T]: a ring fills, then the flag drops. Letting go earlier does nothing. Same place and id as the Grenade button, so saved layouts keep working.
- **Drop flag, desktop:** hold **G** for 0.4 s. Prompt text while carrying: "Hold G to drop the flag", for the first 3 s and again after damage for 2 s.
- **In a buggy with mines or oil:** a short press uses the gadget, holding 0.4 s drops the flag (Claude, 2027-01-02, Rishi can change it).
- Toast after dropping: "FLAG DROPPED". The top banner goes away.

#### 15.4 Buggy health
| | For others | For the crew |
|---|---|---|
| Where | 40 px above the buggy on the screen | Bottom center, 16 px above the health bar |
| Size | 180 × 18, dark outline 4 | 452 × 36, buggy icon left, text "320 / 400" (32 px) |
| Color | `teamBlue` / `teamOrange` as seen by you (`TeamView`), `textDim` when empty | `success`, below 30% `danger` with a slow pulse |
| When | For 4 s after it was damaged, or while your crosshair is on it. Up to 60 m, never through walls | While you sit in it |
| Movement | White trail when it loses health, like the player bar | The same, plus a 0.25 s shake |

- **Gun heat, gunner only:** 452 × 14 bar right above the crew bar, `accent`, turning `danger` when overheated, with the text "GUN HOT" (32 px).
- The prompt is only "[E] Get out" / "Get out" again, without the percentage and the heat.
- Built in code like `DamageNumberOverlay` (own component, pooled, at most 6 bars). `GameHUD.prefab` is not changed for it.

#### 15.5 The rest
- Jetpack fuel display: section 16.
- Sign-in, `[SAVE MY PROGRESS]` and the gift popup: section 17.
- Sniper zoom on touch: section 18.

### 16. Jetpack fuel display (exact spec, 2027-01-02)
From `MAP_SKY_ISLANDS.md` 17.5, 17.6 and 18. Sizes are reference px, [T] values live in a settings asset. **Default** = my choice, Rishi can change it.
It shows only when your player has a jetpack (`PlayerJetpack.Local` is not empty). On every other map nothing changes.

Two numbers drive everything:
- `share` = `Fuel` ÷ `JetpackSettings.fuelSeconds`. Full tank = 1, full carrier tank = 0.5.
- `low` = `Fuel` ÷ `MaxFuel` is under `lowFuelFraction` (0.25).

#### 16.1 Fuel arc (PC and touch)
```
      |      \     ← top end of a full tank
      |       |
   ---+---     |   ← top end of a carrier's full tank (half as long)
      |       |
      |      /     ← the lower end never moves
```
| Part | Value |
|---|---|
| Place | Centered on the crosshair, on its right side, from 50° above to 50° below horizontal. A child of `CrosshairRoot`, so it hides together with the crosshair |
| Size | 142 × 142 image. The line is 10 wide, its middle is 64 from the center. The widest crosshair (firing) ends at 34, so they never touch |
| Full length | 100° for a normal tank, **50° for a carrier** (the lower half only) |
| Emptying | The **top end moves down**. The length is 100° × `share` |
| Background | The same arc in `outlineColor` at 55%, as long as your full tank is right now |
| Color | `text` at 85%. `accent` while the jetpack burns. `danger` when low |
| Low fuel | Also blinks: 0.2 s bright, 0.2 s at 35%. So color is never the only sign |
| Empty | One short click sound, and the background shakes once (4 px, 0.15 s) |
| Picking up the flag | The upper half disappears at once |
| Shows | When you leave the ground or the tank is not full. Fades in within 0.08 s |
| Hides | 0.4 s after you stand on the ground with a full tank. Fades out in 0.2 s |
| Never | Dead, at the cannon, on Results, with the scoreboard or pause open |

- This is the only exception to the rule "the HUD must never cover the center of the screen": thin, beside the crosshair, and only while you need it.
- No number and no word. The arc is enough, and there is no room for 32 px text.

#### 16.2 Ring on the Jump button (touch, when Jump can fly: `HoldJump` or `Both`)
| Part | Value |
|---|---|
| Size | 164 × 164 image around the 132 button, line about 11 wide, 6 px of air between them |
| Filling | Starts at 12 o'clock and runs clockwise, 360° × `share`. A carrier's full tank is half a ring |
| Color, low, empty | Same as the arc |
| Shows | Always on this map, at the same opacity as the button. Otherwise nobody would know that Jump can do more here. **Default** |
| Touches | None. The button keeps its place, its id `jump` and its touch area, so saved layouts work |

It is clear of Fire, Grenade and Swap in the default layout and in Claw (calculated). With `Stick` there is no ring.

#### 16.3 Move stick (touch, when the stick can fly: `Stick` or `Both`)
- While the **stick** keeps the jetpack burning, the sprint arrow (44 × 44) becomes a **flame** (`flameSprite`, `accent`) in the same place.
- Out of fuel: the arrow comes back in `textDim`. On the ground it is the normal sprint arrow again.

#### 16.4 Hints
| Where | Text | `UIStrings` name |
|---|---|---|
| Touch, `Both` | "Hold JUMP, or push\nto the edge to fly" | `flyHintBoth` |
| Touch, `HoldJump` | "Hold JUMP\nto fly" | `flyHintJump` |
| Touch, `Stick` | "Tap JUMP, then push\nto the edge to fly" | `flyHintStick` |
| PC | Toast on the first spawn on this map: "Hold SPACE in the air to fly" | `flyHintDesktop` |

- Same bubble as the other hints (360 × 104). Above Jump, with `Stick` above the move stick and only after the sprint hint is gone.
- It leaves for good after the first second of flying. Value 4 in `FB_TouchHintsShown`. PC uses the same value.
- The limit "only in the first 2 matches" does not count for it, because many players will see this map much later.

#### 16.5 New rows for the state table (7.8)
| State | Move | Fire | Jump | Grenade button | Swap | Context |
|---|---|---|---|---|---|---|
| In the air | ✓, the edge flies (`Stick`, `Both`) | ✓ | hold = fly (`HoldJump`, `Both`), drag turns the camera like Fire | section 18 | ✓ | if prompt |
| Out of fuel | ✓ | ✓ | ✓, does nothing in the air | section 18 | ✓ | if prompt |
| Cannon | aims | fires the cannon | hidden | hidden | hidden | `EXIT` |

Context labels on this map: `USE CANNON` and `EXIT`.

#### 16.6 Settings and code
- `UITheme`: `fuelArcSize` 142, `fuelArcDegrees` 100, `flameSprite`, `thinRingSprite`. `MobileControlsSettings`: `jumpFuelRingSize` 164.
- `thinRingSprite` is new: 256 × 256, outer radius 124, inner radius 106, made by `UIArtGenerator` like `Ring.png`. The old ring is too thick.
- One new component `JetpackFuelUI`, added by code like `DamageNumberOverlay`. `GameHUD.prefab` is not changed. Arc and ring are `Image` type Filled, Radial 360.
- Write `fillAmount` only when it changed by 0.5% or more. No garbage per frame, at most 2 more draw calls.

**Checks**
- [ ] Full, half, low and empty can be told apart on a phone at arm's length, also in a black and white screenshot.
- [ ] Taking the flag with a full tank: the arc is half as long at once. Losing it on the ground: full again after about 0.3 s.
- [ ] The arc never touches the crosshair or the hit marker while firing.
- [ ] Ruined Town and Desert Rally: no arc, no ring, no flame, no hint.

### 17. Optional sign-in (exact spec, 2027-01-02)
From `SHOP_ECONOMY.md` 8.5 and 9. Sizes are reference px. Needs the server (shop step 7). **Guests can play and earn everything, and nobody asks them to sign in.**

#### 17.1 When it exists
| Case | Shown |
|---|---|
| `EconomySettings.signInEnabled` (new field, starts off) is off, or coins are off | Nothing. The Account tab looks as today |
| Android with Google | Everything below |
| Web, PC, iPhone | Only the line "Your coins are saved for this install only." |

#### 17.2 Settings → Account
The card stays 1180 × 760. Positions are measured from the center of the card.
```
┌──────────────────────────────────────────────────────┐
│ Settings                                         [X] │
│ [Controls]   [Audio]   [Graphics]   [Account]        │
│ Player Name                                          │
│ [ Bandit                        ]   [  SAVE NAME  ]  │
│ ──────────────────────────────────────────────────── │
│ Your coins are saved for this install only.          │
│ [   SAVE MY PROGRESS   ]    (badge) Gift: 150 coins  │
│                                     + a badge        │
│                             [   DELETE MY DATA   ]   │
└──────────────────────────────────────────────────────┘
```
| Part | Center x, y | Size | Look |
|---|---|---|---|
| "Player Name" | −322, 164 | 440 × 40 | 32 px, `textDim`, left |
| Name field | −180, 76 | 724 × 120 (today 520 × 92) | `panelLight`, 40 px |
| `SAVE NAME` | 374, 76 | 336 × 120 (today 360 × 100) | `panelLight`. It is no longer the main button here |
| Line | 0, −8 | 1084 × 4 | `panelLight` |
| Status text | 0, −48 | 1084 × 44 | 32 px, left. Signed in: check icon 40 × 40 in front |
| **`SAVE MY PROGRESS`** | −262, −140 | 560 × 120 | `accent`, text `darkTextOnAccent` |
| Gift line | 292, −140 | 500 × 120 | Badge icon 88 × 88, then 2 lines of 32 px in `text`. Not a button |
| `DELETE MY DATA` | 322, −272 | 440 × 120 | `panelLight`, text `danger`. Rules: `SHOP_ECONOMY.md` 9. On the other side, so nobody hits it by mistake |

#### 17.3 States
| State | Status text | Button | Gift line |
|---|---|---|---|
| Guest | "Your coins are saved for this install only." (`textDim`) | `SAVE MY PROGRESS` | shown |
| Working | "Connecting to Google..." | dimmed 50%, "PLEASE WAIT" | shown |
| Signed in | ✓ "Your progress is saved with Google." (`success` icon, `text`) | hidden | hidden |
| Signed in, gift not delivered yet | The same, then "Your gift is on its way." | hidden | hidden |
| In a match | "You can sign in from the main menu." | dimmed 50% | hidden |

- **Why not in a match:** Google's window puts the game in the background, and Photon drops a player after about 10 s there.
- We never show the Google name, picture or mail address, and we don't save them.
- There is no "sign out". It would only lead to lost coins. **Default.**

#### 17.4 What happens after the press
| Result | Screen |
|---|---|
| Worked, gift not taken before | Gift popup (17.5) |
| Worked, gift already taken with this account | Toast "Progress saved" |
| Player closes Google's window | Nothing. Back to "Guest", **no message** |
| No internet | The existing "No internet" popup with `RETRY` and `CANCEL` |
| Google account already has progress (new phone) | Popup "SAVED PROGRESS FOUND", see below |
| No Google Play on this phone | Popup "NOT AVAILABLE": "Google Play is missing on this phone. You can keep playing as a guest." `[OK]` |
| Any other error, or no answer in 20 s [T] | Popup "COULD NOT SIGN IN": "Nothing was lost. You can try again any time." `[RETRY]` `[CLOSE]` |
| Signed in, but the gift failed | Toast "Progress saved". The game asks the server again at the next start, silently |
| Internet gone later | Stays "signed in". Coins show the last known number |

**SAVED PROGRESS FOUND** is the normal case on a new phone, not an error:
- Text: "This Google account already has coins and items. Load them? The {0} coins on this phone will be gone."
- `[LOAD]` (`accent`) loads the account, updates the menu and shows the toast "Progress loaded". `[KEEP MINE]` changes nothing, you stay a guest.
- The two are never added together. Otherwise every reinstall would bring free coins. **Default.**
- Bought items are not affected. They come back from Google Play by themselves.

All popups use `AppDialogs.ShowPopup` (card 940 × 540, buttons 360 × 120). The Android back button = the second button.

#### 17.5 Gift popup
Card 940 × 540 over `scrimColor`, same pop-in as other popups. Positions from the center of the card.

| Part | Center x, y | Size |
|---|---|---|
| Title "THANKS FOR SIGNING IN!" | 0, 178 | 844 × 96, heading font, 72 px, shrinks to 40 |
| Badge icon | −130, 44 | 160 × 160 |
| Coin icon and "+150" | 130, 44 | Icon 96 × 96, number 72 px in `accent` |
| Text "New badge + {0} coins" | 0, −72 | 40 px, `text` |
| `NICE!` | 0, −174 | 360 × 120, `accent` |

- Opens only **after the server has confirmed** the gift, and only in the main menu. Closing it, tapping `NICE!` and the back button all do the same.
- The coin pill counts up (`coinCountDuration`). Confetti: the free one.
- The badge is not put on by itself. It waits in SHOP → MINE. **Default.**
- Coins: new field `EconomySettings.signInGiftCoins` 150 [T]. Badge: new item, permanent number 22. Without its picture, leave `signInEnabled` off.

#### 17.6 Never nag guests
| Allowed | Not allowed |
|---|---|
| The one button in Settings → Account | A popup, toast or "!" that asks to sign in, anywhere |
| The sentence "Your coins are saved for this install only." | Scary words such as "You will lose everything!" |
| | A reminder after a match, in the shop, after a purchase or at the next start |
| | Closing a feature for guests |

**Google's own behaviour breaks this rule unless we stop it.** The Play Games plugin signs in by itself when the game starts and asks people without a profile to
[create one](https://developer.android.com/games/pgs/platform-authentication). So:
- Android manifest: `com.google.android.gms.games.SUPPRESS_GAME_PROFILE_CREATION` = `true`.
- Start the plugin only **after** the age question.
- Players who already use Play Games may still see Google's short welcome message. That alone never links an account. Only our button does.

**[CHECK] before building, shop step 7:** the same Google page says Play Games must not be a game's main account system and points to "Sign in with Google" instead.
`SHOP_ECONOMY.md` 8.5 plans Play Games. This screen fits both, only the code behind the button and Google's rules for the button's look differ.

#### 17.7 Texts (`UIStrings`)
`saveProgressButton` SAVE MY PROGRESS · `pleaseWait` PLEASE WAIT · `deleteDataButton` DELETE MY DATA · `progressLocal` Your coins are saved for this install only. ·
`progressConnecting` Connecting to Google... · `progressSaved` Your progress is saved with Google. · `giftOnItsWay` Your gift is on its way. ·
`signInMenuOnly` You can sign in from the main menu. · `giftLineFormat` Gift: {0} coins\n+ a badge · `progressSavedToast` Progress saved · `progressLoadedToast` Progress loaded ·
`progressFoundTitle` SAVED PROGRESS FOUND · `progressFoundFormat` (17.4) · `loadButton` LOAD · `keepMineButton` KEEP MINE · `signInFailedTitle` COULD NOT SIGN IN ·
`signInFailed` Nothing was lost. You can try again any time. · `signInUnavailableTitle` NOT AVAILABLE · `signInUnavailable` (17.4) ·
`giftTitle` THANKS FOR SIGNING IN! · `giftTextFormat` New badge + {0} coins · `niceButton` NICE!

**Checks**
- [ ] A guest plays 10 matches, opens the shop and restarts the game: nothing ever asks them to sign in.
- [ ] Closing Google's window leaves everything as it was, without a message.
- [ ] Reinstall, sign in, `LOAD`: coins and items are back, the gift does not come twice.
- [ ] `KEEP MINE`: coins unchanged, still a guest, the button still works.
- [ ] Flight mode before, during and after signing in: never a stuck "PLEASE WAIT".
- [ ] No Google window or message before the age question is answered.

### 18. Sniper zoom on touch (exact spec, 2027-01-02)
Sky Islands has a sniper, but no hand grenades (none on the map, and everyone starts with 0). So the **Grenade button becomes ZOOM** while the sniper is in your hand.

#### 18.1 One button, one meaning at a time
The first row that fits wins:

| # | Situation | The button is |
|---|---|---|
| 1 | Layout editor | GRENADE, as today |
| 2 | Dead, at the cannon or the mortar | Hidden |
| 3 | **You carry the flag** | **DROP FLAG** (15.3), whatever you hold |
| 4 | **Sniper in hand** | **ZOOM** |
| 5 | The map has hand grenades | GRENADE, as today |
| 6 | The map has none | Hidden (today it would be a dimmed "0") |

- **No clash with DROP FLAG, because a flag carrier can't zoom. On no platform.** A carrier should run, not camp with a sniper. They can still shoot it. **Default.**
- **When the meaning changes, the finger must lift first.** Taking the flag with a finger on ZOOM does not start dropping it, and holding DROP until the flag falls does not zoom.
- A carrier who taps the button by habit loses nothing, because dropping needs a 0.4 s hold.
- On a later map with both a sniper and hand grenades, ZOOM wins while the sniper is in your hand. Change the weapon to throw.
- Row 6 needs a new field `MapRules.handGrenades`, off on Sky Islands. No `MapRules` in the scene = on.

#### 18.2 The button
| Part | Value |
|---|---|
| Place, id | Grenade button, id `grenade`. Default (365, 300) from the lower right corner, in Claw under the left index finger. Saved layouts keep working |
| Size | 124 × 124. The touch area stays at least 120 × 120, also when it is drawn smaller |
| Off | `panel`, icon `zoomSprite` (magnifier, 55 × 55), label "ZOOM" in `text` |
| On | `accent`, icon and label in `darkTextOnAccent`, label "2.5x", full opacity |
| Tap | **Switches** zoom on or off, on touch-down. Not a hold, because the right thumb has to go back to Fire. **Default** |
| Drag | Turns the camera like the Fire button: same speed, no dead start |
| On a ladder | Dimmed 25% with the lock icon |

#### 18.3 While zoomed
| Topic | Rule |
|---|---|
| Picture | Field of view 60° → **26°** (2.5×, calculated) in 0.12 s, back in 0.10 s [T] |
| Camera | Moves forward until it is 0.5 m [T] behind the shoulder point (today 4.5 m), so your own body and hat are not in the way. The existing rule hides the body under 0.95 m. Walls are still checked |
| No scope mask | No black circle. It would cover the touch buttons and cost frame rate on cheap phones |
| Label | "2.5x", 32 px, `text`, 96 px under the crosshair |
| Turning | Look and Fire drag × 1 ÷ 2.5, so a swipe moves the picture as far as before |
| Moving | Walking only. The edge of the stick does **not** sprint and does not end the zoom |
| Flying | Allowed. The edge still flies. In the air the shot stays inaccurate (4°), so the crosshair opens |
| Aim assist | Unchanged: nothing beyond 35 m |
| After a shot | Stays zoomed |
| Sprint view (15.1) | Never together with zoom |

**Zoom ends by itself when you** change the weapon, run out of sniper ammo, take the flag, climb a ladder, use the cannon, die, open pause or the layout editor, lock the phone, or the match ends.

**PC:** hold the right mouse button. Same picture, same rules. **Default.**

#### 18.4 Settings, texts, code
- `WeaponSettings`: `zoomFactor` (1 = no zoom, sniper 2.5), `zoomInSeconds` 0.12, `zoomOutSeconds` 0.10, `zoomCameraDistance` 0.5.
- `UITheme.zoomSprite`: from game-icons.net (CC BY 3.0), add it to `docs/ASSETS.md`. `UIStrings`: `zoomButton` "ZOOM", `zoomOnFormat` "{0}x".
- `MobileInputState`: a zoom press next to the others. `ResetAll` also ends the zoom.
- `MobileControlsUI` decides the meaning (18.1) in **one** place, and DROP FLAG uses the same one. `GrenadeAimStickUI` is off while the button is not GRENADE.
- Not decided here: how many big guns fit in the dock on Sky Islands. The map has four (SMG, shotgun, sniper, launcher), 15.2 has room for two. Decide before map step 12.

**Checks**
- [ ] Sniper in hand, tap ZOOM, shoot twice, tap again: works with the right thumb alone.
- [ ] Take the flag with a finger on ZOOM: zoom ends, the flag is not dropped. Lift, hold 0.4 s: it drops.
- [ ] Drop the flag with the sniper in hand: the button is ZOOM again after the finger lifts.
- [ ] Change weapon, die, pause or lock the phone while zoomed: the picture is normal again every time.
- [ ] Without the sniper the button is gone on Sky Islands. On Ruined Town grenades work as before.
- [ ] Claw, Lefty and an old saved layout: ZOOM sits where Grenade was.

## Components (prefabs in Prefabs/UI/)
PrimaryButton, SecondaryButton, IconButton, Panel, Popup, Toast,
TeamBadge, PlayerCard, Stepper (− value +), Toggle, Dropdown,
CodeInput (5 boxes), FlagStatusIcon, KillFeedItem, OffscreenArrow,
Banner.

## Motion
- Button press: scale to 0.92 in 0.08s, bounce back.
- Panels: pop in (scale 0.8 → 1 with overshoot, 0.2s).
- Banners: slide in from the top, hold 2s, slide out.
- Use one small tween script of our own (no paid plugins).

## Rules
- All text strings go in one strings file/ScriptableObject
  (for localization later).
- No information conveyed by color alone (always add a shape or
  icon).
- The HUD must never cover the crosshair or the center of the
  screen.

## Build Order (Phase 8b)
1. UITheme + fonts + core components
2. HUD (score, timer, flag status, health, ammo)
3. Mobile controls
4. Main Menu → Matchmaking → Results
5. Private Room (create/join/lobby)
6. Respawn, mortar view, scoreboard, popups, settings