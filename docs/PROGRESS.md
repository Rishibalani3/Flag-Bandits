# PROGRESS — Flag Bandits

## Active session: YES — parallel run of 2027-01-02. Still open: web build. Lead: Claude Code, Opus 5.6. Rishi is testing `docs/TEST_LIST.md`

## Current Status

- Phase: 10 (Mobile). Rishi confirmed the phone-test fixes (frozen match, Leave, fire drag). Phone test of 2027-01-02: good, except that sprint is hard to notice and the ping is about 150 ms.
- Done: Phases 0–9 verified; Phase 10: lag, Quick Play, camera, touch controls, layout editor with presets, pop-ups, team colours, ping, player stats, 8v8 private rooms (tested in the editor, see the log).
- **Next up: Rishi tests the combined version, `docs/TEST_LIST.md`.** It is in the branch `phase10/maps-weapons-shop-online`, which Rishi merges into `main`. Not confirmed one by one in the phone test: internet off, Android back, layout editor dragging, frame rate, 8v8.
- Photon Fusion 2.1.3 imported (Assets/Photon/); App ID set in Fusion Hub; PhotonAppSettings gitignored.
- Unity version installed: 6000.3.29f1 (6.3 LTS) — keep team on 6000.3.29f1 per AGENTS.md
- Blockers: None! Note: HyperOS 3.0 blocks `adb install` (`INSTALL_FAILED_USER_RESTRICTED`) — fastest sideload is `adb push Builds\FlagBandits-test.apk /sdcard/Download/` and tap in File Manager.
- ~~Untracked: `Assets/Photon/FusionDemos/`, `Assets/Photon/FusionMenu/`~~ → gitignored.

## Next session

- Rishi tests `docs/TEST_LIST.md` on PC and phone. Then fix what he finds in a new branch.
- After that: Sky Islands bots (step 8) and weapons (12 to 14), Desert Rally magnet (step 8, optional), art and sound (`ART_AND_SOUND_PLAN.md`), cloud saving (shop step 7, needs a Unity Cloud project). Tool: Claude Code → Opus, High.
- Every phone needs the same APK. Newest, with everything of the parallel run: `C:\UnityBuilds\APKs\FlagBandits_2027-01-02_1923_2cd106b.apk`.
- Task: Phase 10 — add what Rishi finds in phone tests to "Phone test findings" below. **Log only, don't fix, until Rishi says so** (2026-12-31). All phones need the same APK. Optional leftovers of `UI_DESIGN.md` §7: Fixed move stick, base follows thumb, axis snap, aim assist setting, lock icons.
- Tool: Claude Code → Opus, High for lag or netcode issues; Antigravity → Flash, Medium for UI touch-ups.

## Phone test findings (log only, fix when Rishi says so)

<!-- - [ ] YYYY-MM-DD | what happened | where / how to repeat it | phone -->
- [ ] 2027-01-02 | Sprint is hard to notice: only the arrow was seen, no difference felt | Move stick past 80%. Everything below that is a walk, so most of the time you already sprint, and the camera does not react | Rishi's phone
- [ ] 2027-01-02 | Ping about 150 ms, steady | Same Wi-Fi as the laptop, which measured 82 ms on 2026-12-30. See Known Problems | Rishi's phone
- Everything else felt good (Rishi, 2027-01-02, assumed to be the APK `9b3ff9d`).

## Known Problems

- [ ] **Phone ping about 150 ms**, cause unknown. The APK uses the `in` server. To find out: compare phone and PC at the same moment, then try 5 GHz Wi-Fi and mobile data on the phone.
- [x] **Draw calls on Desert Rally:** 223 to 237 with 2 players, budget 150. First fix: make each buggy one mesh instead of 14 parts.
- [x] **Automatic guns fire slower at a low frame rate:** the mounted gun does 11 shots/s at 60 FPS and about 10 at 30 FPS (calculated) instead of 12.
- [x] **Bots don't dodge buggies.**
- [ ] **Bot difficulty needs a recheck:** players became faster on 2026-12-31, bots still run at 6.5 m/s.
- [x] **Joining a running Quick Play match is not controlled** (found by reading the code, not tested): rooms never close, so PLAY can put you into a match with seconds left. Two people joining at once can land in the same team. A team's only bot is removed even while it carries the flag. Fix: `docs/design/JOIN_RUNNING_MATCH.md`.
- [ ] **Photon refuses new version names:** after several different `AppVersion` names in one evening, every further new name got `InvalidAuthentication`, while known names still worked (seen 2027-01-02, exact limit unknown). Don't give every APK or test its own version name.
- [ ] **Photon disconnects:** the cause of the earlier drops (`DisconnectByServerReasonUnknown`) is unknown. If they come back, check the Photon dashboard.

## Open Questions

- Joining a running match: 8 defaults to confirm in `docs/design/JOIN_RUNNING_MATCH.md` section 12. Build it after the parallel run, because it changes files of two tracks.
- Sign-in: default is "Sign in with Google" instead of Google Play Games (checked on Google's pages, see `SHOP_ECONOMY.md` 8.5). Rishi to confirm before shop step 7.
- Sky Islands has four big guns, the weapon dock (`UI_DESIGN.md` 15.2) has room for two. Decide before map step 12.
- Art and sound: 6 decisions in `docs/design/ART_AND_SOUND_PLAN.md` section 5.
- Income target: how much a month, and by when, makes the game worth continuing? Decide before the soft launch. Rough middle case: $292 a month at 10,000 installs a month.

## Backlog — Combat Balance, Game Feel & Engagement

### Tools
- [ ] **Android builds:** on the PC with `.\tools\build-android.ps1`, on GitHub with a version tag (`docs/design/GITHUB_BUILD_GUIDE.md`, first release `v0.1.0`). Left: first run of the changed GitHub workflow, the test key secret (Rishi), installing a GitHub APK over a local one, the release key before the Play Store.
- [ ] **Old and new versions can meet in Quick Play:** proposal with a small network number in `GITHUB_BUILD_GUIDE.md` section 8, not built.

### Before Google Play
- [ ] **Names typed by players:** word filter, report and block, terms the player accepts.
- [ ] App icon, privacy policy button, real version number in the menu.
- [x] Unity statistics off (Rishi said yes, 2027-01-02). Check once with a build that Unity doesn't switch them on again.
- [ ] **Encrypt the game traffic** (Rishi said yes, 2027-01-02). The code is ready: `RoomSettings.encryptTraffic`. Rishi downloads Photon's **DatagramEncryption** plugin from https://www.photonengine.com/sdks#realtime (Photon sign-in), then it gets imported, switched on and tested on a phone. [CHECK] that it has Android arm64. Don't switch it on without the plugin.

### Rooms
- [x] **Team size per map (decided 2027-01-02):** Ruined Town at most 5v5, also in Private Rooms, other maps up to 8v8. Today `RoomSettings.maxTeamSize` is one value (8) for every map, so it has to become one per map. 16 players still need a frame-rate check on cheap phones.

### Rishi's requests, 2027-01-02
**[x] = built and tested in the editor, in the local branch `phase10/test-all`. Rishi has not tested it yet.**
All numbers are starting values for settings assets.
- [x] **Make sprint easy to notice:** slight camera zoom-out, dust at the feet, and a CoD-style sprint button that can be switched on in Settings (`UI_DESIGN.md` 15.1).
- [x] **Slower with a big gun in hand**, walking and sprinting. Pistol and knife always run at full speed, whatever else is carried. Bots follow the same rule.

  | In hand | Factor | Walk | Sprint |
  |---|---|---|---|
  | Pistol, knife | 1.00 | 6.0 | 9.0 |
  | Rifle | 0.94 | 5.6 | 8.5 |
  | Shotgun | 0.91 | 5.5 | 8.2 |
  | Rifle, while also carrying the shotgun | 0.94 × 0.95 | 5.4 | 8.0 |
  | Shotgun, while also carrying the rifle | 0.91 × 0.95 | 5.2 | 7.8 |

- [x] **Carry rifle and shotgun together:** 4 weapons (pistol, rifle, shotgun, knife) plus grenades. Today there is one slot for a big gun. Also changes: pickups, dropped weapons, Swap, the weapon dock, `BotLoadout`.
- [x] **Drop the flag on purpose**, so a carrier can fight. Needs a button. The player who dropped it can't take it again for 1.5 s (today 0.5 s for everyone). Own team touching it still sends it home, and it still returns after 10 s.
- [x] **Carrier weapons (decided 2027-01-02):** pistol or knife at 4.5 m/s, rifle 3.8, shotgun 3.7 (factor of the gun × 0.9). Never a sprint, no grenades. `CTFSettings.carrierCanUseBigGuns` turns the big guns off again. On Sky Islands a carrier in the air always moves at 4.5 m/s (section 18).
- [x] **Grenade damage 85 → 100**, so two grenades kill a full-health player (160 HP) if both land within about 1.1 m. At 85 it works only within 0.35 m.
- [ ] **Shotgun: keep as it is, check in a playtest.** It already fires 8 spreading pellets of 12 damage each. Calculated for a well-aimed shot: kills in 2 shots up to 4 m, 3 at 6 m, 4 at 8 m, 7 at 10 m. This matches Rishi's wish of 2 to 3, at most 4.
- [x] **Jetpack:** shorter range, faster refill (`MAP_SKY_ISLANDS.md` section 18).
- [x] **Buggy:** visible health, and the crew can be hit directly (`MAP_DESERT_RALLY.md` section 18).
- [ ] **Optional sign-in with a gift, unique names, Google age check** (`SHOP_ECONOMY.md` 8.5 and section 9).
- [x] **Coins from 110 s:** change `minSeconds` in `EconomySettings.asset` from 120 to 110.

### Combat & Balance (Rishi's notes — tune in Phase 9 / ScriptableObjects)
- [x] **Auto-healing (HP regen):** implemented in `HealthSettings.cs` + `NetworkHealth.cs` (`FixedUpdateNetwork`, State Authority). `HealthSettings_Player.asset`: `enableRegen: true`, `regenDelaySeconds: 4`, `regenRatePerSecond: 20`, `flagCarrierRegenMultiplier: 0.5`. Disabled on dummies (`HealthSettings_Dummy.asset`).
- [x] **Increase TTK / Player HP tuning:** raised `HealthSettings_Player.asset` `maxHealth` from `100` → `160` (Pistol: `5→8` shots close range, `1.0s→1.6s` TTK; Rifle: `7→10` shots; Shotgun: solid 2-shot close range).
- [x] **Weapon damage falloff with distance:** added `enableDamageFalloff`, `falloffStartDistance`, `falloffEndDistance`, `minDamageMultiplier`, and `EvaluateDamage(distance)` to `WeaponSettings.cs`; wired in both `PlayerShooter.cs` and `BotCombat.cs`. Tuned assets: Pistol `12–35m` (`0.45×` floor), Rifle `25–65m` (`0.65×`), Shotgun `6–20m` (`0.25×`), Melee off.
- [x] **Movement boost / unlimited booster:** evaluated — keep **unlimited sprint** on Ruined Town (`9 m/s` vs `6 m/s` walk; disabled for flag carriers at `4.5 m/s`). Do **not** add jetpack/unlimited air-boost globally (would break Ruined Town ladders/rooftops); jetpacks stay map-specific for Sky Islands (`MAP_SKY_ISLANDS.md`). Optional dash/cooldown can be added later if playtest feels slow.

### Game Feel & Juice (Immediate dopamine on every action)
- [x] **Floating damage numbers + headshot/crit pop:** added pooled `DamageNumberOverlay.cs` (auto-attached by `GameHudUI`), `HudEvents.OnDamageDealt`, white/gold crit pops (`>= 45` dmg or melee), and `UISoundEffects.PlayHitMarker(isCrit)` dink SFX.
- [x] **Kill streaks & multi-kill callouts:** added `KillStreakTracker.cs` (`DOUBLE KILL!`, `TRIPLE KILL!`, `BANDIT RAMPAGE!`, `3/5 KILL STREAK!`, `UNSTOPPABLE!`) with escalating kill-ding pitch.
- [x] **Micro screen shake / recoil & shell casings:** added `ThirdPersonCamera.AddShake` / `AddRecoil` (per-weapon kick + damage shake), brass shell casing ejection, and bullet impact sparks in `PlayerShooter.cs`.
- [ ] **Celebration emotes / victory poses + quick taunt pins:** cheap low-poly animations/emojis after captures and on the Results screen. (Deferred to art/polish pass.)
- [x] **Sound polish:** expanded `UISoundEffects.cs` with procedural fallbacks for hitmarker click, crit dink, escalating kill ding, per-weapon shot punch (Pistol/Rifle/Shotgun/Melee), low-HP heartbeat, and footsteps, respecting `SettingsStore` master/SFX volume.

### Retention & Progression Loops (Bring players back D1 / D7 / D30)
- [ ] **Fast onboarding (D1):** first 1–2 Quick Play matches gently bot-assisted so new players get early kills, captures, and a win right away; keep queue times short (<10s).
- [ ] **Daily & weekly quests:** 3 bite-sized missions (e.g. "Capture 2 flags", "Get 5 Rifle eliminations", "Lock 3 doors") resetting daily with XP + coins.
- [ ] **Login streak & post-match variable rewards:** small coin/XP payout every match, plus surprise bonus chest/cosmetic drop milestones every few wins.
- [ ] **Badges, player level & ranked ladder (D30):** visible mastery badges, seasonal rank tier (Bronze → Bandit King), and MVP/top-carrier callouts.
- [ ] **Social loops:** easy friend-room code sharing, rematch button with same lobby, clans/squads (post-MVP), and limited-time weekend modes ("Shotguns Only", "Low Gravity").

### Ethical Monetization (Non-P2W, per AGENTS.md)
- [ ] **Cosmetic-only shop:** bandit outfits, hats/masks, weapon skins, custom flag-trail/capture confetti effects, and emotes (identity, never power).
- [ ] **Seasonal Battle Pass:** free + paid track tied directly to daily quests & match XP (predictable, high-value progression).
- [ ] **Free-to-play cosmetic currency:** slow coin/bling earn rate so F2P players can still unlock cool skins and stay active.
- [ ] **Opt-in rewarded ads:** `2× COINS` on Results screen, reroll a daily quest, or free spin/bonus coins — never forced interstitials mid-flow.

## Decisions

- 2026-11-21: Game name = "Flag Bandits".
- 2026-11-21: Minimum 3 players total; uneven teams allowed. Max 5v5.
- 2026-11-21: Context system = AGENTS.md + docs/PROGRESS.md on GitHub.
- 2026-11-21: Unity CLI used for agent control of the editor.
- 2026-11-21: Unity 6000.3.29f1 (6.3 LTS) selected and installed.
- 2026-11-21: Rule: No raw .unity/.prefab text edits; use Unity CLI / Editor commands for scene and prefab manipulations.
- 2026-11-21: Netcode = Fusion 2 Shared Mode (WebGL/mobile first); Master Client authoritative for game state. Replaces host-authoritative rule.
- 2026-11-22: Photon FixedRegion set to "asia" so all local dev instances connect to the same cluster.
- 2026-11-23: Phase 2 Networking Core finalized with remote hit detection, visual damage/death reactions, and bottom health HUD.
- 2026-11-24: Phase 3 Step 3.1 completed: Team assignment (Team A Blue / Team B Red), team color materials, team-based base spawning, and team HUD badge.
- 2026-12-16: Ruined Town spec v2: mortar range 15–27 m, splash 3.5 m (flags/spawns unreachable); routes reclassified by measured length (street shortest, rooftops = high-ground/flank lane); ladders 3.5 m/s, carrier ×0.75, no shooting while climbing; doors lockable by either team, Master Client owned; 5 spawns per team.
- 2026-12-15: Reverted Unity version & packages from 6000.6.10f1 back to 6000.3.29f1 (6.3 LTS) per AGENTS.md; added `FindObjectsSortMode.None` to `FindObjectsByType` calls for 6000.3 compatibility.
- 2026-12-16: Phase 4b kept Ruined Town layout (Path A) for MVP; door lock/open state + visuals deferred to Phase 5 and final 3D meshes (ladders/buildings) to post-MVP art pass. `RuinedTownBlockoutBuilder` snaps `NavMeshLink` endpoints inward onto baked NavMesh polygons to account for `agentRadius = 0.5` margin.
- 2026-12-19: No character classes — all players spawn with identical stats and basic pistol; only picked-up weapons differentiate loadouts.
- 2026-12-19: Bots — Private Rooms let host toggle bots ON/OFF, choose bot count, and assign bots per team (Blue/Red). Quick Play fills to **even teams only** for now (full 5v5 auto-fill deferred; easy one-setting/function switch later).
- 2026-12-19: Solo Quick Play starts as 1v1 (human vs 1 bot); `BotSettings.minPlayersPerTeam = 1`. Replaces the 3-player minimum for Quick Play only; Private Rooms still need 3.
- 2026-12-19: Friendly fire is OFF for every weapon (guns, melee, grenades, mortar). Your own grenade/mortar still hurts you at 0.5×.

- 2026-12-19: Bot roles — bots defend with 40% of the team size, rounded down (`BotSettings.defenderShare`): none in 1v1/2v2, one in 3v3/4v4, two in 5v5. Bots use rifles and shotguns but not grenades for now.
- 2026-12-19: Bot teamwork applies only to teams of 3+ (`BotSettings.teamworkMinTeamSize`); 1v1 and 2v2 keep the old behavior. Attackers group up before midfield, bots escort their carrier (human or bot), aim 4° worse at any carrier on the move, and no longer prefer the carrier over closer enemies.

- 2026-12-29: Team B color is universally Red (`#F24040`, matching `FlagRedMat.mat`) across 3D and UI (`ORANGE` labels changed to `RED`). Internal field/GameObject names (`teamOrange`, `OrangeWing`, etc.) kept intact to preserve prefab references.
- 2026-12-31: Fire button drag = the same camera movement as a look swipe (CoD Mobile style). No rate stick, no edge turn. Players tune it with Settings → Controls → Fire drag. Replaces the hybrid stick of `UI_DESIGN.md` §7.4.
- 2026-12-29: Mobile Controls spec v2 (`UI_DESIGN.md` §7): Fire stick = touch-to-fire + 1:1 drag aim + edge-turn spin (replaces v1 pure rate stick); auto-sprint at ≥0.8 stick deflection (parity with desktop Shift); Reload button removed (no magazines) → Swap; grenade becomes an aim stick with cancel; touch aim assist Off/Light/Strong with LOS (never through walls); presets Thumbs/Claw/Lefty; layout stored side-relative (`FB_MobileLayout_v2`). Mobile control sizes/positions live in `MobileControlsSettings.asset` (AGENTS.md UI rule updated).
- 2026-12-29: Gitignored unused Photon sample folders (`Assets/Photon/FusionDemos/`, `Assets/Photon/FusionMenu/`). Removed `DevTestDummies` from `Map_RuinedTown.unity`.

- 2026-12-30: Private Rooms start with a minimum of 2 players (bots count), was 3 (Rishi).
- 2026-12-30: Every player sees their own team as Blue and the enemy as Red. Visual only, through `TeamView`; scores and netcode keep the real TeamA/TeamB (Rishi).
- 2026-12-30: Quick Play joins fixed-name rooms first (`QUICK-1`, `QUICK-2`), then random matching. Two clients pressing PLAY at the same instant were measured landing in separate rooms with random matching alone. A lone player waits 8 s before a bot match, 3 s once a second player is in.
- 2026-12-30: Photon region `asia` -> `in` (measured from Rishi's PC: 115 ms -> 82 ms) and send rate 16 -> 32 per second. Old APKs cannot meet new builds. Revisit the region before launching outside India.
- 2026-12-30: Mortar direct hit (within 1 m) leaves a full-health player on 1 HP; anyone already hurt dies. Falls off to 25 at the splash edge (Rishi).
- 2026-12-30: Touch aim assist is **pull-only on purpose** (with line of sight). Friction and tracking from `UI_DESIGN.md` 7.6 were left out because Rishi found the assist too strong. Ask Rishi before adding them.
- 2026-12-30: Layout editor: presets THUMBS / CLAW / LEFTY are one-tap buttons with UNDO (20 steps) instead of a dropdown with a confirm. Global controls opacity is still not built.
- 2026-12-30: Room size: Quick Play 5v5, Private Rooms up to 8v8 chosen by the host (Rishi). A Private Room closes itself while it is full for the chosen size.
- 2026-12-30: Launch money model accepted by Rishi: cosmetics at direct prices + opt-in rewarded ads, no paid currency; season pass only after soft launch. Decisions 3–13 in `docs/design/MONETIZATION_RESEARCH.md` are open.
- 2026-12-30: Player score = 100 kill, +50 if the victim carried a flag, 50 taking the enemy flag from its base, 300 capture (`CTFSettings`).
- 2027-01-02: Rishi started a parallel run: several sessions at once, each in its own worktree and branch, commits but no push and no merge. Rules in `docs/PARALLEL_RUN.md`.
- 2027-01-02: Players type their own names (Rishi), no generated-only names. So the game needs a word filter, report and block before it goes to Google Play (`docs/launch/PLAY_FORMS_ANSWERS.md` section 7, choice B).
- 2027-01-02: Play Store: a new, separate account that belongs to Rishi and Akshay together, created later (Rishi).
- 2027-01-02: The GitHub repository is public now, Rishi makes it private later. Free build minutes are limited then.
- 2027-01-02: The lead session combines all finished branches in the local branch `phase10/test-all`, so Rishi tests everything in one version. No push and no merge into `main` before that (Rishi).
- 2027-01-02: Flag carriers may hold every weapon, slower with a rifle or shotgun, and can drop the flag (Rishi). Replaces "basic gun only".
- 2027-01-02: Sprint on touch: the stick edge stays the default, a sprint button can be switched on in Settings (Rishi).
- 2027-01-02: A player who dies with rifle and shotgun drops both (Rishi).
- 2027-01-02: Desert Rally appears in Private Rooms once step 5 works. Quick Play stays on Ruined Town (Rishi). Replaces "out of all menus" of 2026-12-31.
- 2027-01-02: A shot at the driver of a buggy does half damage, the gunner takes full damage (Rishi).
- 2027-01-02: One Quick Play queue for everyone, and bots keep their BOT tag (Rishi). Special modes replace the normal one for a while instead of adding a queue.
- 2027-01-02: The free confetti and the bought capture effects stay as they are (Rishi).
- 2027-01-02: A match pays coins from 110 s instead of 120 s (Rishi). The asset still says 120.
- 2027-01-02: Ruined Town is 5v5 at most, also in Private Rooms. Other maps go up to 8v8 (Rishi). Replaces "Private Rooms up to 8v8" of 2026-12-30. Not in the code yet.
- 2027-01-02: Holding a rifle or shotgun makes you slower, pistol and knife never do (Rishi). Not built.
- 2027-01-02: Signing in stays optional; signing in gives a gift (Rishi). Not built.
- 2027-01-02: Rishi owns the Photon App ID for now. Shared accounts with Akshay (Photon, AdMob, Play Store) are discussed later. Settle who owns the Play Store account before creating it.
- 2027-01-02: Desert Rally step 4 approved: boost pads and roadkill feel good (Rishi, on PC).
- 2027-01-02: `AGENTS.md` now has the rule "coins and chests can never be bought", approved on 2026-12-31.
- 2027-01-01: Being run over is decided on the victim's own client, against the buggy as drawn there, so a jump over it works as it looks to the person who jumps. The driver sees the kill about 0.2 s after contact (measured at 108 ms ping).
- 2027-01-01: A dead player's rifle or shotgun drops with the ammo that was left, on every map (Rishi). It stays 15 s. Picked up automatically with no big gun or the same one, otherwise E to swap. The pistol, knife and grenades don't drop.
- 2026-12-31: Map 2 = Desert Rally, before Sky Islands. Section 16 of `MAP_DESERT_RALLY.md` answered (Rishi): foot rifle + shotgun pads, carrier may drive, crew dies with the buggy, empty buggies can be stolen, roadkill 160, all three hazards (magnet last), burning oil planned, hazard and explosive damage x1.6 for 160 HP, a third buggy per team in 8v8. The map stays out of all menus and phone builds until Rishi says so.
- 2026-12-30: Results screen: PLAY AGAIN is now REMATCH in the same room (restart delay 5 -> 10 s). Bots react slower and aim worse in a player's first 2 matches when they are the only human.

## Log (newest first)

<!-- Format:
### YYYY-MM-DD | Phase X — task | Author: ___ | Tool: ___ | Model: ___
- Done:
- Files changed:
- Bugs/Notes:
-->

### 2027-01-02 | Tools - GitHub build: fixes and guide | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: all outside actions pinned to commit ids, a Library cache that tag builds can read (saved only by runs on `main`, without private data), optional fixed test key (secret `ANDROID_DEBUG_KEYSTORE_B64`), licence files and keys ignored. New guide `docs/design/GITHUB_BUILD_GUIDE.md`. Web notes checked again for the merged code.
- Tested on the PC with made-up values: shell steps, key check, APK check, search for private values, actionlint and shellcheck. **The changed workflow has never run on GitHub.**
- Bugs/Notes: `v0.1.0` was signed with a key that is gone, so phones must uninstall it once.

### 2027-01-02 | Privacy settings | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: Unity hardware statistics, analytics start and engine diagnostics off. New switch `RoomSettings.encryptTraffic`, off for now.
- Files changed: `ProjectSettings.asset`, `UnityConnectSettings.asset`, `RoomSettings.cs`, `RoomManager.cs`
- Bugs/Notes: Compiled outside Unity only, not run in Unity and not in the APK `2cd106b`. The licence request file `Unity_v6000.3.29f1.alf` is deleted, but stays visible in the old history.

### 2027-01-02 | Parallel run - everything combined in one test version | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: combined 8 tracks in the local branch `phase10/test-all`: weapons, Desert Rally, jetpack, Sky Islands map, shop, joining a running match, web preparation, launch documents. Added the links between them: rings, updrafts and cannon on the real Sky Islands map, whales carry players, thinner Orchard, one button for dropping the flag (hold) and buggy gadgets (short press), Sky Islands in the private room list for testing.
- Tested in the editor, 0 console errors: Ruined Town 3v3 with bots (captures, both guns, carrier speeds, drop and block), Desert Rally (buggy, mines with the flag, bars), Sky Islands (flight with and without the flag, whale ride, updraft, falling), age question, menu, private room on two maps, Quick Play, results, shop opens.
- Bugs/Notes: Not tested in the combined version: phone, two real players, 8v8, the layout editor. Porch → Root with the flag lands only just. New synced data, so every phone needs the same new APK.

### 2027-01-02 | Weapons and feel | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: big guns slow you down, grenades do 100 damage, exact fire rate at any frame rate, sprint zoom-out and dust, rifle and shotgun together (keys 1 to 4, both drop on death), every weapon for flag carriers, drop the flag (hold G or the Grenade button), sprint button with a row in Settings > Controls (default: Stick edge).
- Tested: speeds, 30 and 60 FPS, simulated touch, three layouts, 4v4 bots, two connections (late join, drop and take, both guns on death, host leaves after a drop).
- Bugs/Notes: Bots carry one big gun. A carrier who picks up a gun keeps the old one in hand. The fire rate check on the victim's side from `AGENTS.md` does not exist in the code. Not tested: phone, layout editor while carrying the flag, two-grenade kill.

### 2027-01-02 | Map 2 - Desert Rally steps 5 to 7 (mortar, riding bots, worm, gadgets) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: draw calls with 2 players 131-236 -> 62-84 (8v8 at most 130), driver takes half damage, health bars, Skull mortar, bots ride and dodge, team size per map, worm, rockets, mines, oil and burning oil.
- Tested: two connections, 8v8 and 5v5 with bots, 10 train passes, Quick Play on Ruined Town.
- Bugs/Notes: In 8v8, bots alone took no flag in 6 minutes. When a remote driver dies, the buggy can jump about 5 m on the host's screen. Not tested: phone, gadget button on touch. Left: magnet (step 8).

### 2027-01-02 | Map 3 - Sky Islands (steps 1 to 7, 10, 11, 15, whales) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6, Sonnet 5.6
- Done: jetpack with 6 m/s limit and fast refill, touch flying, greybox map, Cracker Bridge, two whales, falling kills, flames and fuel display, balloon flag, updrafts, rings, anti-air cannon.
- Tested: every hop measured, 22 of 22 flights without and 19 of 22 with the flag before the Orchard fix, two connections for bridge and whales, 122 draw calls at worst with one player.
- Bugs/Notes: No bots on this map yet (step 8). SMG, sniper and launcher are only marker plates. Not tested: phone, cannon and balloon flag with two real players.

### 2027-01-02 | Shop steps 4 and 5 | Author: Rishi | Tool: Claude Code | Model: Sonnet 5.6
- Done: coins pay from 110 s. Shop, item preview, coin pill, daily quests, weekly gift, Bandit Chest, welcome gift, editor test clock. All switches still off.
- Tested: 54 rule checks, 21 items within the limits, simulated touch at 16:9 and 20:9, a paid match, a match with coins off.
- Bugs/Notes: New item shapes are placeholders. Your own hat hides when the camera is within 2.5 m. A match under 110 s pays nothing. After "Setup Menus", age question and shop are set up again by themselves.

### 2027-01-02 | Join a running match | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: PLAY joins running Quick Play matches on purpose. The host gives team and spawn spot, the room closes for the last 60 s and opens on Results, a bot makes room (never the one with the flag), short late joins don't count in the profile. The room state now lives during the match (`NetworkRoomState.Active`).
- Tested: Windows test build with 2 to 4 real connections, 33 joins, usually 2.3 s from PLAY to walking.
- Bugs/Notes: Not tested: phones, Desert Rally, a full 5v5. Next: step 6, two phones and the PC.

### 2027-01-02 | Launch documents and build tools | Author: Rishi | Tool: Claude Code | Model: Sonnet 5.6
- Done: Play checklist, form answers, privacy policy draft, closed beta plan, analytics plan, signing key guide in `docs/launch/`. `tools/watch-main.ps1` builds new commits on `main` by itself, **not switched on**.
- Bugs/Notes: Before the first Play upload: no app icon, no privacy policy button, menu always says v0.1, typed player names are shown to others, Unity `submitAnalytics` is on, game traffic is not encrypted.

### 2027-01-02 | Docs - Rishi's playtest feedback and requests | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: logged the phone test, the Desert Rally and jetpack playtests, known problems, decisions and new requests. Exact UI spec for the new buttons and bars. Rules and two scripts for the parallel run (`tools/unity-slot.ps1`, `tools/setup-worktree.ps1`). No game code or settings changed.
- Checked in the code for it: sprint, weapon and grenade values, ping display, buggy seats, jetpack. Shotgun, grenade and jetpack distances are calculated, not measured in the game.
- Files changed: `PROGRESS.md`, `AGENTS.md` (team size per map, coin rule), `UI_DESIGN.md` (section 15), `MAP_DESERT_RALLY.md` (18), `MAP_SKY_ISLANDS.md` (18), `MAP_RUINED_TOWN.md`, `SHOP_ECONOMY.md` (1, 5.1, 8, 9, 14)
- Bugs/Notes: The mortar Rishi tried on Desert Rally is only a placeholder block. It comes with step 5.

### 2027-01-02 | Tools — GitHub Actions tag-release APK workflow | Author: Rishi | Tool: Antigravity
- Done: Added `.github/workflows/android-release.yml` (Unity `6000.3.29f1` Android APK build on `v*` tag push or manual dispatch, LFS checkout, `containerRegistryImageVersion: 4`, `AndroidApiLevel35`, `AndroidManifest.xml` + `lib/arm64-v8a/libil2cpp.so` APK check, artifact upload, and GitHub Release attachment) plus `tools/CIPhotonSetup.cs` pre-build Photon config guard. Updated `docs/design/ANDROID_BUILD_PIPELINE.md` §7.
- Tested: Validated workflow YAML via PyYAML (`yaml.safe_load`) and compile-checked `tools/CIPhotonSetup.cs` with Unity `6000.3.29f1` Roslyn against `Assembly-CSharp-Editor` / Fusion DLLs (`CompileExit=0`). Not yet tested: live GitHub Actions workflow run (needs GitHub Secrets configured and a tag push).
- Files changed: `.github/workflows/android-release.yml`, `tools/CIPhotonSetup.cs`, `docs/design/ANDROID_BUILD_PIPELINE.md`, `docs/PROGRESS.md`
- Bugs/Notes: Debug-signed sideload APK for GitHub Releases (no Play Store keystore). Photon `AppIdFusion` + free Unity Personal license (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) stay out of git via GitHub Repository Secrets. Region fallback defaults to `in`.

### 2027-01-02 | Tools - APK build guide and small script fix | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: `ANDROID_BUILD_PIPELINE.md` starts with a quick guide (who does what, commands, where things are, problems) and matches the scripts again. `build-android.ps1` copies the newest APK to the phone when a commit has more than one.
- Tested: the choice with dummy files, and a real run for `1c37d63` that found its APK and did not build. Not tested: copying to a real phone.
- Files changed: `docs/design/ANDROID_BUILD_PIPELINE.md`, `tools/build-android.ps1`

### 2027-01-02 | Shop step 3 - hats, wrap, effect, badge online | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: 5 test items (Cooking Pot, Straw Hat, Sandstorm wrap, Coin Shower, Raccoon Paw) seen by everyone: hat on the head, wrap on all weapons, effect at the scorer's flag stand, badge in the lobby, on the scoreboard and on Results. Bots wear random common items. Nothing shows while `coinsEnabled` is off.
- How: `NetworkPlayer` syncs one number for the four slots, unknown items show the standard look. Items in `Settings/Cosmetics/`, limits and prices in `CosmeticCatalog.asset`. "Flag Bandits > Setup Cosmetics" adds missing parts (safe to run again), "Check Cosmetics" measures the fairness limits.
- Tested in the editor: two connections over the real server (late join, change during the match about 0.2 s, unknown items, effects of both teams, death and respawn), camera, carried flag (21 cm gap), buggy, teams at 50 m, Results and rematch on Ruined Town and Desert Rally, a normal match with coins off, 0 errors.
- Files changed: new `PlayerCosmetics`, `CosmeticCatalog`, `CosmeticItem`, `CosmeticLoadout`, `EquipmentStore`, `CaptureEffectPlayer`, `ScoreboardBadges`, `CosmeticsSetup`, `CosmeticsChecker`, `HatShapes`; `Player.prefab`, `Bot.prefab`, `PlayerCard.prefab`, `NetworkPlayer`, `NetworkBot`, `NetworkMatchManager`, `NetworkRoomState`, `RoomModels`, `WeaponVisuals`, `GameHudUI`, `UIPlayerCard`, `ScoreboardOverlayUI` and others
- Bugs/Notes: New synced data, so every phone needs the same new APK. Not tested: phone, two real devices, 8v8 frame rate and draw calls. The buggy's gun can pass through the driver's hat (looks only). Item numbers are permanent: 1-12 coin items, 13-17 money items, 18-20 Supporter Pack, 21 Rookie badge.

### 2027-01-02 | Shop step 2 - match coins | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: finished matches pay coins (finish, win or draw, flags, 400 a day), saved on the device for development only. Results shows the breakdown or why nothing was paid. Values in `EconomySettings.asset`. Players see no coins yet; "Flag Bandits > Testing > Show Coins In Editor" shows them in the editor only.
- Tested: 19 rule checks outside Unity; in the editor win, loss, draw, idle, late joiner, daily cap, same match twice, restart, 0 errors.
- Files changed: new `EconomyService`, `LocalBackend`, `MatchCoinRules`, `MatchRewardReporter` and others in `Scripts/Economy/`, `MatchCoinsPill`, `EconomyTestMenu`; `PlayerStats`, `ResultsOverlayUI`, `EconomySettings`, `UIStrings`, `UITheme`
- Bugs/Notes: Open question for Rishi: a 2-minute match counts as 119.97 s and pays nothing under the 120 s rule; 110 s would fix it. Not tested: phone, touch, Private Room.

### 2027-01-01 | Shop step 1 - age question | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: after the splash the game asks for birth month and year. Under 13 is blocked for 30 days, everyone else is asked once. Only the age band and the day of a block are saved. Values in `AgeGateSettings.asset`, texts in `UIStrings.asset`.
- Tested: 17 rule checks outside Unity; in the editor all age cases of SHOP_ECONOMY.md section 13, restart while blocked, retry after 30 days, back button, Quick Play afterwards, 0 errors.
- Files changed: new `AgeGate`, `AgeRules`, `AgeGateSettings`, `AgeGateUI`, `AgeGateSetup`; `MenuController`, `UIStrings`, `EconomyLocator`, `MainMenuCanvas.prefab`
- Bugs/Notes: Not tested on a phone or in WebGL. After "Setup Menus" or "Setup Private Room UI", run "Setup Age Question" again. Check before release: `submitAnalytics` (hardware statistics) is on in ProjectSettings.

### 2027-01-01 | Shop step 0 - hide fake coins | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: Results hides the coins pill and the ad button while `EconomySettings.coinsEnabled` is off. The ad button also needs `adsEnabled`.
- Tested in the editor: Quick Play on Ruined Town, Results layout, rematch, all four switch combinations, 0 errors.
- Files changed: new `EconomySettings`, `EconomyLocator` and their assets; `ResultsOverlayUI` (commit a39483e)

### 2027-01-01 | Map 2 - Desert Rally step 4 (boost pads, mounted gun, roadkill) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Boost pads on both highway halves: 26 m/s for 1.2 s (22 with the flag), full throttle by itself. Braking or a crash ends it. Flames and a placeholder sound.
  2. Mounted gun: the gunner fires it instead of their own weapons, except the flag carrier (pistol). It overheats after 48 shots, then locks for 2.5 s. The barrel glows; heat and buggy health show in the "Get out" prompt.
  3. Roadkill: from 9 m/s a buggy kills enemies it hits. Teammates are safe, empty buggies are harmless.
- Tested in the editor: 20 of 20 jumps with random speed and angle, half with the flag; no pad = falls. 10 roadkill cases, a real player standing, walking and jumping. Gun damage, heat, flag, getting out and in, own buggy. Two connections on one PC at 108 ms. All four normal weapons on Ruined Town. No errors from the game.
- Files changed: new `BoostPad`, `MountedGun`, `Roadkill`, `WeaponSettings_VehicleMG.asset`; `NetworkBuggy`, `VehicleMotor`, `VehicleRider`, `VehicleSettings`, `PlayerShooter`, `WeaponLoadout`, `WeaponSettings`, `WeaponType`, `NetworkShooter`, `UISoundEffects`, `VehicleSetup`, `DesertRallyBlockoutBuilder`, `Buggy.prefab`, `Map_DesertRally.unity`
- Bugs/Notes: New synced data, so every phone needs the same new APK. Not tested: phone, touch, two people in one buggy, 8v8. **All automatic guns fire slower at a low frame rate** (a shot waits for the next frame): the mounted gun does 11 shots/s at 60 FPS instead of 12, about 10 at 30 FPS by calculation. Bots don't dodge buggies.
- Retest 2027-01-02, together with shop steps 1 and 2: 13 of 13 checks passed (also the real way in and out, shooting during a jump, a wreck with the flag, a new round during a boost). **Draw calls are over budget:** 223 to 237 in the editor with the Mobile quality level and only 2 players (budget 150). The 4 buggies cost about 42, the UI about 31.

### 2027-01-01 | Weapons dropped on death | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: a dead player's or bot's rifle or shotgun lies on the ground for 15 s with its ammo and blinks for the last 3 s. At most 10 at once, gone in a new round. Bots use them too. Numbers in `PickupSettings.asset` (`dropWeaponOnDeath` turns it off).
- Tested in the editor on both maps: 8 rules, bots, a second connection, dying in a buggy, 6 bots fighting, 0 errors.
- Files changed: new `WeaponDrops.cs`; `NetworkPickup`, `PickupSettings`, `WeaponLoadout`, `BotLoadout`, `NetworkBot`, `NetworkPlayer`, `NetworkBootstrap`
- Bugs/Notes: New synced data, so every phone needs the same new APK. Not tested: phone (the touch button says "Swap gun"), a second real player dying.

### 2026-12-31 | Map 2 - Desert Rally step 3 (buggies) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Two-seat buggy (`Scripts/Vehicles/`, `Buggy.prefab`): E or the touch action button to get in and out, W/S gas and brake, A/D steer (the move stick on touch). 18 m/s, 13.5 with the flag aboard. Numbers in `VehicleSettings.asset`.
  2. 400 HP. A wreck kills everyone inside, drops the flag and comes back to its bay after 20 s. Left alone, it returns after 25 s. The train destroys it.
  3. 2 bays per team, a third one in 8v8. Buggies can't reach the flags or the spawn shed.
  4. The driver's client owns the buggy, the Master Client owns it while nobody drives.
  5. After Rishi's first drive ("feels good"): the camera swings to the front in 0.4 s when getting in (`VehicleSettings.faceFrontSeconds`).
- Tested in the editor: speed, turning, walls, ramp, jump at 4 speeds, getting in and out, flag, wreck, train, new round, gunner shots, two connections (128 ms behind, ownership swap about 0.3 s, driver quits the game), 6 bots walk around parked buggies.
- Files changed: new `Vehicles/` scripts, `VehicleSetup`, `Buggy.prefab`, `VehicleSettings.asset`, `M_Buggy.mat`; `Player.prefab` (+`VehicleRider`), `NetworkPlayer`, `NetworkBootstrap`, `PlayerMovement`, `PlayerShooter`, `WeaponLoadout`, `ThirdPersonCamera`, `TrainHazard`, `DesertRallyBlockoutBuilder`, `Map_DesertRally.unity`
- Bugs/Notes: New synced data, so every phone needs the same new APK. Not tested: phone, touch driving feel, two real players in one buggy, 8v8 bays. No sounds, speed or health display yet: that needs a `UI_DESIGN.md` section first. No roadkill yet: buggies pass through players.

### 2026-12-31 | Map 2 - Desert Rally step 2 (train) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. `MapClock`: seconds since the round started, the same for everyone, from one synced number (`NetworkMatchManager.RoundStartTick`). Sky Islands' whales can use it too.
  2. Train every 40 s, first at 25 s, alternating direction, with bells, lights, horn and rumble (placeholder sounds made in code). It kills players on the track, the kill feed says "Train", and carriers drop the flag. Numbers in `TrainSettings.asset`.
  3. Bots wait at the edge of the track until the train has passed (`TrainCrossingLink`, `BotMotor`).
- Tested in the editor: timetable equals the spec, 6 hit cases (track, tunnel wall, niche, beside the track, on the Skull, carrier), 6 bots with 9 trains and 14 crossings and no train deaths, two connections at most 0.39 m apart, clock survives the host leaving.
- Files changed: new `MapClock`, `MapTrain`, `Train*` scripts, `TrainSettings.asset`, `M_Signal.mat`; `NetworkMatchManager`, `NetworkHealth`, `BotMotor`, `DesertRallyBlockoutBuilder`, `Map_DesertRally.unity`
- Bugs/Notes: `NetworkMatchManager` has a new synced value, so every phone needs the same new APK. Not tested on a phone or between two devices. Bots can't pick up a flag lying in the middle of the track (returns after 10 s).

### 2026-12-31 | Map 2 - Desert Rally step 1 (greybox) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Spec v1.1: 8 questions answered, brought up to date with the game (160 HP, Red team, 8v8, touch sprint).
  2. New builder `DesertRallyBlockoutBuilder.cs` (menu Flag Bandits -> Build Desert Rally Blockout) and scene `Map_DesertRally.unity`: bases, flags, spawns, 4 weapon pads, 2 ladders per side, NavMesh, track crossings for bots.
  3. Checked in the editor: 0 console errors, both halves mirror exactly, 9 of 9 spawn spots per team clear, routes 155 / 178 / 185 / 183 m, all standing room reaches the base, all 4 ladders climbed, one bot per team did a full flag run, 5v5 bots at 60 FPS (PC).
  4. After Rishi's first playtest: spawn shed roof 3 -> 4.5 m and doorways 2 x 2.4 -> 3.5 x 4.5 m, because the camera was squeezed. All checks repeated, 0 errors.
- Files changed: `DesertRallyBlockoutBuilder.cs`, `Map_DesertRally.unity` + NavMesh folder, `M_Sand.mat`, `MAP_DESERT_RALLY.md`
- Bugs/Notes: Rishi walked the whole map for 5 minutes and approved the size for 5v5 and 8v8. Not in Build Settings or RoomSettings on purpose. Not tested: phone, two real players, draw calls. In big teams, the spare spawn spot on the highway side (6th player or 4th bot) can be seen from the highway.

### 2026-12-31 | Phase 10 — Player speed and ladder prompt fix | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Players now move at the speeds in PlayerSettings: walk 6.0 (was about 4.5), sprint 9.0, flag carrier 4.5 m/s. Cause: between network ticks Fusion draws the player at an older, smoothed position, and the CharacterController started the next step from there. `Physics.SyncTransforms()` before each networked step fixes it.
  2. "Climb ladder" shows only at ladders: the check now looks only at `LadderZone` triggers on the `Ladder` layer.
  3. Measured in Play mode on Ruined Town and Desert Rally: speeds, jump 1.67 m, all 12 ladders climbed, prompt right at 158 spots, 0 console errors.
- Files changed: `PlayerMovement.cs`
- Bugs/Notes: Not tested on a phone, with a second real player, or on ramps. Bots run at 6.5 m/s, so a walking player is now nearly as fast and a sprinting one faster: check bot difficulty and route times. Phone builds made before this fix still have the slow movement.

### 2026-12-31 | Tools — One-command Android build | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done: `tools/build-android.ps1` + `tools/AndroidBuild.cs` build the newest pushed commit in a second copy (`C:\UnityBuilds\FlagBandits`), so Unity stays usable. APKs go to `C:\UnityBuilds\APKs`, named by date and commit; version code = commit count; Windows alert when done or failed.
- Tested: real build of `1c37d63` (41.9 MB, correct version and Photon settings), repeat run, broken code (stops in 25 s and names the line), damaged or old APK, second build at the same time, low memory, unknown commit.
- Bugs/Notes: Copying to a phone not tested with a real phone, and this APK was not installed anywhere. Needs about 3 GB of free memory next to an open Unity. Only builds pushed code.

### 2026-12-31 | Phase 10 — Touch sprint, grenade aim, opacity, labels, hints | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. **Touch sprint:** pushing the move stick to 80% sprints, coming back under 70% stops it. The ring turns yellow with an arrow. Flag carriers still cannot sprint.
  2. **Grenade button aims** (`GrenadeAimStickUI.cs`): quick tap throws, hold or drag shows the arc and turns the camera like the Fire button, letting go on the red X keeps the grenade.
  3. **Controls opacity** 20–100% in the layout editor (match and main menu), saved with the layout, works with UNDO/RESET/CANCEL.
  4. **Action button** uses the short touch labels. Fixed two labels that would have shown a button that does nothing (pickups, doors already locked).
  5. **First-match hints** (`TouchHintsUI.cs`): how to shoot and how to sprint; each goes away once done.
  6. Locking the phone or pulling the notification shade lets go of all controls (no stuck fire or walking).
- Tested in the editor with a simulated touchscreen in a Quick Play match: all of the above. A single movement step gives walk 6.00, sprint 9.00, carrier 4.50 m/s, **but real speed in a live match is about 25% lower** (fixed the same day, see "Player speed and ladder prompt fix"). A grenade drag turns the camera exactly as far as a look swipe.
- Files changed: Scripts under UI/Mobile, Player, Gameplay (`NetworkDoor`, `NetworkPickup`), `HudEvents.cs`, `UIStrings`, `MobileControlsSettings`, UI_DESIGN.md
- Bugs/Notes: APK built 2026-12-31 18:29 (`Builds/FlagBandits-test.apk`, 43.9 MB, succeeded in 10 min 20 s, not yet copied to a phone). Not tested on a phone yet.

### 2026-12-31 | Phase 10 — Merge mobile controls v2 (main) into the current work | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Main (v2, `AimStickUI`) and this branch had two different touch control systems. Kept this branch's phone-tested one, per the 2026-12-30/31 decisions.
  2. Kept from v2: jump buffer 0.12 s, coyote time 0.10 s, `mobileLabel` on prompts (`HudEvents`, door, mortar, pickup; not shown by the UI yet).
  3. Dropped from v2 (still in commit `ad52c3f`): `AimStickUI`, its `MobileControlsSettings`/`MobileControlsSetup`, friction/tracking aim assist, red crosshair on enemies, touch auto-sprint, first-match hints, controls opacity, grenade aim stick.
  4. `.utmp/` (generated Android build files) is now gitignored.
- Bugs/Notes: touch players have **no sprint** until auto-sprint (`UI_DESIGN.md` 7.3) is rebuilt. Jump buffer/coyote time not play-tested together with this branch.

### 2026-12-31 | Phase 10 — Fire drag follows the thumb | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Rishi rejected the capped rate stick. The version he liked was `AimStickUI` on `phase10/mobile-controls-v2` (1:1 drag, bad only at the edge because of its edge turn).
  2. `FireAimJoystickUI.cs` now sends its drag as a normal look swipe; ring, knob, dead zone and speed curve removed. No drag threshold, so small corrections count from the first pixel.
  3. New Settings → Controls → **Fire drag** slider (touch only, 0.3–2.0×, 1.0 = same as a swipe).
- Tested in the editor with a simulated touchscreen: 400 px look swipe 36.0°, 400 px fire drag 36.0°; 0° extra turn while the finger rests, also at the screen edge.
- Bugs/Notes: feel on the phone not tested yet. Dragging the Fire button while using the mortar now moves its target (as in spec 7.8); not tested.

### 2026-12-30 | Phase 10 — Phone test fixes: frozen match, Leave, fire drag | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. **"Crash" + Leave not working:** the phone log shows no app crash. The match froze because `NetworkRunner` sat on the `RoomManager` GameObject, and Fusion destroys the runner's GameObject when a session ends or drops. `RoomManager` died with it: no pop-up, LEAVE did nothing. The runner now lives on its own object (`RoomNetworkRunner`). **Never put a NetworkRunner on a manager object.**
  2. Failed connects retry silently (`RoomSettings.connectRetries` 2, 1 s apart). LEAVE always loads the Lobby, even if the shutdown fails.
  3. **Fire drag:** small drags use the original v1 curve again, far drags are limited to 75 °/s (`MobileControlsSettings.stickMaxTurnSpeed`; was 176, then 110).
  4. Checked in the editor: play/leave twice, forced drop mid-match (menu + "Connection lost"), failed connect recovers by itself.
- Files changed: `RoomManager.cs`, `RoomSettings.cs/.asset`, `GameHudUI.cs`, `MobileControlsSettings.cs/.asset`, `ThirdPersonCamera.cs`, `UI_DESIGN.md` 7.4
- Bugs/Notes: Why Photon dropped the connection is not known (`DisconnectByServerReasonUnknown`; seen twice in the editor, not reproducible on demand). If drops are frequent on phones, check the Photon dashboard. Rishi approved the new layout editor UI on the phone.

### 2026-12-30 | Phase 10 — Lag, Quick Play, mobile UX and pop-ups | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. **Lag:** region `in`, 32 sends/s (`NetworkProjectConfig.fusion`). Measured remote-player delay on Rishi's PC with two test clients: 312 ms (asia, 16/s) -> 189 ms (in, 32/s).
  2. **Quick Play:** shared room names, longer solo wait, cancel/leave race fixed. Verified with 2 editor players pressing PLAY at the same instant: same room, opposite teams, no bot.
  3. **Root causes found:** `RoomManager.settings` was not linked in `Lobby.unity`, so `RoomSettings.asset` was never used; `UITheme.LoadFallback()` returned null in builds (now `Resources/UIThemeLocator.asset`).
  4. **Camera:** sweeps head -> shoulder -> back, no minimum distance, near clip 0.1. 5,208 near-wall views checked on the map, 0 inside a wall. Starts facing the way the player faces.
  5. **Controls:** slower fire-stick turning, subtle pull-only aim assist, SWAP replaces RLD, spec 7.2 button positions, layout editor fixed + presets/undo/grid, also in Settings.
  6. **UI:** own team always blue, ping on HUD and scoreboard, no-internet/retry and other friendly pop-ups, join/leave toasts, back button, name/code/start validation, decluttered HUD, pause and matchmaking screens.
  7. **Gameplay:** mortar direct hit = 159 of 160 HP, rematch in the same room, easier bots for the first 2 matches.
  8. **Phone scaling (main cause of the cramped UI):** canvases used match 0.5, which cost 20:9 phones about 10% of the height, so panels overlapped. Now `Expand` (`UITheme.ApplyCanvasScaler`, both UI prefabs). Lobby host settings re-laid in 3 rows; symbols missing from the fonts removed.
  9. **8v8 private rooms**, checked with 1 human + 15 bots: all spawn slots clear, 60 FPS on PC. Late joiners and simultaneous loads get their own spawn slot.
  10. **Player stats** (`PlayerStats.cs` on Player and Bot): score, kills, deaths, captures, flags taken, synced to all. Scoreboard, results (MVP + YOU) and Profile totals (this device only). Points in `CTFSettings`.
  11. Monetization research: `docs/design/MONETIZATION_RESEARCH.md` (13 decisions for Rishi at the end).
- Files changed: Scripts under Network, Player, Gameplay, Bots, Combat, UI; `Lobby.unity`, `GameHUD.prefab`, `MainMenuCanvas.prefab`, settings assets, AGENTS.md, UI_DESIGN.md
- Bugs/Notes: Final APK built (43.9 MB, 0 errors) and copied to the phone's Downloads. At session close the phone still had the 2026-12-29 version installed and no logs from the new one, so the phone test is still open. Not yet tested on the phone: no-internet and lost-connection pop-ups with the network really off, Android back, touch dragging in the layout editor, frame rate. On high roofs near the edge the camera may still see over the perimeter wall. Global controls opacity (7.10), first-match hints and grenade aim stick are not built.

### 2026-12-29 | Phase 10 — Mobile Controls v2 Steps A–E + Android APK | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (High)
- Done:
  1. **Step A:** Added `MobileControlsSettings.cs` + `MobileControlsSetup.cs` + `Assets/_Project/Settings/MobileControlsSettings.asset` (all §7 `[T]` defaults + Thumbs/Claw/Lefty presets; wired into `GameHUD.prefab` and `Map_RuinedTown.unity`). Added §7.12 keys to `SettingsStore.cs`. Switched `MobileInputState.cs` to ref-px look deltas + `SprintHeld`, `EdgeTurn`, `ConsumeSwapPressed()`, `CancelGrenade()`, `ReleaseAll()`, `OnLocalWeaponFired`, and zero-GC `IsPointerStillPressed`. Upgraded `FloatingJoystickUI.cs` (floating/fixed, auto-sprint ≥0.80 / stop <0.70, base follows thumb inside zone, ±8° axis snap, 0.12s return fade, sprint chevron, `useDragThreshold = false`), `TouchLookAreaUI.cs` (ref-px + flick acceleration), stuck-input guards (`OnApplicationPause`/`Focus`, pause `ReleaseAll()`, per-frame pointer checks), and jump buffer (`0.12s`) / coyote time (`0.10s`) in `PlayerSettings` + `PlayerMovement`.
  2. **Step B:** Replaced `FireAimJoystickUI.cs` with `AimStickUI.cs` (hybrid linear 1:1 drag aim + quadratic edge turn, origin drag-along, same-frame release, ladder dim-but-aim, mortar 0.6× drag without edge turn, inner/outer rings + line + knob + chevron, weapon silhouette + special ammo readout, 0.08s shot pulse). Updated `ThirdPersonCamera.cs` and `PlayerShooter.cs`.
  3. **Step C:** Added zero-GC `TouchAimAssist.cs` (touch-only, LOS via `RaycastNonAlloc`, friction + target tracking + flick-suppressed pull, Off/Light/Strong) and enemy-under-crosshair red tint in `CrosshairUI.cs`.
  4. **Step D:** Added Grenade aim-stick mode with ✕ cancel chip (`AimStickUI.cs`, `WeaponLoadout.cs`), replaced Reload with **Swap** (next weapon silhouette, locked while carrying flag), circular hit filters (`ICanvasRaycastFilter`) + opacity + lock icons (`MobileActionButton.cs`), `mobileLabel` on `HudEvents.cs` (`NetworkDoor`, `NetworkPickup`, `NetworkMortar`), and hid the grenade card on touch (`HudHealthWeaponBar.cs`).
  5. **Step E:** Rewrote `MobileControlLayoutStore.cs` to side-relative v2 (`FB_MobileLayout_v2`, deletes legacy v1), upgraded `MobileLayoutEditorUI.cs` (≥120 px toolbar, 20-step undo, preset cycle, 20 px grid + 8 px snap guides, live validation blocking SAVE, opposite-side selection card with Size −/+ & Opacity), added touch rows to `SettingsPanelUI.cs`, nested Canvas isolation + first-match coach bubbles in `MobileControlsUI.cs`.
  6. **Build:** Verified `0` compile errors, built `Builds/FlagBandits-test.apk` (`41.87 MB`, `0` errors, `537s`), and pushed to `/sdcard/Download/FlagBandits-test.apk` on `Z9LFWWMBDAC6UWUG`.
- Files changed: Assets/_Project/Settings/{MobileControlsSettings,PlayerSettings}.asset, Assets/_Project/Prefabs/UI/GameHUD.prefab, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/_Project/Scripts/Editor/MobileControlsSetup.cs, Assets/_Project/Scripts/Player/{PlayerMovement,PlayerSettings,ThirdPersonCamera,TouchAimAssist}.cs, Assets/_Project/Scripts/Combat/{PlayerShooter,WeaponLoadout}.cs, Assets/_Project/Scripts/Gameplay/{NetworkDoor,NetworkMortar,NetworkPickup}.cs, Assets/_Project/Scripts/UI/{CrosshairUI,HudEvents,SettingsStore}.cs, Assets/_Project/Scripts/UI/HUD/{GameHudUI,HudHealthWeaponBar}.cs, Assets/_Project/Scripts/UI/Menu/SettingsPanelUI.cs, Assets/_Project/Scripts/UI/Mobile/{AimStickUI,FloatingJoystickUI,MobileActionButton,MobileControlLayoutStore,MobileControlsSettings,MobileControlsUI,MobileInputState,MobileLayoutEditorUI,TouchLookAreaUI}.cs (deleted `FireAimJoystickUI.cs`), docs/PROGRESS.md
- Bugs/Notes: Main Menu `EDIT LAYOUT` button currently prompts `"Open Pause in a match to edit layout"` until `MobileControls.prefab` is split out for menu preview. Phone testing pending.

### 2026-12-29 | Phase 10 — Mobile Controls & HUD UX spec v2 (spec only) | Author: Rishi | Tool: Claude Code | Model: Opus 5.5
- Done:
  1. Reviewed the v1 mobile scripts and wrote `docs/design/UI_DESIGN.md` §7 (v2): feel goals, Thumbs default layout with hit radii, move stick (floating/fixed, follow, auto-sprint, axis snap), hybrid Fire/Aim stick (drag aim + edge turn, formulas + defaults), look zone, touch aim assist (friction/tracking/pull, LOS), grenade aim stick, Swap, context `mobileLabel`, state table, stuck-input guards, opacity/perf budget, layout editor v2 (validation, undo, grid, presets), Settings rows, `MobileControlsSettings` asset, file-by-file keep/replace table, build steps A–F, 10 acceptance checks.
  2. Updated §5/§6 of UI_DESIGN.md to match; AGENTS.md UI rule now points mobile control sizes to `MobileControlsSettings.asset`.
- Files changed: docs/design/UI_DESIGN.md, AGENTS.md, docs/PROGRESS.md
- Bugs/Notes (v1 issues the spec fixes): sensitivity used device px (≈2× faster on wide phones); aim assist pulled through walls; Reload button did nothing; move zone overlapped the weapon dock; uGUI 10 px drag threshold delayed every stick; resize let buttons drop below 120 px; editor toolbar buttons 96 px; layout saved raw positions (drift on other aspect ratios); no release on app pause (stuck fire); mobile had no sprint (6 vs 9 m/s). No code changed or tested.

### 2026-12-29 | Phase 10 — Phone test, 5 mobile bug fixes & v1 twin-stick/layout editor | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (High)
- Done:
  1. Connected physical phone (`Xiaomi 2412DPC0AI`, Android 16 / HyperOS 3.0, `Z9LFWWMBDAC6UWUG`), pushed `Builds/FlagBandits-test.apk` to `/sdcard/Download/`, and pulled `adb logcat` + screenshot. Confirmed Quick Play connects to Photon, spawns player + bot, and completes flag capture with `0` errors.
  2. Fixed 5 real mobile bugs found on device & rebuilt APK (`41.8 MB`, `0` errors, `308s`), confirmed working by Rishi:
     - **Critical — dead touch input:** `Map_RuinedTown.unity` was missing an `EventSystem`. Added `EventSystem` + `InputSystemUIInputModule` (`AssignDefaultActions()`) to `Map_RuinedTown.unity`, `GameHudSetup.cs`, and runtime fallback in `GameHudUI.cs`.
     - Hid desktop `Climb ladder` prompt on mobile (`GameHudUI.cs`) so it no longer overlaps `RLD` / `Grenade`.
     - Removed wrong `90°` rotation on `JumpButton/Icon` (`GameHudSetup.cs` + `GameHUD.prefab`) so `ArrowUp` points up.
     - Disabled real-time shadows on Mobile (`QualitySettings.asset` `shadows: 0`, `Mobile_RPAsset.asset` `m_MainLightShadowsSupported: 0`, `m_AnyShadowsSupported: 0`, `m_ShadowType: 0`) per `AGENTS.md`.
     - Removed missing `▶` (`\u25B6`) glyph from `PLAY` button (`MenuHudSetup.cs` + `MainMenuCanvas.prefab`).
  3. Implemented compiling v1 (`0` errors, NOT yet rebuilt into APK) of Rishi's mobile control upgrades so Claude can refine UX on top of real code:
     - `FireAimJoystickUI.cs` — Mini Militia–style pull-to-aim & continuous fire twin-stick joystick.
     - `MobileControlLayoutStore.cs` — persistent `PlayerPrefs` JSON store (`FB_MobileControlLayout_v1`) for per-control position & scale.
     - `MobileLayoutEditorUI.cs` — in-game layout editor (`Pause → EDIT CONTROLS`): drag buttons + move stick home, resize `65%–160%`, Reset / Cancel / Save.
     - Wired `AimStickVector` + `IsEditingLayout` into `MobileInputState`, `MobileActionButton`, `FloatingJoystickUI`, `MobileControlsUI`, `ThirdPersonCamera`, `PlayerMovement`, `PlayerShooter`, and `GameHudUI`.
- Files changed: Assets/_Project/Scripts/UI/HUD/GameHudUI.cs, Assets/_Project/Scripts/Editor/{GameHudSetup,MenuHudSetup}.cs, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/_Project/Prefabs/UI/{GameHUD,MainMenuCanvas}.prefab, Assets/Settings/Mobile_RPAsset.asset, ProjectSettings/QualitySettings.asset, Assets/_Project/Scripts/UI/Mobile/{MobileControlLayoutStore,FireAimJoystickUI,MobileLayoutEditorUI,MobileInputState,MobileActionButton,FloatingJoystickUI,MobileControlsUI}.cs, Assets/_Project/Scripts/Player/{ThirdPersonCamera,PlayerMovement}.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, docs/PROGRESS.md
- Bugs/Notes: v1 twin-stick + layout editor compiles cleanly (`0` errors) but has NOT been rebuilt into an APK yet — wait for Claude's UX spec in `docs/design/UI_DESIGN.md` first, then implement/tune and rebuild. Note: HyperOS 3.0 refuses `adb install` (`INSTALL_FAILED_USER_RESTRICTED`); use `adb push Builds\FlagBandits-test.apk /sdcard/Download/` and tap in File Manager.

### 2026-12-29 | Phase 10 — First Android APK build succeeded (NDK r27c & URP fix) | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (High)
- Done:
  1. Verified Game Feel & Juice in Play Mode (confirmed good by Rishi).
  2. Removed unused `Assets/Scenes/SampleScene.unity` from Build Settings (`Lobby.unity` + `Map_RuinedTown.unity` only).
  3. Fixed leftover Unity 6.7→6.3 revert mismatch in `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`: `m_AssetVersion: 11 → 10` (`k_LastVersion` in 6000.3.29f1).
  4. Pointed Unity's `AndroidExternalToolsSettings.ndkRootPath` to `C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\NDK\android-ndk-r27c` (nested subfolder where `source.properties` lives).
  5. Switched active build target to `Android` and built `Builds/FlagBandits-test.apk` (`41.8 MB` / `43,861,655 bytes`, **0 errors**, 2 harmless `CS0414` editor-only field warnings). First full build took ~29 min (shaders + ARM64 IL2CPP + Burst + Gradle); cached rebuilds will be much faster.
- Files changed: Assets/Settings/UniversalRenderPipelineGlobalSettings.asset, ProjectSettings/EditorBuildSettings.asset, ProjectSettings/ProjectSettings.asset, docs/PROGRESS.md (build output `Builds/FlagBandits-test.apk` is gitignored)
- Bugs/Notes: `Builds/FlagBandits-test.apk` is ready to sideload onto an Android phone to test touch controls, Photon connection, and performance. Note: `AndroidExternalToolsSettings.ndkRootPath` is stored per-machine in EditorPrefs — if building on another PC with the nested NDK folder, point External Tools → NDK to `...\NDK\android-ndk-r27c`.

### 2026-12-29 | Phase 9/10 — Cleanup, universal Red, dead heart badge & Android prep | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (Medium)
- Done:
  1. Removed `DevTestDummies` from `Map_RuinedTown.unity` via Unity CLI script and saved scene.
  2. Switched Team B color to universal Red (`#F24040`, matching `FlagRedMat.mat`) across `UITheme.asset`/`.cs`, `UIStrings.asset`/`.cs`, runtime fallbacks, editor setup scripts, and baked colors/labels inside `GameHUD.prefab`, `KillFeedItem.prefab`, and `MainMenuCanvas.prefab` (internal field/object names kept intact).
  3. Gitignored unused Photon sample folders (`Assets/Photon/FusionDemos/`, `Assets/Photon/FusionMenu/` + `.meta`).
  4. Polished `HudHealthWeaponBar.cs` so the heart badge circle turns dimmed red (`theme.danger` at 0.55 alpha) while dead (`RESPAWN Xs`) instead of staying green.
  5. Checked Android toolchain for Phase 10: OpenJDK 17, Android SDK, and **Android NDK `r27c` (`27.2.12479018`)** are all present on disk under `C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\NDK\android-ndk-r27c`.
  6. Configured Android Player Settings via Unity CLI: `companyName = "FlagBandits"`, `productName = "Flag Bandits"`, `applicationIdentifier = "com.flagbandits.game"`, locked orientation to Landscape Left/Right only (`IL2CPP`, `ARM64`, `MinSdk 25`).
  7. Fixed 7 `CS0104` ambiguous `Random` compile errors in `PlayerShooter.cs` (`UnityEngine.Random`) caught during recompile; verified clean `unity recompile` (`0` errors).
- Files changed: .gitignore, ProjectSettings/ProjectSettings.asset, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/_Project/Settings/{UITheme,UIStrings}.asset, Assets/_Project/Prefabs/UI/{GameHUD,KillFeedItem,MainMenuCanvas}.prefab, Assets/_Project/Scripts/UI/{UITheme,UIStrings}.cs, Assets/_Project/Scripts/UI/Components/UITeamBadge.cs, Assets/_Project/Scripts/UI/HUD/{HudHealthWeaponBar,ScoreboardOverlayUI}.cs, Assets/_Project/Scripts/UI/Menu/PrivateRoomController.cs, Assets/_Project/Scripts/Network/{NetworkHealth,LobbyDebugUI}.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, Assets/_Project/Scripts/Editor/{Step6UiSetup,UISetup}.cs, docs/PROGRESS.md
- Bugs/Notes: Clean recompile verified (`0` errors). Next: run a test Android APK build to confirm Unity recognizes `NDK\android-ndk-r27c` (or point External Tools to it if needed), and finish Game Feel & Juice Play Mode check.

### 2026-12-29 | Phase 9 — Private Room bot start fix, Combat & Balance, Game Feel & Juice | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (Medium)
- Done:
  1. Verified Phase 8b Steps 5 & 6 in Play Mode (Private Room, Settings, Scoreboard, Respawn, Mortar View, Pause/Confirm Leave popups).
  2. Fixed `NetworkRoomState.CanStartMatch` so bots count toward the Private Room 3-player minimum (`Players.Count + BotsTeamA + BotsTeamB` when `BotsEnabled`). Verified with 1 human + 2 bots.
  3. Implemented & verified Combat & Balance: auto-healing HP regen (`HealthSettings.cs`, `NetworkHealth.cs`: 4s delay, 20 HP/s, 0.5× flag carrier, off on dummies), raised player `maxHealth` `100 → 160` (`HealthSettings_Player.asset`), and distance damage falloff (`WeaponSettings.cs`, `PlayerShooter.cs`, `BotCombat.cs`: Pistol `12–35m / 0.45×`, Rifle `25–65m / 0.65×`, Shotgun `6–20m / 0.25×`, Melee off). Evaluated movement boost (keep unlimited sprint on Ruined Town; keep jetpacks map-specific for Sky Islands).
  4. Implemented Game Feel & Juice (self-attaching, no prefab rebuild needed): `DamageNumberOverlay.cs` (pooled floating damage numbers + gold crit pop), `KillStreakTracker.cs` (multi-kills + streaks + escalating ding pitch), `ThirdPersonCamera.AddShake`/`AddRecoil`, shell casings + impact sparks (`PlayerShooter.cs`), damage shake (`NetworkHealth.cs`), and procedural SFX polish (`UISoundEffects.cs`, `GameHudUI.cs` heartbeat + footsteps). Guarded duplicate kill ding in `CrosshairUI.cs`.
- Files changed: Assets/_Project/Scripts/Network/{NetworkRoomState,NetworkHealth}.cs, Assets/_Project/Scripts/Combat/{HealthSettings,WeaponSettings,PlayerShooter}.cs, Assets/_Project/Scripts/Bots/BotCombat.cs, Assets/_Project/Scripts/Player/ThirdPersonCamera.cs, Assets/_Project/Scripts/UI/{HudEvents,UISoundEffects,CrosshairUI}.cs, Assets/_Project/Scripts/UI/HUD/{GameHudUI,DamageNumberOverlay,KillStreakTracker}.cs, Assets/_Project/Settings/{HealthSettings_Player,HealthSettings_Dummy,WeaponSettings_Pistol,WeaponSettings_Rifle,WeaponSettings_Shotgun,WeaponSettings_Melee}.asset, docs/PROGRESS.md
- Bugs/Notes: Combat & Balance and Private Room bot-start verified by Rishi. Game Feel & Juice Play Mode test pending (let Unity recompile first). 2-player MPPM check kept in backlog for MVP pass. Private Room UI layout tweaks skipped for now per Rishi (functional as-is).

### 2026-12-29 | Phase 11+ — Map 2 and Map 3 design specs (spec only) | Author: Rishi | Tool: Claude Code | Model: Opus 5.6
- Done:
  1. Wrote `docs/design/MAP_DESERT_RALLY.md` (v1): 2-seat buggies, freight train through the center, worm launches, crane magnets, highway jump, foot-only ribcage lane.
  2. Wrote `docs/design/MAP_SKY_ISLANDS.md` (v1): jetpack with half fuel for the carrier, two rideable whales, boost rings, crumbling bridge, mid-air fuel rescue, balloon flag, anti-air cannon.
  3. Checked with a script: no overlapping boxes, vehicle jump ranges, every carrier hop at most 80% of simulated reach, spawn sightlines, mortar/cannon ranges, whale path clearance, Sky bot links form one graph.
- Files changed: docs/design/MAP_DESERT_RALLY.md, docs/design/MAP_SKY_ISLANDS.md, docs/PROGRESS.md
- Bugs/Notes: Nothing built or tested in Unity. Both specs wait for Rishi's answers to their Open Questions. Must fix before Sky Islands: falling below `fallResetY` teleports a player to their own spawn still holding the flag (`PlayerMovement.CheckFallReset`). Harmless on Ruined Town (no pits).

### 2026-12-29 | Phase 8b (steps 5 & 6 of 6) — Private Room UI, Settings, Scoreboard, Respawn, Mortar View & Popups | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (Medium)
- Done:
  1. Built Phase 8b Step 5 Private Room UI (`PrivateRoomController`, Choice / 5-letter Join Code / Lobby with team columns, Swap, Copy/Share/Leave, host settings, Bots toggle + per-team counts, Ready/Start) and replaced the temporary `LobbyDebugUI` bridge in `MenuController`. Added `Flag Bandits -> Setup Private Room UI (Phase 8b Step 5)` in `MenuHudSetup.cs` and rebuilt `MainMenuCanvas.prefab` + `Lobby.unity`.
  2. Built Phase 8b Step 6 UI (`SettingsStore`, `SettingsPanelUI` with Controls/Audio/Graphics/Account tabs, `ScoreboardOverlayUI` on Tab, `RespawnOverlayUI` killed-by + Base/teammate buttons, `MortarOverlayUI` EXIT + reload ring + enemy-nearby warning, Pause/Confirm Leave `UIPopup`s in `GameHudUI`).
  3. Wired small read-only/helper hooks into `NetworkMortar.cs` (`IsLocalOperating`, `ReloadRemainingSeconds`, `ReloadProgress01`, `RequestLocalExit()`) and `ThirdPersonCamera.cs` (`SettingsStore` sensitivity & invert Y).
  4. Added `Step6UiSetup.cs` (`Flag Bandits -> Setup Step 6 UI`) and patched `MainMenuCanvas.prefab` + `GameHUD.prefab` cleanly without disturbing Steps 1–5 layouts.
  5. Verified compile + setup via Unity CLI (`6000.3.29f1`): `0` errors, `0` warnings.
- Files changed: Assets/_Project/Scripts/UI/Menu/{PrivateRoomController,SettingsPanelUI,MenuController}.cs, Assets/_Project/Scripts/UI/SettingsStore.cs, Assets/_Project/Scripts/UI/HUD/{ScoreboardOverlayUI,RespawnOverlayUI,MortarOverlayUI,GameHudUI}.cs, Assets/_Project/Scripts/Gameplay/NetworkMortar.cs, Assets/_Project/Scripts/Player/ThirdPersonCamera.cs, Assets/_Project/Scripts/Editor/{MenuHudSetup,Step6UiSetup}.cs, Assets/_Project/Prefabs/UI/{MainMenuCanvas,GameHUD}.prefab, Assets/_Project/Scenes/Lobby.unity, docs/PROGRESS.md
- Bugs/Notes: **TESTING PENDING** — Phase 8b Steps 5 & 6 have NOT been tested in Play Mode yet. First task in Phase 9 is testing Private Room (Create/Join/Lobby), Settings (4 tabs), Scoreboard (Tab), Pause/Confirm Leave popups, Mortar View, and Respawn overlay in Play Mode.

### 2026-12-29 | Phase 8b (steps 3 & 4 of 6) — Mobile Controls, Menus, Matchmaking & Results | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (Medium)
- Done:
  1. Built Phase 8b Step 3 Mobile Touch Controls (`MobileInputState`, `FloatingJoystickUI`, `TouchLookAreaUI`, `MobileActionButton`, `MobileControlsUI`) with ≥120×120 px targets, 60%→100% press feedback, multi-touch `pointerId` tracking, and `forceShowInEditor` toggle.
  2. Wired gameplay hooks: joystick move + jump (`PlayerMovement`), touch look + light fire aim assist (`ThirdPersonCamera`), hold-to-fire (`PlayerShooter`), grenade tap/hold arc preview + reload toast (`WeaponLoadout`), Context button (`NetworkDoor`, `NetworkMortar`), and desktop keycap hiding (`UIWeaponSlotCard`).
  3. Built Phase 8b Step 4 Splash, Main Menu (3D idle bandit showcase, editable name pill, `PLAY`/`PRIVATE ROOM`, locked post-MVP tabs), Matchmaking (spinning flag, elapsed timer, Quick Play countdown, 10 player/bot slots), and Results overlay (`VICTORY`/`DEFEAT`/`DRAW`, MVP card, coins, watch-ad stub, `PLAY AGAIN`/`MENU`).
  4. Fixed Quick Play hang in `MenuHudSetup.cs` (reloaded `RoomSettings.asset` and `RoomState.prefab` after `GameHudSetup` refreshed assets so `RoomManager.roomStatePrefab` is wired in `Lobby.unity`). Added `← BACK TO MAIN MENU` button in `LobbyDebugUI`.
  5. Verified in Unity `6000.3.29f1` Play Mode (`0` console errors): Quick Play loads `Map_RuinedTown`, live HUD/match flow, and mobile controls verified by Rishi.
- Files changed: Assets/_Project/Scripts/UI/Mobile/*, Assets/_Project/Scripts/UI/Menu/*, Assets/_Project/Scripts/UI/HUD/{ResultsOverlayUI,UIWeaponSlotCard}.cs, Assets/_Project/Scripts/Player/{PlayerMovement,ThirdPersonCamera}.cs, Assets/_Project/Scripts/Combat/{PlayerShooter,WeaponLoadout}.cs, Assets/_Project/Scripts/Gameplay/{NetworkDoor,NetworkMortar}.cs, Assets/_Project/Scripts/Network/LobbyDebugUI.cs, Assets/_Project/Scripts/Editor/{GameHudSetup,MenuHudSetup}.cs, Assets/_Project/Prefabs/UI/{GameHUD,MainMenuCanvas}.prefab, Assets/_Project/Scenes/{Lobby,Map_RuinedTown}.unity, docs/PROGRESS.md
- Bugs/Notes: Temporary `LobbyDebugUI` Private Room bridge showed blank/initial character for Rishi — replace with full themed uGUI Private Room screens in Phase 8b Step 5. Also ensure `RoomManager.settings` in `Lobby.unity` stays assigned to `RoomSettings.asset` (`fixedRegion = "asia"`).

### 2026-12-23 | Phase 8b (step 2 of 6) — Build, Polish & Play Mode Verification | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (High)
- Done:
  1. Ran `Flag Bandits -> Setup In-Game HUD (Phase 8b Step 2)` in Unity `6000.3.29f1` to generate fonts, sprites, core UI prefabs, `GameHUD.prefab`, and install it in `Map_RuinedTown.unity`.
  2. Fixed 3 layout overlaps caught in Play Mode screenshots and rebuilt `GameHUD.prefab`: lowered `EventBanner` (`shownOffsetY = -168`) below scoreboard/flag status pills, added `SeparateOverlappingArrows()` in `GameHudUI.cs` so Blue/Orange offscreen arrows spread cleanly, and raised `HealthShakeContainer` (`170 → 188`) to clear the popped active weapon card.
  3. Verified live in Play Mode (`0` runtime errors, `compilationFailed: false`): scoreboard/timer/flag status pills, banner + confetti, kill feed, damage arc, low-HP vignette, respawn countdown, separated offscreen arrows, context prompt, and weapon dock. Tested by Rishi.
- Files changed: Assets/_Project/Scripts/Editor/GameHudSetup.cs, Assets/_Project/Scripts/UI/HUD/GameHudUI.cs, Assets/_Project/Prefabs/UI/{GameHUD,CodeInput,Stepper}.prefab, Assets/_Project/Fonts/* SDF.asset, Assets/_Project/Scenes/Map_RuinedTown.unity, docs/PROGRESS.md
- Bugs/Notes: Minor polish idea for later: dim/red the small heart badge circle while dead (`RESPAWN Xs`). Ready for Phase 8b Step 3 (Mobile Touch Controls).

### 2026-12-20 | Phase 8b (step 2 of 6) — In-Game HUD & Combat Feedback | Author: Akshay | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done:
  1. Added `HudEvents.cs`, `UISoundEffects.cs`, `UIConfettiBurst.cs`, plus screen-edge sprites (`Vignette`, `DamageArc`, `Confetti`) in `UITheme.cs` / `UIArtGenerator.cs`.
  2. Added `GameHudUI.cs` (score, timer, `UIFlagStatusIcon` pair, offscreen flag arrows, top capture/flag `UIBanner` + confetti + audio, context prompt, `UIToast`, pause button), `HudHealthWeaponBar.cs` (danger red `< 30%`, weapon/ammo/grenade display, desktop slot hints dimmed when carrying), `HudFeedbackOverlay.cs` (enemy-team carrier border glow + home banner + base arrow, low-health vignette pulse, red directional damage arc), and `HudKillFeed.cs` (pooled `UIKillFeedItem` list).
  3. Extended `CrosshairUI.cs` with red `X` kill marker + `"ding"` audio and safe shared-canvas ownership (`ownsCanvas`).
  4. Added networked `PlayerName` (`NetworkPlayer` / `NetworkBot`), `RPC_ReceiveAttributedDamage` + `RPC_BroadcastKill` (`NetworkHealth` / `NetworkShooter` / `NetworkGrenade` / `NetworkMortar`), prompt reporting (`NetworkDoor` / `NetworkPickup` / `NetworkMortar` / `PlayerMovement`), toast routing (`WeaponLoadout`), and automatic `OnGUI` suppression on legacy debug overlays while `HudEvents.IsGameHudActive` is true.
  5. Created `GameHudSetup.cs` (`Flag Bandits -> Setup In-Game HUD (Phase 8b Step 2)`) and wired `RuinedTownBlockoutBuilder.cs` to preserve `GameHUD.prefab` in `Map_RuinedTown.unity`.
  6. Verified scratch Roslyn build across all `84` project scripts (`0 Error(s)`).
  7. Visual polish pass after screenshot check: enclosed bottom health + weapon/nades in a stylized Brawl Stars / Overwatch-inspired layout with real `game-icons.net` CC BY 3.0 weapon silhouettes (`Icon_Pistol`, `Icon_Rifle`, `Icon_Shotgun`, `Icon_Melee`, `Icon_Grenade` credited in `docs/ASSETS.md`), interactive `UIWeaponSlotCard` dock (`1.12x` active gold pop + flag padlock overlay), white damage-trail ghost health bar, heart throb `< 30%`, impact shake, segmented ticks + gloss sheen, arcade score wings with comic outlines/drop shadows, `PauseBars` icon, elliptical `Vignette.png`, and `CrosshairUI.TriggerFireBloom()`.
- Files changed: Assets/_Project/Scripts/UI/{HudEvents,UISoundEffects,UITheme,CrosshairUI,CtfDebugHud}.cs, Assets/_Project/Scripts/UI/Components/{UIBanner,UIConfettiBurst}.cs, Assets/_Project/Scripts/UI/HUD/*.cs, Assets/_Project/Scripts/Network/{NetworkPlayer,NetworkHealth,NetworkShooter,NetworkBootstrap}.cs, Assets/_Project/Scripts/Bots/NetworkBot.cs, Assets/_Project/Scripts/Combat/{WeaponLoadout,NetworkGrenade}.cs, Assets/_Project/Scripts/Gameplay/{NetworkDoor,NetworkPickup,NetworkMortar}.cs, Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Scripts/Editor/{UIArtGenerator,UISetup,GameHudSetup,RuinedTownBlockoutBuilder}.cs, docs/PROGRESS.md
- Bugs/Notes: Run `Flag Bandits -> Setup In-Game HUD (Phase 8b Step 2)` in Unity `6000.3.29f1` (let Unity recompile first so Fusion's ILWeaver weaves `NetworkPlayer.PlayerName` and the new `NetworkHealth` RPCs), then press Play in `Map_RuinedTown.unity` to verify live HUD, kill feed, hit/kill markers, carrier glow, and capture confetti. 3D Team B capsules/flags remain Red until confirmed to switch to Orange (`#FF8A1F`).

### 2026-12-20 | Phase 8b (step 1 of 6) — UITheme, OFL Fonts, Tweens & Core Prefab Generator (+ 7.2 Verified) | Author: Akshay | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done:
  1. Marked Phase 7.2 verified by Akshay; restored `BotSettings.minPlayersPerTeam` back to `1` in `Assets/_Project/Settings/BotSettings.asset`.
  2. Downloaded OFL fonts (`LilitaOne-Regular.ttf`, `Nunito-Bold.ttf`, `Nunito-ExtraBold.ttf` + `OFL.txt` licenses) into `Assets/_Project/Fonts/` and created `docs/ASSETS.md`.
  3. Expanded `UITheme.cs` (`Assets/_Project/Settings/UITheme.asset`) with TMP font/outline references, `1920×1080` layout/touch sizes (`minTouchTarget = 120×120`, `mainButtonSize = 520×160`, `standardButtonSize = 360×120`, `cornerRadius = 28`), motion timings, and team color/shape helpers; created centralized `UIStrings.cs`.
  4. Added `UITween.cs` (press scale `0.92` / `0.08s`, panel pop-in `0.8→1` / `0.2s` overshoot, banner slide + `2s` hold), `UIButtonFeedback.cs`, `SafeAreaFitter.cs`, and 13 reusable widget scripts under `Assets/_Project/Scripts/UI/Components/`.
  5. Created `UIArtGenerator.cs` and `UISetup.cs` (`Flag Bandits -> Setup UI Foundation (Phase 8b Step 1)` + `Preview Core UI Prefabs (Temp Scene)`) to auto-import TMP Essentials if missing, build 9-sliced `28px` rounded sprites + team ◆/▲/icon PNGs, generate TMP SDF font assets + `0.2` outline materials, populate `UITheme`/`UIStrings`, and build all 16 core `Prefabs/UI/*.prefab` components.
  6. Verified clean Roslyn build across runtime + Editor assemblies (`0 Warning(s)`, `0 Error(s)`).
- Files changed: Assets/_Project/Settings/BotSettings.asset, Assets/_Project/Fonts/*, docs/ASSETS.md, Assets/_Project/Scripts/UI/{UITheme,UIStrings,UITween,UIButtonFeedback,SafeAreaFitter}.cs, Assets/_Project/Scripts/UI/Components/*.cs, Assets/_Project/Scripts/Editor/{UIArtGenerator,UISetup}.cs, docs/PROGRESS.md
- Bugs/Notes: Unity Editor (`6000.3.29f1`) was running interactively, so `UISetup` prefab/asset generation still needs to be triggered inside Unity via `Flag Bandits -> Setup UI Foundation (Phase 8b Step 1)`. Once generated, check Step 1 visually using `Flag Bandits -> Preview Core UI Prefabs (Temp Scene)` before starting Step 2 (In-Game HUD). Note: confirm whether Team B's 3D player/flag materials should also change from Red to Orange (`#FF8A1F`) to match `docs/design/UI_DESIGN.md`.

### 2026-12-20 | Phase 7.2 (step 4 of 4) — Lobby Bot Controls for Private Rooms | Author: Akshay | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done:
  1. Extended `MatchConfig` (`RoomModels.cs`) with `BotsTeamA`, `BotsTeamB`, and `TotalBots`; added `RoomSettings.defaultPrivateBotsPerTeam` (`1`).
  2. Added `[Networked] BotsTeamA` / `BotsTeamB` to `NetworkRoomState.cs`, synced via `RequestUpdateSettings`/`RPC_UpdateSettings`, passed into `BuildMatchConfig()`, and automatically clamped (`ClampBotCounts()`) within `TeamSize - humans` whenever settings change, players join/leave, or teams swap.
  3. Updated `LobbyDebugUI.cs` for Private Rooms with `Total Bots`, `Blue Bots`, and `Red Bots` steppers, smart default initialization when toggling Bots ON, scrollable lobby view, and live `[BOT]` roster entries inside Blue/Orange team columns.
  4. Updated `BotManager.cs`: Private Rooms use the host's explicit per-team bot counts (`BotsTeamA`, `BotsTeamB`, capped by free slots); Quick Play and direct-map runs preserve auto-even-teams balancing.
  5. Verified scratch Roslyn compile across all `57` project scripts (`0 Error(s)`).
- Files changed: Assets/_Project/Scripts/Network/RoomModels.cs, Assets/_Project/Scripts/Network/RoomSettings.cs, Assets/_Project/Scripts/Network/NetworkRoomState.cs, Assets/_Project/Scripts/Network/LobbyDebugUI.cs, Assets/_Project/Scripts/Bots/BotManager.cs, docs/PROGRESS.md
- Bugs/Notes: Remember to recompile in Unity (`6000.3.29f1` / Editor Focus) so Photon Fusion's ILWeaver weaves the new `[Networked]` `BotsTeamA`/`BotsTeamB` fields on `NetworkRoomState`. Test Private Room bot controls + 4v4 carrier survival in Play Mode before moving to Phase 8b (UI Build).

### 2026-12-19 | Phase 7.2 (step 3b) — Bot AI: flag carrier survival | Author: Rishi | Tool: Claude Code | Model: Opus 5.5
- Done (teams of 3+ only):
  1. Group attacks (`BotBrain`, `BotRoles.IsAttackGroupReady`): attackers wait 42 m from the enemy flag until 3 (or all attacker bots) are together, max 8 s. A human that far forward counts, but bots never wait for one.
  2. Escorts (`BotGoal.EscortedCarrier`): only circle enemies within 12 m of the carrier and stay within 6 m of it. Attackers leave a stolen flag to a living defender unless it is nearer than the carrier.
  3. `BotCombat`: +4° aim error against a carrier on the move; no targeting bonus for carriers, so escorts can draw fire.
  4. Traces (idle human on Blue). Before: 4v4 6 grabs, 0 captures in 300 s. After: 4v4 16 grabs, 3 captures in 600 s; 3v3 9 grabs, 4 captures in 300 s; 1v1 still works. 0 errors.
- Files changed: Assets/_Project/Scripts/Bots/{BotBrain,BotCombat,BotRoles,BotSettings}.cs, Assets/_Project/Settings/BotSettings.asset, docs/PROGRESS.md
- Bugs/Notes: Red made every capture because the idle human left Blue one fighter short, so expect fewer captures in real matches. Escorts + aim penalty alone gave 0 captures: bots reached the flag alone with 4–48 HP, so grouping up was needed. Not tested: playtest by Rishi, 5v5, two real players, WebGL build. Play Mode can take over 60 s to start when RAM is low; stopping while it connects logs a harmless-looking Photon `StartGame` error.

### 2026-12-19 | Phase 7.2 (step 3 of 4) — Bot AI: roles, gun pickups, ladders | Author: Rishi | Tool: Claude Code | Model: Opus 5.5
- Done:
  1. `BotRoles`: attacker/defender worked out from the live team list, so it stays right when players join/leave or the host changes. Defenders guard the flag, meet enemies near their base, and chase flag carriers.
  2. `BotLoadout` (networked): pistol + one rifle/shotgun with ammo. Pistol only while carrying the flag. `BotPickupFinder` picks guns worth a detour; teammate bots never target the same one. `NetworkPickup.TryTakeForBot` shares its checks with the human pickup path.
  3. `BotCombat` fires any gun (shotgun pellets match on other clients through the shot seed). Attackers now fight nearby enemies until 5 m from the flag (`objectiveFocusDistance` 16 → 5).
  4. `BotMotor` ladders: turn to the ladder, climb centered on it, step off at running speed (same line as players).
  5. Verified: 5v5/4v4/3v3 traces; 20 ladder climbs within 8 cm of center; 2-client MPPM host leave: 6/6 bots taken over with the same gun and ammo, remote gun visuals always matched.
- Files changed: Assets/_Project/Scripts/Bots/{BotRoles,BotLoadout,BotPickupFinder,BotBrain,BotCombat,BotMotor,BotSettings,NetworkBot}.cs, Assets/_Project/Scripts/Gameplay/NetworkPickup.cs, Assets/_Project/Scripts/Editor/BotSetup.cs, Assets/_Project/Prefabs/Bot.prefab, Assets/_Project/Settings/BotSettings.asset, docs/PROGRESS.md
- Bugs/Notes: Carriers die within seconds in 3v3+ (4v4: 5 grabs, 0 captures in 200 s) — fix next, before step 4. `shotsPerSecond` was replaced by `fireRateFraction` (share of each gun's max fire rate). Not tested: bots climbing DOWN ladders, WebGL build. MPPM tip: Player 2 can stay on its old scene; make sure it also has `Map_RuinedTown` open before playing from the map. Unity + Player 2 needs a lot of RAM on this PC (close Chrome/Visual Studio), and PC sleep drops the Photon connection.

### 2026-12-19 | Phase 7.2 (steps 1–2 of 4) — Bot AI: navigation, flags, combat | Author: Rishi | Tool: Claude Code | Model: Opus 5.5
- Done:
  1. Added `Scripts/Bots/`: `BotSettings` (all tuning), `BotManager` (Master Client evens out teams; runs on every client so it survives the host leaving), `NetworkBot` (lifecycle, respawn, round reset), `BotBrain` (goal choice), `BotMotor` (NavMeshAgent plans, transform is written in `FixedUpdateNetwork`; ladders + ledge drops), `BotCombat` (spotting, aim lag/error, pistol fire, circling).
  2. `Bot.prefab` is generated from `Player.prefab` by `Flag Bandits -> Setup Bots (Phase 7.2)` as a `MasterClientObject`. Re-run it after changing `Player.prefab`.
  3. Flags now identify the carrier by `NetworkId` (`NetworkFlag.CarrierId`), not `PlayerRef`: bots share the Master Client's `PlayerRef`. `NetworkPlayer.TryGetPlayer(PlayerRef)` never returns a bot; use `IsBot` / the `NetworkId` overload.
  4. Friendly fire off for all weapons: the shooter skips teammates (no hit marker) and the victim's owner rejects them (`RPC_ReceiveDamage` takes the attacker's team; `Team.None` = self-damage).
  5. Baked NavMesh moved to `Scenes/Map_RuinedTown/NavMesh-Map_RuinedTown.asset`, so `Map_RuinedTown.unity` is text again instead of binary (one large diff). The map builder does this on every rebuild.
  6. Verified with 2-client MPPM traces started from the map scene: ladder climb, ledge drop, flag grab/drop/return/capture, respawn, friendly fire, and host leaving (3/3 takeovers). Rishi confirmed step 1 works.
- Files changed: Assets/_Project/Scripts/Bots/*, Assets/_Project/Scripts/Editor/BotSetup.cs, Assets/_Project/Scripts/Editor/RuinedTownBlockoutBuilder.cs, Assets/_Project/Scripts/Network/{NetworkPlayer,NetworkBootstrap,NetworkHealth,NetworkShooter}.cs, Assets/_Project/Scripts/Combat/{PlayerShooter,NetworkGrenade}.cs, Assets/_Project/Scripts/Gameplay/{NetworkFlag,NetworkMatchManager,NetworkMortar}.cs, Assets/_Project/Scripts/UI/CtfDebugHud.cs, Assets/_Project/Prefabs/Bot.prefab, Assets/_Project/Settings/BotSettings.asset, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/_Project/Scenes/Map_RuinedTown/*, AGENTS.md, docs/PROGRESS.md
- Bugs/Notes: Bots have no roles yet, so nobody defends and midfield fights are common (one 3v3 trace: 1 capture in ~55s). Two humans in Quick Play = 1v1 with no bots; raise `minPlayersPerTeam` to test bots in MPPM. Bots do not steer around human players. Difficulty knobs: `reactionSeconds`, `aimErrorSettled`, `shotsPerSecond`. Not tested: WebGL build.

### 2026-12-19 | Phase 7.1 — Quick Play + Private 5-Letter Rooms | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (Medium/High)
- Done:
  1. Added `RoomSettings` (`Assets/_Project/Settings/RoomSettings.asset`) and `RoomModels` (`RoomMode`, `LobbyPlayerInfo`, `MatchConfig`, `RoomLaunchContext`) with `minPlayersToStartPrivate = 3`, `roomCodeLength = 5` (alphabet excludes `I`/`O`).
  2. Implemented Master-Client authoritative `NetworkRoomState` (`RoomState.prefab`, `MasterClientObject` + Fusion prefab registration) syncing room code, host settings (`Map`, `Time`, `Captures`, `Team Size`, `Bots`), player list, team swaps, ready states, and `Runner.LoadScene(...)` transition.
  3. Implemented persistent `DontDestroyOnLoad` `RoomManager` (Quick Play auto-match via `mode="quick"`, Private Room create/join with `EnableClientSessionCreation = false` on join, clipboard copy, clean leave/shutdown).
  4. Added lightweight `LobbyDebugUI` test harness (full themed uGUI menus remain Phase 8b) and `LobbySetup` (`Flag Bandits -> Setup Lobby (Phase 7.1)`), generating `Lobby.unity` and registering `Lobby.unity` (`0`) + `Map_RuinedTown.unity` (`1`) in `EditorBuildSettings`.
  5. Updated `NetworkBootstrap` to reuse the active Lobby `NetworkRunner`, honor `RoomLaunchContext.LocalAssignedTeam`, wait for `runner.SceneManager.IsBusy` to clear, and spawn all prefabs via `await runner.SpawnAsync(...)` (fixed `NetworkObjectSpawnException: Failed to load prefab synchronously (prefab: [Prefab 5])`). Updated `NetworkMatchManager` to apply `RoomLaunchContext.ActiveConfig` (`Time`, `Captures`).
  6. Verified in Unity `6000.3.29f1` (`0` compile errors, `0` console errors): solo Quick Play countdown → `Map_RuinedTown` spawn, and 2-player MPPM Private Room Create/Join/Host Settings/Ready/Start Match/kill sync. Restored `minPlayersToStartPrivate` back to `3`.
- Files changed: Assets/_Project/Scripts/Network/RoomSettings.cs, Assets/_Project/Scripts/Network/RoomModels.cs, Assets/_Project/Scripts/Network/NetworkRoomState.cs, Assets/_Project/Scripts/Network/RoomManager.cs, Assets/_Project/Scripts/Network/LobbyDebugUI.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Gameplay/NetworkMatchManager.cs, Assets/_Project/Scripts/Editor/LobbySetup.cs, Assets/_Project/Settings/RoomSettings.asset, Assets/_Project/Prefabs/RoomState.prefab, Assets/_Project/Scenes/Lobby.unity, ProjectSettings/EditorBuildSettings.asset, Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion, docs/PROGRESS.md
- Bugs/Notes: `LobbyDebugUI` is a temporary OnGUI harness (clipped at Game View Scale `>1x`) — Phase 8b replaces it with responsive uGUI menus per `docs/design/UI_DESIGN.md`. MPPM shares `PlayerPrefs`, so both virtual players show the same default name on one PC. Remember to save `Map_RuinedTown`'s baked `NavMeshData` asset if needed before Phase 7.2 Bot AI.

### 2026-12-19 | Phase 6 — Center Mortar | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (High)
- Done:
  1. Added `MortarSettings` (`Assets/_Project/Settings/MortarSettings.asset`: `3s` reload, `15–27 m` ring, `3.5 m` splash, `1.6s` flight time, `95→25` dmg, `0.5×` self-damage) and `MortarSpawnPoint` on `C_MortarMount` `(0, 8.6, 0)`.
  2. Implemented Master-Client authoritative `NetworkMortar` (`CenterMortar.prefab`, `MasterClientObject` + Fusion prefab registration): `E` to man/exit (also Right-Click, death, flag pickup, leaving tower, match end), WASD/mouse steering clamped to `15–27 m`, tactical overhead camera, `15 m`/`27 m` range rings + `3.5 m` reticle, sky-down raycast so corridor/Market Hall roofs block shells, synced arcing shell + pulsing red warning ring + blast VFX, preserved `inFlightTeam`/`inFlightPlayer` across operator exit/death.
  3. Added tiny hooks in `PlayerMovement` (`IsOperatingMortar`), `PlayerShooter` & `WeaponLoadout` (block fire/grenade on mortar), `ThirdPersonCamera` (`SetExternalViewOverride` / `ClearExternalViewOverride`), `NetworkBootstrap` (`EnsureMortarSpawned()`), `MortarSetup.cs` (`Flag Bandits -> Setup Mortar (Phase 6)`), and `RuinedTownBlockoutBuilder.cs` (auto-attaches `MortarSpawnPoint` and wires `mortarPrefab`).
  4. Verified in Unity `6000.3.29f1` (`0` compile errors, `0` console errors); tested working in Play Mode.
- Files changed: Assets/_Project/Scripts/Gameplay/MortarSettings.cs, Assets/_Project/Scripts/Gameplay/MortarSpawnPoint.cs, Assets/_Project/Scripts/Gameplay/NetworkMortar.cs, Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Scripts/Player/ThirdPersonCamera.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, Assets/_Project/Scripts/Combat/WeaponLoadout.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Editor/MortarSetup.cs, Assets/_Project/Scripts/Editor/RuinedTownBlockoutBuilder.cs, Assets/_Project/Settings/MortarSettings.asset, Assets/_Project/Prefabs/CenterMortar.prefab, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion, docs/PROGRESS.md
- Bugs/Notes: Current visuals/skins/VFX/animations are placeholder MVP greybox — polish pass (weapon skins, player model/skins, camera view, grenade/mortar animations & particle VFX) planned after Phases 7–9.

### 2026-12-19 | Phase 5 (5.2–5.4) — MPPM Verification Complete | Author: Rishi | Tool: Antigravity | Model: Gemini Helium (High)
- Done: Ran `Flag Bandits -> Setup Doors (Phase 5.4)` + `Flag Bandits -> Build Ruined Town Blockout` on Unity `6000.3.29f1` (generated `DoorSettings.asset`, `LockableDoor.prefab`, and wired 4 live `DoorSpawnPoint` doors `D1_W/E`, `D2_W/E`). Verified in 2-player MPPM:
  1. Grenades explode and damage the remote player across clients.
  2. Pickups disappear for the other client when grabbed.
  3. Lockable doors (`E`) show prompt, lock/block players, and transition cleanly.
- Files changed: Assets/_Project/Settings/DoorSettings.asset, Assets/_Project/Prefabs/LockableDoor.prefab, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion, docs/PROGRESS.md
- Bugs/Notes: Phase 5 complete. Moving to Phase 6 (Center Mortar). Note: Unity Console UI badge showed 10 stale older errors while active CLI log buffer showed 0 errors / `compilationFailed: false`.

### 2026-12-18 | Phase 5 (5.4) — Lockable Doors (`D1`/`D2`) | Author: Akshay | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done: Implemented Phase 5.4 Master-Client lockable door system and Editor builders:
  1. Added `DoorSettings` (`ScriptableObject`: `5s` lock duration, `10s` cooldown, `3x2.6x3.6` interact extents, `10` slide speed, open/locked/cooldown colors) and `DoorSpawnPoint` scene marker.
  2. Created Master-Client authoritative `NetworkDoor` (`DoorState`: `Open`, `Locked`, `Cooldown`): either team can press `E` from either side; locking enables `BoxCollider` + carving `NavMeshObstacle` for `5s`, gently nudges overlapping players out of the doorway, animates the overhead shutter visual down/up, shows non-overlapping proximity prompts (`0.61f`), resets on new round, and blocks during `MatchState.Ended`.
  3. Wired `NetworkBootstrap.EnsureDoorsSpawned()` (`doorPrefab`), `WeaponSetup.SetupDoors()` / `SetupWeapons()` (`DoorSettings.asset` + `LockableDoor.prefab` with `MasterClientObject` + `FusionPrefab`), and `RuinedTownBlockoutBuilder.CreateDoorMarker()` (`D1_W/E`, `D2_W/E` with `DoorSpawnPoint` + shutter visual).
  4. Verified C# compilation (`0 Error(s)` via scratch Roslyn check covering all scripts except `RuinedTownBlockoutBuilder.cs`, whose `ProBuilder` DLL isn't cached on this `6000.6`-only host; avoided running `6000.6.10f1` on the repo per `6000.3.29f1` lock rule).
- Files changed: Assets/_Project/Scripts/Gameplay/DoorSettings.cs, Assets/_Project/Scripts/Gameplay/DoorSpawnPoint.cs, Assets/_Project/Scripts/Gameplay/NetworkDoor.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Editor/WeaponSetup.cs, Assets/_Project/Scripts/Editor/RuinedTownBlockoutBuilder.cs, docs/PROGRESS.md
- Bugs/Notes: On a machine with Unity `6000.3.29f1`, run `Flag Bandits -> Setup Weapons (Phase 5)` (or `Setup Doors (Phase 5.4)`) then `Flag Bandits -> Build Ruined Town Blockout` to generate `DoorSettings.asset`, `LockableDoor.prefab`, and updated `Map_RuinedTown.unity`, then test 5.2–5.4 in Play Mode / 2-player MPPM.

### 2026-12-18 | Phase 5 (5.3) — Master-Client Weapon & Grenade Pickups | Author: Rishi | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done:
  1. Added `PickupType` and `PickupSettings` (`PickupSettings.asset`: 20s respawn, 1.35m radius, bob/rotate, accent colors).
  2. Added `PickupSpawnPoint` markers onto all 6 `PK_*` pads (`PK_Shotgun_W/E`, `PK_Rifle_W/E`, `PK_Grenades_W/E`) via `RuinedTownBlockoutBuilder.cs` and rebuilt `Map_RuinedTown.unity` + NavMesh cleanly.
  3. Implemented Master-Client authoritative `NetworkPickup` (`WeaponPickup.prefab` with `MasterClientObject` + Fusion prefab registration via `WeaponSetup.cs`): arbitrates pickup RPCs, manages 20s respawn timer, resets on new round, renders floating Rifle/Shotgun/2x Grenades blockout visuals + pad status ring, and displays full/respawning prompts.
  4. Added `CanAcceptPickup`, `GrantPickup`, and pickup toast HUD to `WeaponLoadout.cs`, and `EnsurePickupsSpawned()` to `NetworkBootstrap.cs`. Verified 0 compile errors and 0 new console errors via Unity CLI.
- Files changed: Assets/_Project/Scripts/Gameplay/PickupType.cs, Assets/_Project/Scripts/Gameplay/PickupSettings.cs, Assets/_Project/Scripts/Gameplay/PickupSpawnPoint.cs, Assets/_Project/Scripts/Gameplay/NetworkPickup.cs, Assets/_Project/Scripts/Combat/WeaponLoadout.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Editor/WeaponSetup.cs, Assets/_Project/Scripts/Editor/RuinedTownBlockoutBuilder.cs, Assets/_Project/Settings/PickupSettings.asset, Assets/_Project/Prefabs/WeaponPickup.prefab, Assets/_Project/Scenes/Map_RuinedTown.unity, Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion, docs/PROGRESS.md
- Bugs/Notes: Compiled and built cleanly (`0` compile errors). Play Mode test of 5.2 (grenades/dummies) & 5.3 (pickups/20s respawn) pending — test alongside 5.4 lockable doors in next session's 2-player MPPM check.

### 2026-12-17 | Phase 5 (5.1–5.2) — Weapons loadout, Pistol/Rifle/Shotgun/Melee, Grenades & Test Dummies | Author: Rishi | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done:
  1. Added `WeaponType` and expanded `WeaponSettings` (pellets, spread, melee sweep radius, ammo limits, tracer color/width); created/updated `WeaponSettings_{Pistol,Rifle,Shotgun,Melee}.asset` via `WeaponSetup.cs`.
  2. Implemented `WeaponVisuals` (blockout held weapon meshes + fire/melee swing kick) and `WeaponLoadout` (slots `[1]` Pistol, `[2]` Rifle/Shotgun, `[3]` Melee, `Q`/scroll cycling, ammo auto-fallback to Pistol, flag-carrier Pistol-only lock, bottom-right weapon/grenade HUD, and temporary `F6`/`F7`/`F8` Editor test hotkeys).
  3. Updated `PlayerShooter` (multi-pellet shotgun spread + aggregated hit damage, melee spherecast/overlap + LoS check) and `NetworkShooter` + `NetworkPlayer` (synced equipped weapon, deterministic remote shotgun spread, remote melee slash, loadout reset on respawn/new round).
  4. Implemented `GrenadeSettings` (`GrenadeSettings.asset`) and `NetworkGrenade` (`Grenade.prefab`: bouncy physics, 2.2s fuse, LoS-occluded splash damage, 0.5× self-damage, expanding blast VFX, networked spawn + offline fallback).
  5. Updated `TargetDummy` with knocked-down death state and placed 2 dev test dummies (`DevTestDummies`) in `Map_RuinedTown.unity` (`0` compile errors, `0` console errors).
- Files changed: Assets/_Project/Scripts/Combat/WeaponType.cs, Assets/_Project/Scripts/Combat/WeaponSettings.cs, Assets/_Project/Scripts/Combat/WeaponVisuals.cs, Assets/_Project/Scripts/Combat/WeaponLoadout.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, Assets/_Project/Scripts/Combat/GrenadeSettings.cs, Assets/_Project/Scripts/Combat/NetworkGrenade.cs, Assets/_Project/Scripts/Combat/TargetDummy.cs, Assets/_Project/Scripts/Network/NetworkShooter.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Editor/WeaponSetup.cs, Assets/_Project/Settings/WeaponSettings_*.asset, Assets/_Project/Settings/GrenadeSettings.asset, Assets/_Project/Settings/GrenadeBounce.physicMaterial, Assets/_Project/Materials/GrenadeMat.mat, Assets/_Project/Prefabs/Grenade.prefab, Assets/_Project/Prefabs/Player.prefab, Assets/_Project/Scenes/Map_RuinedTown.unity, docs/PROGRESS.md
- Bugs/Notes: 5.1 tested solo; 5.2 (grenades + dummies) and 2-player MPPM verification pending (to test at start of next session alongside 5.3 pickups & 5.4 lockable doors). Temporary `F6`/`F7`/`F8` Editor hotkeys in `WeaponLoadout` can be kept or disabled once 5.3 pickups are wired. Remove `DevTestDummies` from `Map_RuinedTown.unity` before Phase 9/release.

### 2026-12-16 | Phase 4b — Ruined Town blockout, multi-spawn & ladder climb | Author: Rishi | Tool: Antigravity | Model: Gemini 4 Hydrogen (High)
- Done:
  1. Installed `com.unity.probuilder` (`6.1.4`); configured `Ladder` tag/layer, `Ladder` NavMesh area (cost `3`), and Humanoid NavMesh agent (`0.5` radius, `2.0` height, `0.3` step, `45°` slope).
  2. Updated `TeamBaseZone` (`Transform[] spawnPoints`, `GetSpawnPoint(int slot)`), `NetworkBootstrap` (team-slot spawn assignment), and `NetworkSetup` (`spawnPoints` array).
  3. Added `PlayerSettings.ladderClimbSpeed = 3.5f`, `LadderZone`, `PlayerMovement` ladder climb (`3.5 m/s`, `×0.75` carrier, auto-step top, jump detach), and `PlayerShooter` climb fire lock + `QueryTriggerInteraction.Ignore`.
  4. Created `RuinedTownBlockoutBuilder.cs` (`Flag Bandits/Build Ruined Town Blockout`) and generated `Map_RuinedTown.unity` + 8 URP Simple Lit blockout materials + `NavMeshSurface`/`NavMeshModifier`s/16 `NavMeshLink`s.
  5. Fixed `MasterClient` spawn-under-map race (`NetworkTransform` overwriting initial position before `PlayerMovement.Start()`) via `PlayerMovement.SetSpawnPoint` in `NetworkBootstrap` and `networkTransform.Teleport` in `NetworkPlayer.Spawned()`.
  6. Verified: 0 compile/console errors, all 14 `NavMesh.CalculatePath` routes + all 16 `NavMeshLink`s returned `PathComplete`, and Play Mode spawned Team A at `(-38.50, 1.10, 0.00)` cleanly across `1438+` frames.
- Files changed: Packages/manifest.json, Packages/packages-lock.json, ProjectSettings/TagManager.asset, ProjectSettings/NavMeshAreas.asset, Assets/_Project/Scripts/Gameplay/TeamBaseZone.cs, Assets/_Project/Scripts/Gameplay/LadderZone.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Player/PlayerSettings.cs, Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, Assets/_Project/Scripts/Editor/NetworkSetup.cs, Assets/_Project/Scripts/Editor/RuinedTownBlockoutBuilder.cs, Assets/_Project/Materials/Blockout/*, Assets/_Project/Scenes/Map_RuinedTown.unity, docs/PROGRESS.md
- Bugs/Notes: `NavMeshSurface.BuildNavMesh()` builds `NavMeshData` in-memory on the component rather than a standalone `.asset` file — click Bake on `Map_RuinedTown`'s `NavMeshSurface` in the Editor (or save `.asset` in Phase 7) so `NavMeshData` persists across machines for bots. Full 2-player MPPM route/draw-call spot-check can continue alongside Phase 5.

### 2026-12-16 | Phase 4a — Ruined Town map spec v2 | Author: Rishi | Tool: Claude Code | Model: Opus 5.5
- Done: Rewrote `docs/design/MAP_RUINED_TOWN.md` as a build-ready spec checked against PlayerSettings/CTFSettings/Player.prefab (jump 1.8 m, speeds 6/9/4.5, capture 2.2 m, CC r0.5 h2): exact boxes for arena, bases (raised 1 m pedestal, 2 ramps, 2 entrances, 5 spawns), rooftop/street/alley lanes, planks, clock tower + mortar range table, market hall, 8 ladders, 4 doors, pickups, NavMesh surface/modifiers/links (Blue + Red), 4b build steps, perf notes, acceptance checklist.
- Files changed: docs/design/MAP_RUINED_TOWN.md, docs/PROGRESS.md
- Bugs/Notes: Not validated in Unity (spec only). ProBuilder not installed yet. Rooftop lane is not the fastest carrier route by geometry; zipline is the Phase 9 fallback if unused.

### 2026-12-15 | Phase 3 — Step 3.3: Captures, Score, Timer & Win Loop (+ 6.3 LTS revert) | Author: Rishi | Tool: Antigravity | Model: Pro (High)
- Done:
  1. Reverted Unity `6000.6.10f1` package/project version bump back to `6000.3.29f1` (6.3 LTS) and updated `FindObjectsByType` calls with `FindObjectsSortMode.None`.
  2. Created Master-Client authoritative `NetworkMatchManager` (`MatchManager.prefab`) tracking team scores, `360s` match timer, win/draw detection at `scoreToWin = 3` or timer expiry, and automatic `5s` round restart.
  3. Added enemy flag capture detection in `NetworkFlag` (checks `flagCaptureRadius` at friendly `TeamBaseZone.FlagPedestal` and `requireOwnFlagAtBaseToScore`) and match-end freeze / round reset in `NetworkPlayer`.
  4. Extended `CtfDebugHud` with top-center team scoreboard, countdown timer, and end-of-match banner; wired `MatchManager.prefab` into `NetworkBootstrap` and `NetworkSetup.cs` (`NetworkTest.unity`).
  5. Verified: Unity `6000.3.29f1` compile (`0` errors), Play Mode Photon startup (`consoleErrors: 0`), solo capture/slowdown/scoring, and 2-player MPPM test confirming hit detection, flag drop/respawn, and capture blocked while own flag is away.
- Files changed: Packages/manifest.json, Packages/packages-lock.json, ProjectSettings/ProjectVersion.txt, ProjectSettings/VirtualProjectsConfig.json, ProjectSettings/PackageManagerSettings.asset, Assets/Settings/UniversalRenderPipelineGlobalSettings.asset, Assets/_Project/Scripts/Gameplay/CTFSettings.cs, Assets/_Project/Scripts/Gameplay/NetworkMatchManager.cs, Assets/_Project/Scripts/Gameplay/NetworkFlag.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Player/ThirdPersonCamera.cs, Assets/_Project/Scripts/UI/CtfDebugHud.cs, Assets/_Project/Scripts/Editor/NetworkSetup.cs, Assets/_Project/Prefabs/MatchManager.prefab, Assets/_Project/Scenes/NetworkTest.unity, docs/PROGRESS.md
- Bugs/Notes: Phase 3 CTF core verified across 2-player MPPM (win-banner/round-reset timeout can be spot-checked anytime by setting scoreToWin=1). Ready for Phase 4a (Ruined Town map spec review).

### 2026-11-26 | Phase 3 — Step 3.2: Flag Prefabs & NetworkFlag State Machine | Author: Akshay | Tool: Antigravity | Model: Pro (Planning)
- Done: Implemented Step 3.2 CTF flag mechanics & scene setup:
  1. Created `CTFSettings` ScriptableObject (`Assets/_Project/Settings/CTFSettings.asset`) with tunable radii, 10s drop return delay, carry offset, and match config.
  2. Created Master-Client authoritative `NetworkFlag` (`AtBase`, `Carried`, `Dropped`) with Fusion 2 `[Networked]` state/timer/anchor sync, ground raycast drop placement, out-of-bounds auto-return, and carrier disconnect handling.
  3. Integrated `NetworkPlayer` + `PlayerMovement` (`SetCarryingFlag`, 0.75x carrier slowdown, local gold carrying HUD badge) and added `CtfDebugHud` top-center flag state strip.
  4. Extended `NetworkBootstrap` (Master Client spawns `Flag_Blue`/`Flag_Red` at `TeamBaseZone` pedestals) and `NetworkSetup` (created flag prefabs with `FusionPrefab` label + `MasterClientObject` flag, built `Base_TeamA`/`Base_TeamB` pedestals & spawns in `NetworkTest.unity`).
  5. Verified cleanly via Unity `6000.6.10f1` batchmode compile + Fusion ILWeaver + `NetworkSetup.SetupNetworkScene()` (`ExitCode: 0`, 0 errors), plus fixed death/respawn flag-regrab race (`NetworkTransform.Teleport` while still dead 0.25s before respawn + 0.5s Master-Client post-respawn pickup grace in `NetworkFlag`), verified `dotnet build` with `0 Error(s)`.
- Files changed: Assets/_Project/Scripts/Gameplay/CTFSettings.cs, Assets/_Project/Scripts/Gameplay/NetworkFlag.cs, Assets/_Project/Scripts/UI/CtfDebugHud.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Editor/NetworkSetup.cs, Assets/_Project/Settings/CTFSettings.asset, Assets/_Project/Prefabs/Flag_Blue.prefab, Assets/_Project/Prefabs/Flag_Red.prefab, Assets/_Project/Scenes/NetworkTest.unity, docs/PROGRESS.md
- Bugs/Notes: Verified in 2-player MPPM Play Mode (pickup, carrier slowdown, drop on death, clean respawn without re-grab, and return). Next: Step 3.3 (Captures, Score, Match Timer & Win Loop).

### 2026-11-24 | Phase 3 — Step 3.1: Team Assignment & Base Setup | Author: Akshay | Tool: Antigravity | Model: Flash
- Done: Implemented foundation for CTF:
  1. Team Affiliation: Created `Team.cs` enum (`TeamA` Blue, `TeamB` Red) and `TeamBaseZone.cs` trigger component for flag pedestals and team bases.
  2. Networked Team Property: Added `[Networked] public Team PlayerTeam` to `NetworkPlayer.cs`, using Fusion 2 `ChangeDetector` to replicate team changes instantly to remote proxies.
  3. Visual Material Tinting: Player capsule renders in their team color (Blue: `0.2, 0.5, 1.0`, Red: `0.95, 0.25, 0.25`). Damage flash adapts so Red players flash bright yellow and Blue players flash red on hit.
  4. Team Spawning: `NetworkBootstrap.cs` assigns Player 1 to Team A (spawning at SpawnPoint_A) and Player 2 to Team B (spawning at SpawnPoint_B).
  5. Team HUD: Rendered "TEAM BLUE" or "TEAM RED" badge above the bottom health bar and updated top-left debug overlay with team color.
  6. Verified: Clean compile with 0 errors across all assemblies.
- Files changed: Assets/_Project/Scripts/Gameplay/Team.cs, Assets/_Project/Scripts/Gameplay/TeamBaseZone.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, docs/PROGRESS.md
- Bugs/Notes: Ready for multiplayer verification in Unity Editor / MPPM. Next up: Step 3.2 (Flag Prefabs & NetworkFlag state machine).

### 2026-11-23 | Phase 2 — 2-Player Combat Sync & Health HUD | Author: Akshay | Tool: Antigravity | Model: Flash
- Done: Completed all remaining items for Phase 2:
  1. Enabled remote player collision: Remote players keep their CharacterController active so raycast bullets hit them, triggering IDamageable, hit markers, and damage RPCs.
  2. Visual Damage Flash: Character flashes red for 0.12s on health reduction for both local and remote clients.
  3. Death & Respawn Cycle: Mesh hides on death (health <= 0) and disables collider during the 3s respawn delay, then reappears at spawn with full health.
  4. In-Game Health HUD: Implemented a clean bottom-center GUI displaying current/max HP and a respawn countdown timer when dead.
  5. Cleaned debug overlay: Disabled the large debug box by default (toggleable in PlayerMovement via showDebugHUD).
  6. Verified: Clean build with 0 compilation errors.
- Files changed: Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Player/PlayerMovement.cs, docs/PROGRESS.md
- Bugs/Notes: Phase 2 is now complete. Ready for Phase 3 (CTF Logic).

### 2026-11-22 | Phase 2 — Player Movement & Fusion Simulation Sync | Author: Akshay | Tool: Antigravity | Model: Flash
- Done: Fully resolved player input and movement issues:
  1. Input Action Activation & Fallback: Added explicit "Player" action map and InputAction activation on enable in PlayerMovement and PlayerShooter, plus direct hardware fallbacks (Keyboard.current and Mouse.current) to ensure input reaches the character regardless of runtime PlayerInput device-pairing states.
  2. Fixed Simulation Tick Position Lock: Solved character locking at spawn point (8, 1, 0). Because Player uses Fusion's NetworkTransform with interpolation, moving in Unity's standard Update() caused NetworkTransform.Render() to continuously overwrite transform.position back to the unsimulated tick state. Routed movement simulation through Fusion's FixedUpdateNetwork() via NetworkPlayer.
  3. Jump Input Buffering: Buffered Space bar inputs during Update() so quick taps are never lost between network ticks.
  4. Offline Scene Fallback: Added automatic offline detection in NetworkPlayer so players function immediately in OfflineTest.unity without requiring a Fusion NetworkRunner.
  5. Live On-Screen Debug HUD: Implemented an OnGUI debug overlay showing real-time input, controller state, simulation mode, and coordinates.
  6. Verified: Clean build with 0 compilation errors; successfully tested in Unity Editor.
- Files changed: Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, docs/PROGRESS.md
- Bugs/Notes: Player movement, jump, and rotation verified functional. Next up: 2-player movement & combat sync testing.

### 2026-11-22 | Phase 2 — Fixed Region & Input Rebinding Diagnosed | Author: Akshay | Tool: Antigravity | Model: Flash
- Done: Configured Photon FixedRegion to "asia", verifying both instances connect to 'dev-room' ("Players in room: 2", Local + Remote spawned). Added OnEnable() hooks in PlayerMovement and PlayerShooter for runtime action rebinding. Tested mouse look and camera orbit (both working). Cleaned up diagnostic logs and files; 0 compilation errors.
- Files changed: Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, Assets/_Project/Prefabs/Player.prefab, docs/PROGRESS.md
- Bugs/Notes: Diagnosed WASD/Space lock on local player.

### 2026-11-21 | Phase 2 — Networked combat & editor automation drafted | Tool: Antigravity | Model: Claude Opus 4.6 (Thinking)
- Done: Wrote NetworkSetup.cs (editor automation for prefab and scene setup), NetworkHealth.cs (networked health with [Networked] properties and death/respawn), NetworkShooter.cs (networked shot count, remote tracers, muzzle flash, damage RPC). Patched PlayerShooter.cs (calls NetworkShooter and damage RPCs), NetworkBootstrap.cs (spawns with multiple spawn points + debug GUI), and NetworkPlayer.cs (death handling and remote component disabling).
- Files changed: Assets/_Project/Scripts/Editor/NetworkSetup.cs, Assets/_Project/Scripts/Network/NetworkHealth.cs, Assets/_Project/Scripts/Network/NetworkShooter.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Combat/PlayerShooter.cs, docs/PROGRESS.md
- Bugs/Notes: Session hit quota mid-task. NOT compiled or tested; session may have been cut off mid-file. Went beyond sub-task 1 into networked combat. Next session needs compile + console check, run NetworkSetup tool, test 2-player movement first, then combat.

### 2026-11-21 | Phase 2 — Netcode decision + Shared Mode bootstrap | Tool: Claude app (cloud, file bridge) | Model: Opus 5.5
- Done: researched WebGL hosting (Host Mode on WebGL is relay-only and throttled in background tabs) → switched to Fusion 2 Shared Mode; updated AGENTS.md netcode/stack/coding rules and renamed Flag Fury → Flag Bandits; wrote NetworkBootstrap (Shared Mode join "dev-room" + spawn local player) and NetworkPlayer (local/remote split, camera hookup); patched ThirdPersonCamera target lookup.
- Files changed: AGENTS.md, docs/PROGRESS.md, Assets/_Project/Scripts/Network/NetworkBootstrap.cs, Assets/_Project/Scripts/Network/NetworkPlayer.cs, Assets/_Project/Scripts/Player/ThirdPersonCamera.cs
- Bugs/Notes: Code NOT compiled or tested (no Unity CLI access in this tool). No scene/prefab edits made. CrosshairUI lives on the Player prefab as a singleton — move to scene HUD later so a remote player despawning can't remove it. Movement still runs in Update (not FixedUpdateNetwork); fine for Shared Mode MVP, revisit if jitter.

### 2026-11-21 | Phase 1 — Basic gun, health system, third-person camera & combat test | Tool: Antigravity | Model: Flash
- Done: implemented third-person orbit camera with mouse look and cursor lock; raycast gun shooting through crosshair with high-visibility tracers and muzzle flash; IDamageable health system with TargetDummy prefab (flash & respawn); fall reset at Y < -10; low perimeter walls in OfflineTest; crosshair HUD with hit markers; verified clean Play Mode via CLI screenshot.
- Files changed: Assets/_Project/Scripts/Combat/*, Assets/_Project/Scripts/Player/*, Assets/_Project/Scripts/UI/*, Assets/_Project/Settings/*, Assets/_Project/Prefabs/*, Assets/_Project/Scenes/OfflineTest.unity, docs/PROGRESS.md
- Bugs/Notes: fixed CrosshairUI canvas reparenting bug; removed legacy Cinemachine remnants; zero console errors.

### 2026-11-21 | Phase 1 — Player movement, jump & Cinemachine camera | Tool: Antigravity | Model: Flash
- Done: implemented PlayerSettings ScriptableObject and PlayerMovement component; created OfflineTest scene with ground, jumping platforms, and ramp via Unity CLI; added Cinemachine follow camera tracking Player; created Player prefab; verified clean console (0 errors).
- Files changed: Assets/_Project/Scripts/Player/PlayerSettings.cs, Assets/_Project/Scripts/Player/PlayerMovement.cs, Assets/_Project/Settings/PlayerSettings.asset, Assets/_Project/Prefabs/Player.prefab, Assets/_Project/Scenes/OfflineTest.unity, docs/PROGRESS.md
- Bugs/Notes: Unity CLI pipeline connected to live Editor on port 7800.

### 2026-11-21 | Phase 0 — Unity project setup & repo hygiene | Tool: Antigravity | Model: Flash
- Done: verified CLAUDE.md, .gitignore, and .gitattributes (Git LFS); created Unity 6000.3.29f1 URP project at repo root; ran `unity pipeline install`; registered project in Unity Hub; created `Assets/_Project/{Scripts,Prefabs,Scenes,Materials}` folders.
- Files changed: .gitattributes, .gitignore, .vsconfig, Assets/*, Packages/*, ProjectSettings/*, docs/PROGRESS.md
- Bugs/Notes: Android NDK failed to install, noted as blocker for Phase 10.

### 2026-11-21 | Phase 0 — Unity CLI install | Tool: Claude chat | Model: Opus

- Done: installed Unity CLI 1.0.1 via PowerShell
- Notes: Command Prompt can't run the installer; use PowerShell

### 2026-11-21 | Planning | Tool: Claude chat | Model: Opus

- Done: game design, phase plan, sync system
- Files changed: AGENTS.md, CLAUDE.md, docs/PROGRESS.md
