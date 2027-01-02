# Art and Sound Plan

Written 2027-01-02. Nothing is downloaded or bought yet. This is a plan for Rishi to approve.

**How to read it**
- **[CHECK]** = not confirmed on the pack's own page. Confirm it before you rely on it.
- **[T]** = a start value or an estimate. Measure it on a phone.
- Prices and licences were read on 2027-01-02. They can change.
- "Seen" = the pack's own page was opened. "Search only" = only a search result was read (kenney.nl and
  OpenGameArt refused to open).

---

## 0. Short answer

- **Style:** flat-colour, chunky, CC0. **KayKit** for characters, animations and Sky Islands.
  **Quaternius Toon Shooter** for guns and props. **Kenney** for town, vehicles, small sounds.
- **Price: $0.** All are free or "name your own price". A tip is optional.
- **First:** the character with animations. Then guns. Then sounds.
- **Missing everywhere:** a ladder climb animation and a good buggy.
- **Rule:** art sits on top of the game. Colliders, hitboxes and speeds do not change.

---

## 1. What is missing

Ranked by how much the player notices it. Today: players are capsules, guns are small boxes, maps are grey boxes,
and almost all sounds are made in code (`UISoundEffects.cs`, `TrainSounds.cs`).

### 1.1 The list

| # | Need | What is needed | Budget [T] |
|---|---|---|---|
| 1 | **Character** | 2 to 5 bandits. Idle, run, sprint, jump (start, air, land), climb, shoot and reload (3 guns), melee, grenade throw, hit, die, victory, drive/sit | ≤ 3,000 triangles (never over 5,000). 1 skinned mesh, 1 material. Atlas 512 px. ≤ 40 bones, 2 weights per vertex. FBX |
| 2 | **Gun and hit sounds** | Pistol, rifle, shotgun, melee, mounted gun, reload, empty click, grenade, mortar, hit, kill, hurt, die | WAV source, mono, 44.1 kHz, under 2 s |
| 3 | **Weapons** | Pistol, rifle, shotgun, knife, hand grenade, mounted gun, mortar. Later: SMG, sniper, grenade launcher, cannon | ≤ 800 triangles each. 1 shared material. FBX |
| 4 | **Effects** | Muzzle flash, hit spark, dust, explosion, smoke, boost flame, jet flame, capture confetti, pickup glow | Atlas 512 px, 1 or 2 materials. Max 40 particles per effect, pooled |
| 5 | **Ruined Town** | Walls, roofs, windows, ladders, doors, clock tower, market hall, rubble, backdrop | ≤ 60,000 triangles on screen. ≤ 4 materials. Atlas 1024 px. FBX |
| 6 | **Footsteps and movement** | Steps (stone, wood, sand), jump, land, ladder | 3 or 4 variations each, mono WAV |
| 7 | **Flags** | Pole, cloth that moves, dropped state | ≤ 300 triangles, the team materials |
| 8 | **Music** | Menu loop, match loop (optional), win and lose jingle | OGG, streaming. About 1 MB per minute |
| 9 | **Buggy** | Body with open seats (the driver must be visible), 4 wheels, gun mount | ≤ 3,000 triangles with wheels. 1 material. Wheels instanced |
| 10 | **Desert Rally** | Rocks, cliffs, cactus, the Skull, train, worm, magnet, boost pads | As Ruined Town |
| 11 | **Sky Islands** | Islands, cover, balloons, whales, rings, stepping stones, clouds, sky | Island underside ≤ 300 triangles. ≤ 12 cloud cards |
| 12 | **Other sounds** | Buggy engine and crash, train, worm, jetpack, doors, pickup, flag taken and returned, buttons | As row 2. Loops must be seamless |
| 13 | **Shop items** | 10 hats, 5 wraps, 3 effects, 3 badges (`SHOP_ECONOMY.md` 4.3) | Hat ≤ 500 triangles, 1 shared material |

### 1.2 The frame budget

- Under **150 draw calls**, 60 FPS (never under 30). No real-time shadows. Blob shadows only.
- Characters: **3 draw calls per player** (body, weapon, hat) = 30 in 5v5, 48 in 8v8 [T].
- Downloaded characters are often split into many parts (head, arms, legs). Each part is one more draw call.
  Count the parts before you accept a character. Join them if there is more than one.
- All triangles on screen: under about 150,000 [T].
- Art and sound should add less than 60 MB to the APK [T]. The APK was about 42 to 44 MB.
- **Desert Rally is already over budget:** 223 to 237 draw calls in the editor with 2 players (`PROGRESS.md`).
  Fix that before adding desert art.

---

## 2. Packs that fit

CC0 = free to use, change and sell inside a game. No credit needed.

### 2.1 Character and animations (the most important choice)

| | **A. KayKit Adventurers** + Character Animations | **B. Quaternius Universal Base Characters** + Animation Library 1 and 2 | **C. Synty POLYGON Western** + animations from B |
|---|---|---|---|
| Links | [Characters](https://kaylousberg.itch.io/kaykit-adventurers), [Animations](https://kaylousberg.itch.io/kaykit-character-animations) | [Characters](https://quaternius.itch.io/universal-base-characters), [Anim 1](https://quaternius.itch.io/universal-animation-library), [Anim 2](https://quaternius.itch.io/universal-animation-library-2) | [Asset Store](https://assetstore.unity.com/packages/3d/environments/historic/polygon-western-pack-112212) |
| Price | Free (5 characters). Extra $3.97 or $7.95 [CHECK: the page shows both]. Animations free | Free Standard. Source $19.99 (characters), $14.99 (anim 2). Anim 1: Pro $9.99, Source $14.99 | $29.99 plus tax |
| Licence | CC0 (seen) | CC0 (seen) | Standard Unity Asset Store EULA, "Single Entity" (seen) |
| Format | FBX, GLTF | FBX, GLB; Blend in Source. Free character formats [CHECK] | Unity package |
| Rig | Own rig "Rig_Medium". Not stated as Unity Humanoid [CHECK] | **Humanoid** (stated) | Mecanim-ready (search only). Humanoid [CHECK] |
| Run | Yes | Yes (jog, sprint) | From B |
| Jump | Yes | Yes (clip names `Jump_*`, search only) [CHECK] | From B |
| Climb | **No** (planned by the author) | Anim 2 has `CLIMB_UP_1M`: a ledge climb, **not a ladder** | From B |
| Shoot | Yes (aim, shoot, reload) | Pistol shoot (search only). Rifle and running with a gun [CHECK] | From B |
| Die | Yes | Yes | From B |
| Victory | "Cheering" | Not found. "Wave" is the closest | From B |
| Triangles | [CHECK] | 11,500: **too heavy** for 16 players on a cheap phone | [CHECK] |
| Look | Chunky, big heads, one 1024 px gradient atlas. Fantasy clothes | Taller, more adult | Western, fits "bandits" best |

**Two more options, less checked:**
- [Kenney character assets](https://kenney.itch.io/kenney-character-assets): CC0, FBX, rigged, run, jump, shoot, death,
  no climb, no victory (seen). The page says "currently unavailable". Kenney's newer
  [Mini Characters](https://kenney.nl/assets/mini-characters): CC0, animated, very light (search only) [CHECK].
- [Quaternius Toon Shooter Game Kit](https://quaternius.com/packs/toonshootergamekit.html): CC0, free, 17 animations
  (seen). Only 3 characters: Soldier, Hazmat, Enemy. Helmets would clash with our hats. Clip names [CHECK].

**Climbing:** no pack has a clear ladder climb. Do one of these:
1. Make a 2-pose loop in the Unity Animation window (free, simple, good enough). **Start with this.**
2. Use [Mixamo](https://www.mixamo.com) (needs an Adobe account made by Rishi). Licence terms [CHECK].

### 2.2 Weapons

| Pack | Price | Licence | Format | Notes |
|---|---|---|---|---|
| **[Toon Shooter Game Kit](https://quaternius.com/packs/toonshootergamekit.html)** | Free | CC0 (seen) | FBX, OBJ, glTF, Blend | Pistol, AK, shotgun, SMG, sniper, knife, grenade launcher ([list](https://poly.pizza/bundle/Toon-Shooter-Game-Kit-qraiSXoAru)). Same toon look. Hand grenade [CHECK] |
| [Quaternius Ultimate Guns](https://quaternius.itch.io/50-lowpoly-guns) | Free | CC0 (seen) | FBX, OBJ, Blend | 40 to 50 guns. Seems to have no textures, so several materials per gun [CHECK] |
| [Kenney Blaster Kit](https://kenney-assets.itch.io/blaster-kit) | Free | CC0 (seen) | FBX, OBJ, glTF | Toy sci-fi blasters. Grenade models [CHECK] |

Mortar, mounted gun and cannon: build from simple shapes, as today, unless a pack has one [CHECK].

### 2.3 Buggy (the weakest area)

| Pack | Price | Licence | Format | Notes |
|---|---|---|---|---|
| **[Kenney Car Kit](https://kenney-assets.itch.io/car-kit)** | Free | CC0 (seen) | FBX, OBJ, glTF | Over 40 models, separate wheels. No buggy found. A kart or truck may work [CHECK] |
| [Kenney Toy Car Kit](https://kenney.nl/assets/toy-car-kit) | Free | CC0 (search only) | [CHECK] | Toy look. Buggy not found |
| [Quaternius LowPoly Cars](https://opengameart.org/content/lowpoly-cars) | Free | CC0 (search only) | FBX, OBJ, Blend | Town cars, not a buggy |

Best choice: keep our own open buggy shape, and use Kit wheels and colours on it.
Do **not** use [this free buggy](https://groovymcgee.itch.io/buggy-car): its page states no licence.

### 2.4 Maps

| Map | First choice | Also | Notes |
|---|---|---|---|
| Ruined Town | [Kenney Fantasy Town Kit](https://opengameart.org/content/fantasy-town-kit): free, CC0 (search only). FBX [CHECK] | [Kenney Building Kit](https://kenney-assets.itch.io/building-kit): CC0, FBX (search only). [KayKit City Builder Bits](https://kaylousberg.itch.io/city-builder-bits): CC0, more modern (search only) | Pieces must fit our box sizes |
| Desert Rally | Toon Shooter props (barriers, crates, containers, water tank) | [Kenney Nature Kit](https://kenney.nl/assets/nature-kit): CC0, 330 models (search only). Cactus and desert rocks [CHECK] | The Skull, worm, train: no pack found. Build them |
| Sky Islands | [KayKit Platformer](https://kaylousberg.itch.io/kaykit-platformer): free, CC0, FBX, one 1024 px atlas (seen) | [Kenney Platformer Kit](https://kenney-assets.itch.io/platformer-kit): free, CC0, FBX, 140+ models (seen) | Whales and balloons: build them |

**Flags:** make our own (a pole and a cloth). It is small work and uses the team materials.

### 2.5 Effects and sounds

| Need | Pack | Price | Licence | Format |
|---|---|---|---|---|
| Effects | [Kenney Particle Pack](https://kenney.nl/assets/particle-pack) [CHECK] | Free | CC0 (search only) | PNG [CHECK] |
| Buttons, coins | [Kenney Interface Sounds](https://kenney.nl/assets/interface-sounds) | Free | CC0 (search only) | OGG, 100 files |
| Footsteps, hits | [Kenney Impact Sounds](https://kenney.nl/assets/impact-sounds) [CHECK], [Kenney RPG Audio](https://kenney.nl/assets/rpg-audio) [CHECK] | Free | CC0 [CHECK] | [CHECK] |
| Guns, engines, explosions | [Sonniss GDC bundles](https://sonniss.com/gameaudiogdc) [CHECK link] | Free | Own royalty-free licence, not CC0 ([seen](https://sonniss.com/gdc-bundle-license/)) | WAV. Very large download |
| Guns (second choice) | [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library) | Free | CC0 (search only) | [CHECK] |
| Jingles | [Kenney Music Jingles](https://kenney.nl/assets/music-jingles) | Free | CC0 (search only) | OGG, 85 files |
| Music loops | [12 music loops](https://opengameart.org/content/12-music-loops) | Free | CC0 (search only) [CHECK] | [CHECK] |
| Music (western mood) | No CC0 pack confirmed. [Wild West Music](https://composercarman.itch.io/wild-west-music) is CC BY (credit needed) (search only) | Free | CC BY 4.0 [CHECK] | MP3, OGG, WAV |

**Sonniss rules:** you may use the sounds inside a game. You may not share them as sound files. You may not use them
to train AI. Put only the files you use into the project, and keep the repository private.

### 2.6 Selling items inside the game

| Source | Allowed? |
|---|---|
| CC0 (KayKit, Quaternius, Kenney) | **Yes.** KayKit asks you not to resell the files unchanged |
| Unity Asset Store (standard EULA) | **Yes**, in-app purchases are named (section 2.2.1(d), [terms](https://unity.com/legal/as-terms)). The game needs much original content. Players must not be able to take the files out. "Restricted Assets" follow other terms |
| Synty Store (bought there) | Games are allowed. Selling items is **not mentioned** ([licence](https://syntystore.com/pages/one-time-purchase-licence)) [CHECK] |
| Sonniss | Finished games may be sold. The sounds alone may not |
| CC BY (our icons, some music) | Yes, with a credit in the game |

This is not legal advice. Check again before the first paid release.

---

## 3. Recommendation

**Style: "toy bandits".** Flat colours, chunky shapes, no realism, no outlines. Team colour is the strongest colour
on screen. Maps are calmer than players.

| Part | Use |
|---|---|
| Character and animations | KayKit Adventurers (free) + KayKit Character Animations |
| Guns and desert props | Quaternius Toon Shooter Game Kit |
| Ruined Town | Kenney Fantasy Town Kit |
| Sky Islands | KayKit Platformer |
| Vehicle parts | Kenney Car Kit |
| Sounds | Sonniss (guns, engines), Kenney (buttons, steps, jingles) |
| Effects | Kenney Particle Pack |

**Total: $0.** Optional: KayKit Extra, $3.97 to $7.95 [CHECK], for 3 more characters and other textures.

**Why not the others:** B is too heavy for phones. C costs money, has no animations, and gives only one theme.
**The weak point of A:** fantasy clothes with guns. The Rogue type looks most like a bandit [CHECK the five names].
If Rishi wants a western look, choose C and buy it first.

**Order of downloads** (one at a time, test each before the next):
1. KayKit Adventurers and Character Animations. **Try one character on a phone before anything else.**
2. Toon Shooter Game Kit.
3. Gun and step sounds.
4. Particle Pack.
5. Ruined Town kit.
6. Music and jingles.
7. Car Kit (after the Desert Rally draw calls are fixed).
8. Sky Islands kit.

---

## 4. How to bring it in

### 4.1 Rishi's steps (for each pack)

1. Open the pack's page. Read the licence line. If it is different from this file, stop and say so.
2. Download the zip (the free button, or "No thanks, just take me to the downloads" on itch.io).
3. Unzip it in your Downloads folder.
4. Open Unity. In the Project window, right-click `Assets` > Create > Folder > `ThirdParty`. Inside, make
   `Creator_PackName`, for example `KayKit_Adventurers`.
5. Drag only the **FBX** files, their textures and the licence file into that folder.
   For sounds, copy only the files you will use.
6. Wait for the import. Then tell the AI session the folder name.
7. **Never change anything in `ThirdParty`.** Do not move, rename or edit.
8. When the AI is done: play a match, then try it on a phone. Check that you can tell the teams apart.

### 4.2 AI session steps

1. Add a row to `docs/ASSETS.md`: pack, creator, link, licence, folder, use, date.
2. Copy what is needed into `Assets/_Project/` (for example `Art/Characters/`, `Audio/SFX/`). Edit only the copies.
3. Check that new files go through Git LFS (`.gitattributes` already lists FBX, PNG, WAV, OGG, MP3).
4. Set import options on the copies:
   - Model: Read/Write off, mesh compression on, no cameras or lights.
   - Rig: **Generic** for KayKit with KayKit clips (same rig, no retargeting). Humanoid only for clips from
     another maker.
   - Textures: ASTC on Android, small max size.
   - Audio: short sounds mono, "Decompress On Load" (ADPCM or Vorbis). Music Vorbis, "Streaming".
5. Character: one `Model` child under `Player.prefab` and `Bot.prefab`, feet at the bottom of the capsule, about
   2 m tall. One Animator, driven by values that are already synced. Root motion **off**: code moves the player.
6. Sounds: put clips into the empty fields of `UISoundEffects`. The code sound stays as the fallback.
   Other players' guns and steps need 3D sound. That is new code.
7. Volumes, distances and other numbers go into ScriptableObjects (`TUNING RULES`).
8. Check draw calls, triangles, APK size and FPS after each pack. Both maps. 0 console errors.
9. One track at a time owns `Player.prefab` (`PARALLEL_RUN.md`).

### 4.3 What must stay the same

**Collision boxes**
- The player's `CharacterController` stays: height 2 m, radius 0.5 m. Hits use it, not the model.
- Remove every collider from imported models.
- Maps keep the greybox colliders. Art goes on top, without colliders (`MAP_RUINED_TOWN.md` 13).
- Art must not change heights, gaps, walkable places or sight lines.
- Buggy colliders and seat positions stay.

**Team colours**
- Your team always looks blue, the enemy red (`TeamView`). This is only on your screen.
- Characters get **two shared materials**, blue and red, with two copies of the atlas where only the clothes are
  recoloured. Swap the material. Do not tint each player's own material.
- Today `NetworkPlayer` sets the colour on the material. That code must change to the swap.
- Maps keep using `M_TeamBlue` / `M_TeamRed`, so `TeamMaterialSwapper` still works.
- Add a team shape too (◆ / ▲, `UI_DESIGN.md`), for colour-blind players.

**Hats and wraps**
- `HatMount` stays. Put it under the head bone, and check its height again.
- Turn off the model's own hats and helmets.
- Hat limits stay: at most 0.25 m above the head, no colliders (`SHOP_ECONOMY.md` 4.2). A big chibi head may need
  the hats scaled. Run "Flag Bandits > Check Cosmetics".
- Weapons stay under `WeaponMount` as `Visual_Pistol`, `Visual_Rifle`, `Visual_Shotgun`, `Visual_Melee`, moved to
  the hand. A wrap swaps the material on all of them.
- **Wrap risk:** new guns use tiny colour spots on an atlas. A pattern like stripes can come out as one flat
  colour. Test one wrap on the first gun. If it fails, wraps need their own UVs or a shader that ignores UVs.

---

## 5. Decisions for Rishi

1. Theme of the character: free fantasy bandits (A, recommended) or a paid western look (C, $29.99)?
2. Spend the small optional amount on KayKit Extra?
3. Is a simple self-made climb animation enough, or make an Adobe account for Mixamo?
4. Music: CC0 only, or CC BY with a credit line?
5. Buggy: keep our shape with kit wheels (recommended), or look for a paid buggy later?
6. Order: character first (recommended), or sounds first because they are quicker?

## 6. [CHECK] list

- KayKit: Extra price; Humanoid or not; triangle count; number of mesh parts; character names; exact clip names;
  a bone for holding weapons.
- Quaternius: exact clip names (jump, shoot, rifle, victory); Toon Shooter clip names and hand grenade;
  Ultimate Guns materials.
- Kenney: every pack marked "search only" (licence and formats); a buggy in Car Kit; Particle Pack and Impact Sounds.
- Synty: rig; selling items under the Synty Store licence.
- Sonniss: the download link, and that the bundle you take uses licence v2.0.
- Music: licence of each track on its own page.
- Mixamo: licence terms.
- Our repository is private (needed for Sonniss and Asset Store files).
- A credits screen exists for the CC BY icons already in the game.
