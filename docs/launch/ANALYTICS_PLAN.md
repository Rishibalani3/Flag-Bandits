# Analytics plan

The smallest set of events that answers the questions in [research, section 9](../design/MONETIZATION_RESEARCH.md).
No code yet. Prices and features read on 2 January 2027. **[CHECK]** = not confirmed.

## 1. Events

| Event | Sent when | Details sent with it | Answers |
|---|---|---|---|
| **Install and session start** | Automatic in the tools | Game version | Installs, D1/D7/D30, matches per sitting |
| `match_search_end` | A search ends | result (found / cancelled / failed), seconds waited, mode | **Waiting time** |
| `match_start` | A match begins | mode, map, humans, bots, is this one of the first 2 matches | Are there enough people? How many matches are mostly bots? |
| `match_end` | A match ends | result, length, captures, score difference, average ping, average FPS, kilobytes sent and received | Match end, lag, cheap phones, **traffic per player** |
| `match_quit` | The player leaves early | seconds played, reason (menu / app closed / connection lost), score difference | Where people give up |
| `unclean_exit` | At the next start, if the last session did not end normally | last screen | **Crashes and freezes**, also on the web |

Crashes on Android also show in Play Console → Android vitals with no code.

**Never send:** player name, birth date or age group, room code, IP address, any typed text.

## 2. The under-13 rule

- The analytics code is **not started** until the age question says the player may play (`AgeGate.IsAllowed`).
  A blocked player then sends nothing.
- Nothing that starts before the question may be on: see engine diagnostics in the
  [forms file](PLAY_FORMS_ANSWERS.md), section 5.
- From 13 May 2027 India [counts everyone under 18 as a child](https://www.dpdpa.com/dpdpa2023/chapter-2/section9.html)
  and restricts tracking them. Unless a lawyer says otherwise, send analytics **only for the adult group** in India from
  that date. The game already knows adult from teen. **[CHECK]**

## 3. Three tools

| | Unity Analytics | GameAnalytics | Firebase (Google Analytics) |
|---|---|---|---|
| Price | [Free to 50,000 monthly players](https://docs.unity.com/en-us/analytics/pricing-and-billing/pricing), then from $0.0036 each | [Free, no player limit](https://gameanalytics.com/pricing). Pro $49 a month; raw export from $499 | [Free](https://firebase.google.com/pricing) |
| Android | Yes | Yes | Yes |
| WebGL | [Yes](https://docs.unity.com/en-us/analytics/get-started/get-started) | [Lists "HTML5"](https://docs.gameanalytics.com/event-tracking-and-integrations/sdks-and-collection-api/sdks-overview), likely WebGL **[CHECK]** | [**No** in the Unity SDK](https://firebase.google.com/docs/unity/setup) |
| Send nothing before the age question | [Collects only after consent is set](https://docs.unity.com/en-us/analytics/privacy-and-consent/manage-data-privacy); do not start it earlier | [Starts only when the game calls it](https://docs.gameanalytics.com/event-tracking-and-integrations/sdks-and-collection-api/game-engine-sdks/unity) | [Switch in the Android manifest](https://firebase.google.com/docs/analytics/configure-data-collection?platform=unity) |
| Collects by itself | [IP address, installation ID](https://docs.unity.com/en-us/analytics/privacy-and-consent/privacy-overview) | [Random ID, device facts, rough location from IP](https://gameanalytics.com/trust/privacy-notice) | Installation ID; advertising ID can be switched off |
| New company in your privacy policy | No (already your engine) | Yes | Yes (Google) |
| Raw data | [Through Snowflake](https://docs.unity.com/en-us/analytics/data-access/data-access), needs your own account **[CHECK]** cost | Paid plan | Free BigQuery sandbox, with limits |
| Delete a player's data | Built in | Ask through the developer | Separate procedure **[CHECK]** |

Reading the price: 50,000 monthly players is far above the beta and the soft launch.

## 4. Recommendation: Unity Analytics

- WebGL and Android are both listed officially.
- Free at your size.
- Same company and dashboard as the coin server planned for the shop (`SHOP_ECONOMY.md` step 7), so there is no new
  company to name in the privacy policy.
- The consent switch fits the age question.

What it costs you:

- You must link the project to Unity Cloud. **First switch engine diagnostics off**, because linking can turn on
  data collection that likely starts before the age question **[CHECK]**.
- Every event is created in the dashboard before the game can send it.
- Check before building that the dashboard shows D1/D7/D30 the way you want **[CHECK]**.

**Runner-up:** GameAnalytics, if you would rather have a game dashboard and no player limit.

**Timing:** the research asks for analytics before the beta. If it would delay the beta, start with Play Console, the
Photon dashboard and the tester form, and add analytics in an update before the soft launch. Before that update, change
the privacy policy and the data safety form.
