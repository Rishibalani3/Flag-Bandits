# Parallel run - rules for all sessions

Rishi started this on 2027-01-02 to speed things up. One lead session starts the others and combines their work.
These rules replace "only ONE session at a time" and the START / WRAP UP steps of `AGENTS.md` while the run lasts.

## Who owns what

Change only the files of your own track. If you need a change in another track's file, keep it to one or two lines and
name it in your report.

| Track | Work | Owns |
|---|---|---|
| `weapons` | Speed by gun, sprint feedback and button, two big guns, drop flag, carrier weapons, grenade 100 | `Scripts/Player/` (without the jetpack part of `PlayerMovement`), `Scripts/Combat/`, `NetworkFlag`, `NetworkPickup`, `WeaponDrops`, `BotLoadout`, `BotCombat`, `Scripts/UI/HUD/HudHealthWeaponBar`, `Scripts/UI/Mobile/`, `SettingsPanelUI`, `Player.prefab`, `GameHUD.prefab` |
| `desert-rally` | Buggy draw calls, crew hits, health bars, mortar, riding bots, team size per map | `Scripts/Vehicles/`, `NetworkMortar`, `BotBrain`, `BotMotor`, `BotRoles`, `BotManager`, `BotSettings`, `RoomSettings`, `PrivateRoomController`, `RoomManager`, `DesertRallyBlockoutBuilder`, `VehicleSetup`, `Map_DesertRally.unity`, `Buggy.prefab`, `CenterMortar.prefab` |
| `jetpack` | `MAP_SKY_ISLANDS.md` section 18 and step 2a | `PlayerJetpack`, `JetpackSettings`, `MapRules`, `JetpackTest*`, `Test_Jetpack.unity`, the jump and jetpack part of `PlayerMovement` |
| `shop` | `SHOP_ECONOMY.md` steps 4 and 5, coins from 110 s | `Scripts/Economy/`, new shop scripts, `MenuController`, `ResultsOverlayUI`, `MenuHudSetup`, `MainMenuCanvas.prefab`, `Lobby.unity`, `EconomySettings`, `Settings/Cosmetics/` |
| `launch-prep` | Documents and build tools, no Unity | `docs/launch/`, `tools/` |
| `sky-greybox` | `MAP_SKY_ISLANDS.md` steps 3 and 15, whales of step 9 without player code | `SkyIslandsBlockoutBuilder`, `Map_SkyIslands.unity`, new scripts for the bridge and the whales |
| `webgl` | First web build and its test, lowest priority for a Unity slot | new files in `tools/`, web-only settings |
| lead | Specs for what comes next | `docs/design/` |

`desert-rally` goes on with steps 6 (worm) and 7 (rockets, mines, oil) when step 5 is done and committed.

- `UIStrings`, `UITheme` and `HudEvents` are shared: only **add** lines, in one block at the end, with a comment
  naming your track.
- Nobody edits `docs/PROGRESS.md`, `AGENTS.md` or this file. Put your log entry in your final report instead, in the
  format of `PROGRESS.md`. The lead adds it.
- A wrong or unclear spec: say so in your report, choose the smallest safe version and go on.

## Git

- Commit to your own branch in small steps. **Never push, never merge, never switch the main folder's branch.**
- Only the lead combines the finished branches, in the local branch `phase10/test-all` (Rishi, 2027-01-02). Nothing goes
  into `main` or to GitHub before Rishi has tested it.
- Stage files by name. Leave out changes Unity makes by itself (`Fonts/*.asset`, `*.slnx`, Photon `.meta` files,
  scenes or prefabs you did not mean to change).

## Unity: two slots only

The PC has 16 GB of memory, so at most two Unity editors run at once. Write code without Unity, then take a slot, test
everything you have in one go, close Unity and give the slot back.

1. Once, in your own folder: `tools\unity-slot.ps1 take <track>`, then `tools\setup-worktree.ps1 <track>`. It copies the
   Photon settings and the imported files from the main folder, so Unity does not import everything again.
2. Open **your own folder** with the Unity CLI, never the main folder.
3. When you are done testing, close your Unity first, then `tools\unity-slot.ps1 release <track>`.
4. `take` waits up to 9 minutes and then stops with "no free slot". Run it in the background, work on code meanwhile,
   and try again. Don't keep a slot while you only write code.

`setup-worktree.ps1` also gives every track its own Photon version name. Without it, two tracks that test at the same
time would land in the same online room. This file is gitignored: never commit it and never print what is in it.

## Done means

- 0 compile errors and 0 console errors from the game, and the checks of the spec run in the editor.
- A short check that Ruined Town still works: Quick Play with bots, one flag run.
- Everything committed. Final report: what works, how it was tested, what was **not** tested, what Rishi has to try,
  lines changed in other tracks' files, and the log entry.
