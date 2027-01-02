# Proposed answers for the Play Console forms

Written 2 January 2027 for the closed beta. **You** submit these forms and you are responsible for the answers.
**[CHECK]** = not confirmed. Check the answers again whenever the game starts sending something new.

## 0. What I checked, and what I did not

- The code at commit `104a90c`, `Packages/manifest.json`, `ProjectSettings/`, the Photon settings file on the build PC,
  and the APK built from `9b3ff9d` (its manifest and list of code files).
- **Not done:** I did not watch the network traffic of a running game. Section 5 tells you how.
- Other sessions are changing the game right now. Redo section 1 before you upload.

## 1. What leaves the phone

| What | Goes to | When | Where to see it |
|---|---|---|---|
| Player name (typed, or `Bandit` + 3 digits), max 14 characters | Photon servers and the other players | Creating or joining a room, and in the match | `Assets/_Project/Scripts/Network/RoomManager.cs` (`SetPlayerName`, `LoadPlayerName`), `NetworkRoomState.cs` (`RPC_RegisterPlayer`), `NetworkPlayer.cs` (`PlayerName`) |
| Gameplay: position, actions, team, health, score | Photon and the other players | In a match | `NetworkPlayer.cs`, `NetworkHealth.cs`, `Gameplay/PlayerStats.cs` |
| Ping (connection delay in ms) | Same | In a match | `NetworkPlayer.cs` (`PingMs`) |
| Worn items as one number (nothing shows in the beta) | Same | In a match | `NetworkPlayer.cs` (`CosmeticsCode`), `NetworkRoomState.cs` (badge) |
| Room code | Photon | Private rooms | `RoomManager.cs` (`CreatePrivateRoom`) |
| IP address | Photon (no connection works without it) | Whenever online | [Photon's GDPR page](https://www.photonengine.com/terms/gdpr) |
| A connection ID made by Photon **[CHECK]** | Photon | Whenever online | The game sets no user ID: no `AuthValues` in `Assets/_Project/Scripts` |

**Stays on the phone** (`PlayerPrefs`):

| What | File |
|---|---|
| Age group and, if blocked, the day of the answer. **Not** the birth date | `Economy/AgeGate.cs` |
| Player name | `Network/RoomManager.cs` |
| Settings | `UI/SettingsStore.cs` |
| Touch button layout and hints | `UI/Mobile/MobileControlLayoutStore.cs`, `TouchHintsUI.cs` |
| Match statistics | `Gameplay/MatchHistory.cs` |
| Test coins and equipped items | `Economy/LocalBackend.cs`, `EquipmentStore.cs` |

- The manifest does not turn off Android backup, so the phone may copy these to the player's **own** Google account.
- A room code goes to the clipboard only when the player copies it (`RoomManager.cs`).
- No web requests, web links, ads, purchases or analytics calls exist in `Assets/_Project/Scripts`.
- `Packages/manifest.json` has no ads, analytics, purchase or crash-report package. The APK holds only small labels from
  `com.unity.pipeline` (`Unity.Pipeline.Attributes.dll`), not its remote-control server.
- No chat and no voice.

## 2. Data safety form

[Google's rules](https://support.google.com/googleplay/android-developer/answer/10787469). The form is needed for the
closed test, not for an internal test. Data that SDKs (here Photon and Unity) send counts as yours.

| Question | Answer |
|---|---|
| Does the app collect or share user data? | **Yes** |
| Is all collected data encrypted in transit? | **No** today. **Yes** only after section 6 is done |
| Can users create an account? | **No** |
| Can users ask for their data to be deleted? | **Yes**, by the email in the privacy policy (and you must answer those emails) |

**Data types to tick**

| Category → type | Collected | Shared | Ephemeral | Required | Purpose | Why |
|---|---|---|---|---|---|---|
| Personal info → **Name** ("including nickname") | Yes | No | No | Required | App functionality | Player name |
| App activity → **Other actions** ("such as gameplay") | Yes | No | No | Required | App functionality | Match actions and score |
| App info and performance → **Diagnostics** (includes latency **[CHECK]**) | Yes | No | No | Required | App functionality | Ping shown on the scoreboard |

Everything else: **not collected**.

Why these choices:

- **Not shared:** Photon works for you as a service provider, and Google does not count that as sharing. Players see
  each other's names because they join a match together. Google's page says nothing about that case **[CHECK]**.
- **Ephemeral = No:** "ephemeral" means kept only in memory for the moment it is needed. Photon publishes no storage
  time. If Photon confirms in writing that it keeps nothing, you may change it to Yes, and these lines then disappear
  from the store page (you still tick them in the form).
- **Name "Required":** a name is always sent, even the random one. This is the careful answer.
- **No Location:** an IP address is only a location if you use it to work out where someone is. The game does not; it
  always uses the India servers (`Assets/_Project/Settings/RoomSettings.asset`, `fixedRegion: in`). Whether Photon
  derives a location from it is not stated **[CHECK]**.
- **No Device or other IDs:** the game creates none. This is true only if section 5 shows that Unity sends nothing.

**When analytics is added** (see the [analytics plan](ANALYTICS_PLAN.md)), also tick: App activity → App interactions,
App info and performance → Crash logs and Diagnostics, Device or other IDs. Purpose: Analytics.

## 3. Target audience

[Google's rules](https://support.google.com/googleplay/android-developer/answer/9867159).

| Question | Answer | Why |
|---|---|---|
| Age groups | **13–15, 16–17, 18 and over** | Decided: 13 and up (`SHOP_ECONOMY.md` section 1) |
| Any group under 13 | No | It would bring in the strict Families rules |
| Could the store page appeal to children? | Answer honestly. The art is cartoon style; aim it at teens **[CHECK]** exact question | Google may reject a 13+ app with childish store pictures |
| Restrict minor access | No | The game is for 13+ |

The game asks for birth month and year with nothing pre-selected (`UI/Menu/AgeGateUI.cs`). Under 13 is blocked for 30 days
(`Economy/AgeGate.cs`, `AgeGateSettings.asset`). Google's example asks for day too; month and year should do **[CHECK]**.

## 4. Content rating and other declarations

[Content rating](https://support.google.com/googleplay/android-developer/answer/9859655): you answer a questionnaire and
Google's rating partners set the rating. An unrated app can be removed. The exact questions may differ from these topics.

| Topic | Answer | Notes |
|---|---|---|
| Category | Game | |
| Violence | **Yes, cartoon / fantasy violence** | Guns, melee, grenades, mortar against characters |
| Blood or gore | No | No blood effects in the project |
| Realistic violence, fear, horror | No | |
| Sexual content, nudity | No | |
| Bad language | No | But typed names are free text (section 7) |
| Drugs, alcohol, tobacco | No | |
| Gambling, real or simulated | No | Coins are off (`EconomySettings.asset`) |
| Random items | No | The Bandit Chest is off. When on: yes, random items that cannot be bought |
| Players can interact online | **Yes** | Online matches, names visible. No chat |
| Shares the user's location | No | |
| In-app purchases | No | |

If Desert Rally is in the upload, also answer for vehicles that can run characters over.

| Declaration | Answer |
|---|---|
| Ads | **No ads** |
| App access | All parts are open without a login. Add the note: "The first screen asks for birth month and year. Please choose an adult age." |
| Advertising ID | **Not used** (the APK has no `AD_ID` permission) |
| News, government, financial features, health | No / none |

### Permissions (from the APK)

| Permission | Why | User is asked? |
|---|---|---|
| `INTERNET` | Online matches through Photon | No |
| `ACCESS_NETWORK_STATE` | "No internet" messages (`Application.internetReachability`) | No |
| `…DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | Internal to Android's support libraries | No |

No location, camera, microphone, contacts, storage, notification or advertising ID permission.
No permissions declaration form is needed.

## 5. Unity: what it may send

### The setting `submitAnalytics: 1`

`ProjectSettings/ProjectSettings.asset` has `submitAnalytics: 1`. It is an old switch for **hardware statistics**:
facts about the device sent to Unity (which facts exactly: **[CHECK]**).

What else is true: Unity Analytics is off (`UnityConnectSettings.asset`), the project is not linked to Unity Cloud
(`cloudProjectId` is empty), and no analytics package is installed.

What Unity staff wrote on Unity's own forum (older versions; I found no Unity 6.3 manual page):

- [2019](https://discussions.unity.com/t/does-disable-hw-statistics-option-also-disable-analytics/731757): hardware
  statistics are the base of all Unity services; switching Analytics off switches them off; **everyone, not only Pro**,
  can switch data collection off.
- [2022](https://discussions.unity.com/t/app-for-kids-how-to-totally-disable-hw-stats-and-analytics/892637): hardware
  statistics existed only before Unity 2019. In the same thread a developer still saw one call to Unity until every
  value under `UnityAnalyticsSettings` was 0.

So **most likely nothing is sent today, but that is not proven** **[CHECK]**.

**Can it be switched off with a free licence?** Yes, as far as Unity staff say. The tick box is gone from the editor,
so it is a one-line change.

**Recommendation** (a builder does this, with Unity closed):

1. `ProjectSettings/ProjectSettings.asset`: `submitAnalytics: 1` → `0`.
2. `ProjectSettings/UnityConnectSettings.asset`, under `UnityAnalyticsSettings`: `m_InitializeOnStartup: 1` → `0`.
3. Same file, under `InsightsSettings`: `m_EngineDiagnosticsEnabled: 1` → `0` (next heading).
4. Check that Unity did not put them back after a build.

### Engine diagnostics (a newer Unity feature)

- The setting is on (`m_EngineDiagnosticsEnabled: 1`), but Unity says it is
  [disabled while a project is not linked to Unity Cloud](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/editor-settings-reference/comp-manager-group/diagnostics-settings).
- If it runs, it sends crash and error data with an installation ID, [kept 90 days, with no opt-out for players](https://docs.unity.com/en-us/cloud/developer-data/privacy-overview).
- It is part of the engine, so it would likely start before the age question **[CHECK]**.
- **Switch it off before anyone links the project to Unity Cloud** (coin server, shop step 7, or Unity Analytics).

### Check what the phone really contacts (you, about 10 minutes)

1. Install **PCAPdroid** from Play on the test phone (free, open source, no root).
2. In PCAPdroid choose Flag Bandits as the target app and start the capture.
3. Open the game, answer the age question, play one online match, close the game, stop the capture.
4. Open **Connections**. Expected: only Photon addresses (`photonengine` / `exitgames`) and bare IP addresses.
5. If you see `unity3d.com` or `unity.com`, send a screenshot to a builder. Do not submit the data safety form yet.
6. Repeat once with a cleared app and an age under 13. Expected: **no connection at all**.

## 6. Photon and encryption

| Fact | Source |
|---|---|
| Photon handles players' IP address and the user ID | [GDPR page](https://www.photonengine.com/terms/gdpr) |
| Photon acts as processor for its business customers; a data processing agreement is available | [Privacy policy](https://www.photonengine.com/terms/privacyandcookiepolicy), [GDPR page](https://www.photonengine.com/terms/gdpr) |
| Company in Germany, servers worldwide including the USA | Privacy policy |
| Not directed at children under 13 | Privacy policy |
| How long game connection data is kept | Not published **[CHECK]** |
| Login data is always encrypted; **game data is not encrypted by default** | [Encryption page](https://doc.photonengine.com/fusion/v2/manual/advanced/encryption) |

**Do this (you):** email `privacy@photonengine.com`. Ask for their data processing agreement, how long they keep
player data (IP address, user ID, logs), and whether game data stays in the chosen region.

**Encryption recommendation:** turn on Photon's **Datagram Encryption GCM** before the upload. Google's
[User Data policy](https://support.google.com/googleplay/android-developer/answer/10144311) asks for modern encryption
of personal data, and player names travel inside game data.

- Per Photon's page: in `PhotonAppSettings` set port 443, protocol UDP, auth mode "Auth Once Wss", encryption mode
  "Datagram Encryption GCM", and add Photon's encryption plugin. It costs a little processing time **[CHECK]** on cheap phones.
- A builder does this and tests two phones in one match. The settings file is not on GitHub, so it must be changed on the
  PC that builds.
- Web version: a browser connection is normally encrypted already **[CHECK]**.
- If you skip it, answer **No** to "encrypted in transit". Never answer Yes without it.

## 7. Player names

Players type a name that strangers can see. There is no word filter, no report button and no block button.
Google calls [user content](https://support.google.com/googleplay/android-developer/answer/9876937) anything users add
that other users can see. Its page does not mention nicknames either way **[CHECK]**. If names count, the game needs
terms the player accepts, in-app report and block, and moderation.

| Choice | Work |
|---|---|
| A: no typing. The game offers generated names with a "new name" button | Small |
| **B, chosen by Rishi on 2027-01-02:** keep typing, add word filter, terms screen, report and block | Large |
| C: leave it as it is | None, but Google may reject the app and rude names are possible |
