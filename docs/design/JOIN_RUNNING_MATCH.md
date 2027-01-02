# Join a Running Match — Flag Bandits (spec v1, by Claude, 2 January 2027)

**In one sentence:** you press PLAY, land in a match that is already running, and a bot leaves to make room for you.

**Why:** a small player base can then fill rooms (`MONETIZATION_RESEARCH.md` section 6: 50 people online can fill five rooms).

**Status:** not built. Written from the code of commit `e288f37`. Nothing here was run in Unity. Line numbers belong to that commit.
[T] = starting value in a settings asset. **Default** = my choice, Rishi can change it (list in section 12).

---

## 1. How it works today

**The surprise:** PLAY already puts people into running matches. Nobody planned it, and it has rough edges.

| Topic | Today | Where |
|---|---|---|
| Finding a room | PLAY tries `QUICK-1`, then `QUICK-2`, then any open Quick Play room, then makes a new one | `RoomManager.cs:246-262` |
| Open or closed | A Quick Play room **never closes**. Only Private Rooms close at the start | `NetworkRoomState.cs:413-417` |
| Room size | 10 people. Bots don't count as people for Photon | `RoomSettings.cs:87` |
| Match start | 8 s alone, 3 s once two people are in | `NetworkRoomState.cs:77-82`, `307-314` |
| Bots | The Master Client evens out the teams every 0.3 s, one bot at a time. Alone = 1v1 | `BotManager.cs:69-119` |
| Waiting for loaders | No bot is added or removed for up to 10 s while a person is still loading | `BotManager.cs:81-85` |
| Which bot leaves | The first one in the list without the flag. **If it is the only one, it leaves even with the flag**, and the flag drops | `BotManager.cs:121-131`, `NetworkFlag.cs:236-245` |
| How it leaves | It vanishes, also in the middle of a fight | `BotManager.cs:130` |
| Team of a late joiner | Their own phone counts the people and picks the smaller team | `NetworkBootstrap.cs:339-362` |
| Spawn | Own base. The spot number is the number of people it counted | `NetworkBootstrap.cs:371-383` |
| Stats | Start at 0 | `PlayerStats.cs:64-68` |
| Coins | Counted from the moment you arrive. Under the limit: "Joined too late for coins" | `MatchRewardReporter.cs:29-38`, `MatchCoinRules.cs:18-22` |
| What others see | Toast "Aman joined" or "Aman left" | `ConnectionMessages.cs:151-159` |

### 1.1 What goes wrong

1. **The room's player list dies when the match starts.** `NetworkRoomState` is created in the Lobby scene. Fusion destroys
   such objects when the map loads (`NetworkSceneManagerDefault.cs:431` and `714-725`). So a late joiner gets no team from
   the host and no match settings. It works today only because the default values happen to be the same.
2. **Two people who join at once can land in the same team.** Each phone counts alone and waits at most 0.5 s for the
   others (`NetworkBootstrap.cs:328-337`).
3. **You can join with 5 seconds left** and get a DEFEAT for a match you never played. It also counts as a played match in
   your profile (`PlayerStats.cs:88`). That uses up one of a new player's two easy matches (`BotSettings.easierFirstMatches`).
4. **Joining on the Results screen** shows VICTORY or DEFEAT of a stranger's match (`ResultsOverlayUI.cs:123-126`).
5. The waiting screen says "Starting soon..." although the match is already running.

### 1.2 How often does a bot really get replaced?

Bots only even out the teams, so there is often just one.

| Joins | Before | After | What happens |
|---|---|---|---|
| 2nd person | 1 v bot | 1v1 | Takes the bot's place |
| 3rd person | 1v1 | 2 v 1 + bot | The match grows, a bot is **added** for the other team |
| 4th person | 2 v 1 + bot | 2v2 | Takes the bot's place |

This is fine, and it follows Rishi's rule of 2026-12-19: bots only make the teams even. If matches should feel full from the start, raise
`BotSettings.minPlayersPerTeam` from 1 to 3: then everyone starts in a 3v3 and nearly every newcomer replaces a bot.
**Default: stays 1.** Try 3 after the frame rate on a cheap phone is known.

---

## 2. Rules in short

1. Quick Play rooms stay open while the match runs. They close for the **last 60 s** [T] and open again on the Results screen.
2. The **Master Client** (the host's game) gives the team and the spawn spot, not the newcomer's own phone.
3. A bot leaves only when the newcomer **stands in the map**. The team is never one short.
4. The bot with the flag **never** leaves. A bot in a fight gets time to finish it.
5. The newcomer starts at the own base with 0 points, a pistol and full health.
6. Private Rooms stay closed after the start, as today. **Default.**

---

## 3. Open and closed

| Phase | Door | Reason |
|---|---|---|
| Waiting for players | Open | As today |
| Match running, more than 60 s left | **Open** | |
| Match running, last 60 s | **Closed** | Nobody wants to lose a match they saw for 20 s |
| Results screen (10 s) | **Open** | The newcomer starts the next match with everyone else |
| 10 people inside | Closed by Photon | Room size |

- **How long is it open?** 310 of 370 seconds, so about 5 of 6 PLAY presses find the door of `QUICK-1` open.
- **Why not 110 s, like the coin rule?** Then about 3 in 10 presses would miss, and those players end up alone with a bot. Being with
  people matters more than the coins of one short match. **Default: 60 s.**
- A match can also end early, by the third capture. Nobody can know that, so it has no rule.

**Who does it:** the Master Client, in the check that already runs every 0.5 s. `CloseRoomWhileFull` (`NetworkRoomState.cs:482`)
becomes `UpdateDoor` and covers both room types. It writes `SessionInfo.IsOpen` only when the value changes. `IsVisible` stays true.
Photon accepts this change only from the Master Client.

**Emergency switch:** `joinRunningMatches` off = the room closes at the match start and stays closed until nobody is left.

---

## 4. Finding the room

No change in the order: `QUICK-1` → `QUICK-2` → any open Quick Play room, oldest first → a new room.

- A closed or full room already counts as "try the next one" (`RoomManager.cs:428-429`). **To test:** that Photon really
  answers "closed" for a fixed name that we are also allowed to create.
- `QUICK-1` fills up first. That is what we want: one full room is better than two half-empty ones.
- Text while loading into a running match: `joiningMatch` "Joining a running match..." instead of the countdown.
- **Goal:** from PLAY to walking in at most 10 s on Rishi's phone. Not measured yet.

---

## 5. Joining, step by step

| # | Who | What |
|---|---|---|
| 1 | Newcomer | Connects. Fusion loads the map |
| 2 | Newcomer | Sends name and badge to the Master Client (`RPC_RegisterPlayer`, exists). **New:** repeats it every second until the own name is in the list, because a message gets lost when the host leaves at that moment |
| 3 | Master | Picks the team (section 6) and the lowest free spawn spot, and writes both into the list |
| 4 | Newcomer | Waits for the own entry, at most 5 s [T]. Then it spawns. After 5 s it picks the team alone, as today. If the Master's answer comes later, the Master keeps the team the newcomer already plays in |
| 5 | Everyone | Sees the newcomer and the toast |
| 6 | Master | Sees one bot too many in that team and lets one leave (section 7) |

**What has to change for this:**

- `RoomManager.cs:565`: spawn the room state with `NetworkSpawnFlags.DontDestroyOnLoad`, so it lives through the map load.
- `LobbyPlayerInfo` gets `TeamSlot`. Today the spot is worked out from the player numbers (`GetTeamSlot`), and after someone
  left, two people can get the same one.
- `NetworkRoomState.Render` prepares the launch data only once the own name is in the list. Today it would run too early for a
  late joiner and remember "no team" forever (`localLaunchPrepared`, line 434).
- `NetworkBootstrap.SpawnLocalPlayer` waits for `RoomLaunchContext.HasActiveSession` when it came from the Lobby.
- New synced value `MapReady`, set by the Master when flags, pads, doors and the mortar exist. A newcomer who becomes Master
  while loading must not create them a second time.

---

## 6. Team and start values

**Team**, decided by the Master in this order:

1. The team with fewer people. The bot is in that team anyway, because bots fill the smaller side.
2. Same number: the team with fewer captures. A new human helps the losing side.
3. Still the same: Team A.

The newcomer can't choose. Everyone sees their own team in blue, so there is nothing to explain.

| The newcomer gets | Value | Why |
|---|---|---|
| Place | Own base, own spawn spot, as after a death | Simple and safe. Taking over the bot's body would drop you into a fight while your phone is still loading |
| Health, weapon | Full, pistol, no grenades | Same as every respawn |
| Points, kills, captures | 0. **Not** the bot's numbers | You did not earn them, and coins depend on them |
| Team score, clock | As they are | |
| Protection | None | The base is out of mortar range, and a normal respawn has none either |

---

## 7. Which bot leaves

The Master checks every 0.3 s, as today. Only bots of the **newcomer's team** count.

| Order | Bot | Leaves |
|---|---|---|
| – | Carries a flag | **Never.** Wait until it scored, dropped the flag or died |
| 1 | Is dead | At once. Nobody notices |
| 2 | Is calm: no target, not hurt in the last 2 s, not in a buggy | At once. Several calm bots: the one farthest from the nearest living enemy |
| 3 | Is in a fight | After the team has waited **8 s** [T], the one farthest from an enemy |

- **Why 8 s:** most fights should be over by then (my guess, check it in step 4). For the other side, a bot that vanishes in front of the gun feels like a stolen kill.
- While the bot stays, the team has one more than the other. With a flag-carrying bot that can be about 20 s (est.: 4.9 m/s, bases 67 m apart,
  real paths are longer). That is fine.
- The same order is used every time there is one bot too many, for example after someone on the other team left.
- The bot's own gun goes with it. It does **not** drop, because the bot did not die.
- It is no death: no kill feed, no death in the stats, no points for anyone.
- **Look:** a small dust puff where it stood, 0.3 s. Use the dust of `UI_DESIGN.md` 15.1. Play it in `NetworkBot.Despawned`,
  only while a match runs, so leaving the room does not show ten puffs.

**Code:** `BotManager.RemoveBot` becomes `TryPickLeaver`. "Calm" comes from `BotCombat.HasTarget` and `alertUntil` (2 s, exists);
add one read-only property `IsBusy`. Nothing new is synced, so a new Master just starts counting again.

---

## 8. What everyone sees

| Who | When | Text or screen | `UIStrings` name |
|---|---|---|---|
| Newcomer | While loading | "Joining a running match..." | `joiningMatch` |
| Newcomer | On spawn | Toast "You joined a running match" | `joinedRunningMatch` |
| Own team | Newcomer arrives | Toast "Aman joined your team" | `joinedOwnTeamFormat` "{0} joined your team" |
| Other team | Newcomer arrives | Toast "Aman joined the enemy team" | `joinedEnemyTeamFormat` "{0} joined the enemy team" |
| Everyone | Someone leaves | Toast "Aman left" (exists) | |
| Everyone | Scoreboard | The bot's row goes, the new row starts at 0 | |
| Joined on Results | Results | Title "NEXT MATCH" on `panelLight`, no VICTORY or DEFEAT, no coins line, button "STARTING 7" | `nextMatchTitle` |

No toast for bots that come or go. The toasts use the existing toast at the top. `RoomManager.OnPlayerJoinedRoom` must also pass the team, and in a
match it should fire when the newcomer stands in the map, not already while they load.

### 8.1 Does the match count?

| You were in the round | Profile (matches, wins) | Coins |
|---|---|---|
| From the start (your first 15 s [T] of loading don't matter) | Counts | If at least 110 s |
| Joined later, at least 110 s played | Counts | **Full amount** (`SHOP_ECONOMY.md` 5.1) |
| Joined later, less than 110 s | Does **not** count | "Joined too late for coins" (exists) |
| Joined on the Results screen | Does not count | Nothing shown |

- 110 s comes from `EconomySettings.match.minSeconds`. Don't write the number a second time.
  The `shop` branch already changed it from 120 to 110.
- **Someone could hop** from match end to match end and earn faster. The cap of 400 coins a day stops that. No extra rule.

---

## 9. Leaving, host change, two at once

| Case | What happens |
|---|---|
| **A person leaves** | The body disappears, a carried flag drops for 10 s (exists). The Master removes the name from the list within 0.5 s. If the teams are now uneven, a bot joins at its base (exists) |
| **The connection just breaks** | Photon notices after up to 10 s. Until then the player stands still. RETRY in the pop-up leads back to `QUICK-1`, so mostly into the same match, but with 0 points and maybe in the other team. **Default: no "come back" memory** |
| **The Master leaves** | Photon names a new Master, and the match, flags and bots move to them (exists), after step 1 also the room list. The new Master waits 1 s before touching bots (exists) and keeps the door right, because it reads the same clock |
| **The Master leaves while someone joins** | The newcomer repeats the message every second (section 5), so the new Master gets it |
| **Two join at once** | The Master handles the messages one after the other. The first one already counts when the second is placed. So the number of people per team never differs by more than one because of a join, and nobody shares a spot |
| **Two join, one bot** | The first replaces the bot. The second makes the match bigger, and a bot joins the other side |
| **A newcomer gives up while loading** | The name leaves the list. No bot left yet, so nothing else happens |
| **Everyone leaves** | The room is gone. The next PLAY makes a new one |

---

## 10. Settings

| Asset | Field | Start value | Meaning |
|---|---|---|---|
| `RoomSettings` | `joinRunningMatches` | on | Emergency switch (section 3) |
| `RoomSettings` | `joinClosesBeforeEndSeconds` | 60 | Door closed for the last seconds |
| `RoomSettings` | `joinInfoTimeoutSeconds` | 5 | How long a newcomer waits for the Master's answer |
| `BotSettings` | `leaveMaxWaitSeconds` | 8 | How long a fighting bot may stay |
| `CTFSettings` | `lateJoinGraceSeconds` | 15 | Arriving this early still counts as "from the start" |

Not changed: `quickPlaySharedRooms` 2, `balanceInterval` 0.3, `humanLoadGraceSeconds` 10, `hostTakeoverDelay` 1, `minPlayersPerTeam` 1.

**Worth trying afterwards:** `quickPlaySoloWaitSeconds` from 8 to 3. Waiting alone is no longer needed when others can join later.

---

## 11. Build steps

One step per session. New synced data means **every phone needs the same new APK**.
Start after the `desert-rally` and `shop` branches are merged, because they own `RoomManager`, `RoomSettings`, `BotManager`, `MenuController` and `ResultsOverlayUI`.

| Step | Work | Test | Tier |
|---|---|---|---|
| **0** | No code. Two clients, second one presses PLAY in a running match, and again in the last 10 s and on Results | Write down what really happens and how long it takes. Compare with section 1 | FAST |
| **1** | Room state survives the map load | Quick Play and a Private Room start as before. Leave and PLAY again 3 times: exactly one room state exists each time. The host leaves: it still exists | STRONG |
| **2** | Team and spot from the Master, repeated message, newcomer waits, `MapReady` | Third client joins: right team, free spot. Two join an even match in the same second, 5 times: always one in each team, never on the same spot. Host quits while one is loading: the newcomer still gets in, and there are 2 flags, not 4 | STRONG |
| **3** | The door | With 2-minute matches: joining works at 1:10 left and leads to another room at 0:50. It works again on Results. The same after a host change | FAST |
| **4** | Which bot leaves, and the puff | Force every row of section 7: dead, calm, fighting, only bot carries the flag | STRONG |
| **5** | Texts, Results screen for people who join on it, profile rule | All rows of section 8 and 8.1 | FAST |
| **6** | Real devices: 2 phones + PC | One full match with joins, leaves and a host change. Measure PLAY to walking. Then try `quickPlaySoloWaitSeconds` 3 | Rishi + STRONG |

After each step: one normal Quick Play match with a bot, and one Private Room match.

### Acceptance checks

- [ ] PLAY during a running match: walking in the map within 10 s, in the smaller team.
- [ ] The team never has fewer players than before while someone joins.
- [ ] 10 joins, one bot carrying the flag each time: the flag never drops because of a join.
- [ ] No bot vanishes within 8 s while it is fighting, unless it dies.
- [ ] No kill, death or point appears when a bot leaves.
- [ ] Two joins into an even match in the same second: one in each team, different spawn spots, 5 of 5.
- [ ] With 50 s left, PLAY leads to another room. On the Results screen it leads into this one.
- [ ] Joined with 120 s left: coins paid. Joined with 80 s left: "Joined too late for coins", and the profile does not count it.
- [ ] Joined on Results: "NEXT MATCH", then a normal match from the first second.
- [ ] Host quits during a join: the newcomer plays, no second set of flags, doors or pads.
- [ ] Private Rooms: nobody can join after the start, as today.
- [ ] 0 console errors. 5v5 people and bots stay above 30 FPS on the cheap test phone.

---

## 12. Defaults Rishi can change

| # | Default | Other choice |
|---|---|---|
| 1 | Door closed for the last 60 s | 30 s: fewer misses, more very short first matches. 110 s: every joiner can earn coins |
| 2 | Newcomer starts at the own base | At a living teammate. Faster, but riskier |
| 3 | A fighting bot may stay 8 s | 0 s: the newcomer's team is even at once, but kills get "stolen" |
| 4 | Matches still start small (1v1) | `minPlayersPerTeam` 3: always at least 3v3 |
| 5 | Less than 110 s after a late join does not count in the profile | Count everything |
| 6 | Private Rooms stay closed after the start | Open for friends with the code. Useful when a friend's connection broke |
| 7 | No "come back" memory: after a lost connection you start with 0 | Keep points and team for 60 s. More work |
| 8 | New players join running matches too | Their first 2 matches alone with easy bots. Better for beginners (the research ranks gentle first matches second), but in a small beta almost everyone is new, so nobody would meet |

---

## 13. Risks

| Risk | What to do |
|---|---|
| Keeping the room state alive leaves an old copy behind after leaving | Step 1 tests it. If it happens, `RoomManager.LeaveRoom` destroys it |
| The host's phone goes to the background: bots, flags and score stand still for up to 10 s | Exists today, but more people will notice it. Fusion has a setting to let another client take over (`AllowMasterClientReassignRequest`, off). Look at it in step 6 |
| Two rooms with a few people each never merge | Accept for now. Later: on Results, move a lone player to `QUICK-1` |
| People leave and the teams are 3 people against 1 person + 2 bots | Accept for now. Later: mix the teams at a rematch |
| A match that changes from 1v1 to 3v3 feels restless | Default 4 |
| Loading on a cheap phone takes longer than 10 s: the bot rules run without the newcomer | Nothing breaks. The bot leaves once the newcomer stands in the map |
| A third failed room try makes PLAY slow (each try is a new connection) | Measure in step 0 |

## 14. Not verified

- **Nothing was run.** Everything about today's behaviour comes from reading the code. `PROGRESS.md` mentions late-join tests, but not that
  one went through PLAY and the Lobby into a running match. That is why step 0 exists.
- That `NetworkRoomState` is really gone during a match. The Fusion source says so, no log shows it.
- That Photon answers "closed" for a fixed room name with creation allowed, and that the code then tries the next room.
- That a room state kept with `DontDestroyOnLoad` is removed when the connection ends.
- All times: joining, loading, a failed room try. The 20 s for a flag run is calculated.
- Photon's rules for who may open and close a room come from its [matchmaking page](https://doc.photonengine.com/fusion/current/manual/connection-and-matchmaking/matchmaking), read on 2 January 2027.
