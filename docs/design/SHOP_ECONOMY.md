# Shop, Coins and Ads — Flag Bandits (spec v1, by Claude, 31 December 2026)

Covers the launch economy: the cosmetic shop, earned coins and opt-in rewarded ads.
Background and sources: `MONETIZATION_RESEARCH.md` ("the report"). Look and components: `UI_DESIGN.md`.

**How to read the numbers**

- **[T]** = tuning value. It lives in a settings asset (section 11) and can change without code.
- **(est.)** = my estimate, not measured. Replace it with real data after the soft launch.
- **[CHECK]** = confirm this when building; I could not confirm it.
- "Coin item" = bought with coins. "Money item" = bought with real money. An item is never both.

---

## 1. Decisions

| # | Decision | Rishi's answer | Date |
|---|---|---|---|
| 1 | Cosmetics at direct prices + opt-in rewarded ads, no paid currency | Accepted | 2026-12-30 |
| 2 | Season pass only after soft launch | Accepted | 2026-12-30 |
| 3 | Login streak → "play any 3 days this week"; drop the ad for a free spin | Yes to both | 2026-12-31 |
| 4 | Coins and chests can never be bought. Permanent rule, goes into `AGENTS.md` | Yes | 2026-12-31 |
| 7 | Minimum age on Google Play | 13 and up | 2026-12-31 |
| 8 | Under-13s at the age question | Not let in | 2026-12-31 |
| 9 | Non-personalised ads for everyone, accepting lower income | Yes | 2026-12-31 |
| 10 | First country | India first without the money shop, then the shop and a few higher-income countries | 2026-12-31 |
| 11 | CrazyGames, if it insists on ads between matches | Ask them in writing first. If they insist: only after the results screen, on their site only, or skip the site | 2026-12-31 |
| New | Players are still capsules, so what is sold first? | Hats, weapon skins, capture effects and badges first. Outfits and poses once a character model exists | 2026-12-31 |
| New | A match pays from which length? | 110 s, was 120. A full 2-minute match counts as 119.97 s and paid nothing | 2027-01-02 |
| New | Is signing in required? | No. Signing in gives a gift (section 8.5) | 2027-01-02 |

**Accepted 2027-01-02:** 5 (one queue) and 6 (bot tags). **Still open, does not block this spec:** 13 (income target).
**Decision 12, for now (2027-01-02):** Rishi owns the Photon App ID. Shared accounts with Akshay are discussed later. Settle in
writing who owns the Play, Photon and AdMob accounts and how income is shared, **before** the Play account is
created and before step 9 creates the first paid product.

---

## 2. Rules that never bend

1. Coins and chests cannot be bought with money, directly or indirectly. No money item contains coins.
2. Nothing sold or earned changes damage, speed, health, hitboxes or visibility.
3. No ads and nothing for sale while a match is being played. Never offer a respawn, ammo or health for an ad.
4. An ad plays only after the player taps a button that states the exact reward.
5. No countdowns, "last chance", fake discounts, or streaks that reset.
6. Real prices always come from the store at runtime. Never type a price into UI text.
7. An ad never plays while the player is connected to a room (reason in section 6).

---

## 3. What is released when

Every part has its own on/off flag in `EconomySettings`, so unfinished parts stay hidden.

| Stage | Flag | What players see | Gate to turn it on |
|---|---|---|---|
| Closed beta | none | Age question only. **No coins shown** | – |
| Soft launch 3a (India) | `coinsEnabled` | Coins, quests, chest, shop with coin items | Server saving works (step 7) |
| Soft launch 3b | `adsEnabled` | Double coins, bonus coins ad | D1 ≥ 28% and D7 ≥ 6% (report, section 9) |
| Soft launch 3b | `moneyShopEnabled` | Money items | Same gate, plus purchase checks on a server and Play payment paperwork done |

> **Today's build shows coins that are not real.** `ResultsOverlayUI.cs` has fixed values (50 / 35 / 25)
> that are never saved. With `coinsEnabled` off, the coins pill and the ad button must both be hidden.

---

## 4. Items

### 4.1 Categories

| Category | Slot | What it is | Launch |
|---|---|---|---|
| **Hat** | Head | Hats and masks. A small mesh on a `HatMount` | Wave 1 |
| **Wrap** | Weapons | One look for **all** your weapons | Wave 1 |
| **Capture effect** | Capture | Burst at the flag stand when you score, seen by everyone | Wave 1 |
| **Badge** | Name | Icon next to your name on cards, scoreboard and results | Wave 1 |
| **Outfit** | Body | Full character look | Wave 2, needs a rigged character |
| **Victory pose / emote** | Results, lobby | Animation | Wave 2, needs a rigged character |

- **Why a wrap covers all weapons:** everyone spawns with the pistol and picks up the rest, so a skin for one
  weapon would often stay unseen. It is also one material instead of four.
- Every slot has a free default: no hat, standard weapons, standard confetti, no badge.
- Bots wear random **common coin items** only. It shows the items off, and nobody mistakes a bot for a buyer.

### 4.2 Fairness limits for artists

| Rule | Value | Reason |
|---|---|---|
| Hat height above the head | max 0.25 m [T] | A tall hat would show above cover and make its owner easier to find |
| Hat width | inside the body radius + 0.1 m [T] | Same; also avoids clipping into walls |
| Colliders | none | Hitboxes never change |
| Team colours | Main colour not within 25° hue of `teamBlue` or `teamOrange` (which is red) [T] | Your own team is always shown blue and the enemy red (`TeamView`), so a fixed blue or red item would lie to half the players |
| Body | Stays the team colour in wave 1 | Teams must be readable at a distance |
| Wraps | No transparency, no glow brighter than the muzzle flash | No camouflage, no distraction |
| Capture effect | max 1.6 s (same as today's confetti), at the stand only, never full-screen | Must not block a fight |
| Triangles / materials | Hat ≤ 500, one shared atlas material [T] | Budget is ~150 draw calls. Hats add at most 10 in 5v5 and 16 in 8v8 |

Effects are particles from a pool, max 40 pieces each [T].

### 4.3 First item list (wave 1)

Names are placeholders Rishi can change. IDs are permanent: never rename or reuse one.

**Coin items (12)**

| ID | Name | Type | Rarity | Coins |
|---|---|---|---|---|
| `hat_pot` | Cooking Pot | Hat | Common | 250 |
| `hat_straw` | Straw Hat | Hat | Common | 250 |
| `hat_paper_crown` | Paper Crown | Hat | Common | 250 |
| `wrap_sandstorm` | Sandstorm | Wrap | Common | 250 |
| `badge_paw` | Raccoon Paw | Badge | Common | 250 |
| `hat_raccoon` | Raccoon Mask | Hat | Rare | 900 |
| `hat_miner` | Miner Helmet | Hat | Rare | 900 |
| `wrap_candy` | Candy Stripes | Wrap | Rare | 900 |
| `fx_coins` | Coin Shower | Capture effect | Rare | 900 |
| `hat_fox_gold` | Golden Fox Mask | Hat | Epic | 2,500 |
| `wrap_lava` | Lava Crack | Wrap | Epic | 2,500 |
| `fx_firework` | Firework | Capture effect | Epic | 2,500 |

**Money items (6 products)**

| ID / Play product ID | Name | Type | US | India |
|---|---|---|---|---|
| `hat_outlaw` | Outlaw Hat | Hat | $0.99 | ₹49 |
| `hat_tricorn` | Pirate Tricorn | Hat | $0.99 | ₹49 |
| `hat_dragon` | Dragon Horns | Hat | $0.99 | ₹49 |
| `wrap_neon` | Neon Grid | Wrap | $1.99 | ₹79 |
| `wrap_royal` | Royal Gold | Wrap | $1.99 | ₹79 |
| `pack_supporter` | Supporter Pack | Bandit King Crown (`hat_king`) + Crown Burst (`fx_crown`) + Supporter badge (`badge_supporter`) | $2.99 | ₹149 |

**Free (1):** `badge_rookie`, Rookie Bandit, given with the welcome gift.

That is 21 things to make: 10 hats, 5 wraps, 3 effects, 3 badges.

- Coin and money items must look equally good. Money buys a different look, not a higher tier. Money items show no rarity.
- The Supporter Pack was planned with an outfit and a pose. In wave 1 it holds a hat and an effect instead.
  Whether earlier buyers also get an outfit in wave 2 is Rishi's call later. Promise nothing in the shop text.

### 4.4 Wave 2 prices (when the character exists, est.)

| Item | US | India |
|---|---|---|
| Outfit | $2.99 | ₹129 |
| Premium outfit with its own capture effect | $4.99 | ₹249 |

Poses and emotes: coin items at the normal rarity prices.

### 4.5 Why these prices

- **US prices** are the report's sample list (section 3). Among Us sells bundles at $1.99 to $2.99, and the hat is the cheapest first step.
- **India is about 42% to 53% of the US price** (₹93.5 per $1). Stumble Guys sells its $1.99 pack at ₹59 there.
  Google has no automatic pricing templates, so type the rupee price on each product.
- **You keep about 85%** before tax. A ₹49 hat brings about ₹42 before tax. GST on Indian sales is your own duty; ask an accountant.
- **[CHECK]** the lowest price Play allows in India, in Play Console. I could not read that table.
- **Spending limit:** everything in wave 1 costs **$9.94 / ₹454** in total. The report's middle case expects $8 per
  buyer in the US and Europe, nearly the whole shop. So wave 1 tests whether people buy at all, and wave 2 is needed for that income.

---

## 5. Coins

### 5.1 Earning

| Source | Coins | Limit | Reason |
|---|---|---|---|
| Finish a match | 25 [T] | 400 match coins a day [T] | Losing must still feel worth it |
| Win / draw | +15 / +5 [T] | in the cap | Winning matters, but bots and team luck decide a lot |
| Capture | +8 [T] | flag bonus max 15 per match [T] | Rewards playing the objective |
| Take the enemy flag from its base | +3 [T] | same | Same |
| Stop a flag carrier | +3 [T] | same | Rewards defenders too |
| Daily quest | 30 [T] | 3 new a day | Fits into 2 to 3 normal matches |
| Weekly gift: play any 3 days | 100 [T] | 1 a week | About half a day of coins. A thank-you, not a chore |
| Bandit Chest | about 60 on average | every 5 matches [T] | A small surprise |
| Welcome gift | 150 [T] | once | Makes the first hat reachable in session one |
| Double coins ad | same as the match, 25 to 55 | 3 a day [T] | Section 6 |
| Bonus coins ad | 30 [T] | 1 a day [T] | Section 6 |

- **Kills give no coins.** They already lead the scoreboard, and paying for them would pull players off the flag.
- **An average match pays about 40** (est.): 25 + half of 15 + about 8 for flags (one flag taken, half a carrier stop, 0.4 captures).
  A loss with no flag actions pays 25; the most possible is 55.
- **Daily cap of 400** is about 10 average matches, or 70 minutes. It limits farming, for example 2-minute private
  rooms. After it, show "Daily match coins reached. Quests still pay." Quests, chest and gifts are outside the cap.

**When a match pays.** All three must be true:

1. The match reached its end while the player was in the room.
2. The player was in that round for at least 110 s [T]. Late joiners get the full amount.
3. The player was not idle: some input in at least half of the round's 10-second blocks [T].

Quick Play against bots and private rooms pay the same. The crowd is small at first, and friends' rooms should not feel punished.

### 5.2 Spending

| Rarity | Price [T] | Shape + colour | Days of play, no ads (est.) | With all 4 ads a day |
|---|---|---|---|---|
| Common | 250 | ● `textDim` | 1.0 | 0.6 |
| Rare | 900 | ◆◆ `rarityRare` | 3.7 | 2.3 |
| Epic | 2,500 | ★ `accent` | 10.2 | 6.3 |

One day here = 3 average matches + 3 quests + its share of the chest = 3 × 40 + 90 + 36 = **246 coins**. Four ads add about 150.

- **First session:** 150 + 3 × 40 + 30 (one quest) = **300**. With three plain losses: 150 + 75 + 30 = **255**.
  Both buy a 250 item. This is why common costs 250 and not the report's 300.
- **All coin items cost 12,350.** That is about 15 weeks for someone playing 3 days a week (839 a week), or 7 weeks
  playing daily (1,824 a week). Add coin items before the daily players run out.
- Coins cannot be traded, gifted, sold, or turned into anything outside the game.

### 5.3 Daily quests

Three new quests each day. Unfinished ones stay, up to 6 in total [T], so a missed day costs nothing.
Slot 1 is normally `q_finish`, the easy one. Slots 2 and 3 are random, with no duplicates in the list.

| ID | Text | Goal [T] | Counter (already in `PlayerStats`) |
|---|---|---|---|
| `q_finish` | Finish 2 matches | 2 | matches |
| `q_take` | Take the enemy flag 2 times | 2 | `FlagsTaken` |
| `q_capture` | Capture 1 flag | 1 | `Captures` |
| `q_stop` | Stop 1 flag carrier | 1 | `CarrierKills` |
| `q_kills` | Get 5 kills | 5 | `Kills` |
| `q_private` | Finish 1 match in a Private Room | 1 | match mode |

- If yesterday's `q_finish` is still open, slot 1 takes a random quest too. No "win" quests: a player cannot control that.
- Finished quests show [CLAIM]. Unclaimed rewards never expire.
- A day starts at **00:00 UTC, which is 05:30 in India**, when few people play. A week starts on Monday. The server's clock decides, never the phone's.

### 5.4 Weekly gift

Play at least one paying match on any 3 different days, Monday to Sunday. Shown as three dots that fill in.
No reset, no "you lost it" message. A finished gift waits until it is claimed.

### 5.5 Bandit Chest

One chest after every 5 paying matches, won or lost. It cannot be bought, sped up, or earned by watching an ad.

| Content | Chance [T] |
|---|---|
| 40 coins | 70% |
| 80 coins | 25% |
| A common coin item you do not own (250 coins if you own them all) | 5% |

- Average value 60.5 coins, about 12 per match.
- The odds are on the chest popup behind an [ODDS] button.
- The server picks the content. The chest opens straight away: no timer, no key.
- **Never call it a mystery box**; that name is planned for in-match pickups.
- In the Play content rating form, answer the random items question honestly: random items exist, and they cannot be bought.

---

## 6. Rewarded ads

### 6.1 Why no ad plays on the results screen itself

- The next match starts 10 s after the last one ends (`CTFSettings.matchRestartDelay`), and an ad usually lasts longer than that (est. 15 to 60 s).
- A full-screen Android ad pauses the game. The player would stand frozen in the new match. If they are the Master
  Client, the flags, timer and bots stop for **everyone**.
- Photon drops a paused player after about 60 s (`KeepAliveInBackground` in this project).

**So the results screen makes the offer, and the ad plays in the main menu.**

### 6.2 Placements

| | Double coins | Bonus coins | Quest swap |
|---|---|---|---|
| Where | Offered on Results, played in the menu | Quests panel | Quests panel |
| Reward | The last match's coins again (25 to 55) | 30 coins | Replace one quest with another |
| Per day [T] | 3 | 1 | 1 |
| Launch | Yes | Yes | **Off** (`questSwapEnabled = false`). The report found no evidence for it |
| Hidden when | During the player's first 3 matches [T] (first shown after the 4th), the match paid 0, or the limit is reached | Same 3 matches, or limit reached | – |

**Why 4 ads a day at most:** action-game players who watch ads see about 3.6 a day (report, section 2), so 4 fits normal use.
Doubling ad views would add only about 9% to income, so do not raise it to earn more.

**Are ads too generous?** No. All four give about 150 coins, 61% on top of a normal day, so playing stays the main source. A
player who bought a 900-coin rare only with ads would watch 24 of them, worth about 2 US cents in India. This is also why money
items are never sold for coins.

### 6.3 Double coins, step by step

1. The match ends. Normal coins are paid at once. They never depend on an ad.
2. Results shows `[2x COINS (ad in menu)]` as a secondary button. REMATCH stays the main button.
3. **Tap:** leave the room (same as MENU). In the menu a popup says: "Watch a short video to get **+48 coins**?" `[WATCH]` `[NO THANKS]`.
4. **Rematch instead:** the offer is kept. The menu shows a small card "Double your last match: +48".
5. Only the **latest** paying match can be doubled. A newer one replaces it. The offer ends at the day change.
6. When the ad network reports the reward as earned, add the coins, then show "+48" flying into the coin pill.
7. `[NO THANKS]` removes the offer. Do not ask again for that match.

| Situation | What happens |
|---|---|
| Player closes the ad early | No reward, no scolding. The offer stays |
| No ad available, or no internet | Toast "No video right now. Your offer is saved." It does not use up a daily try |
| Ad finished but the server is unreachable | Keep the claim on the device and send it later with the same claim ID |
| App closed during the ad | The offer is still there on the next start |

Load the ad when the main menu opens, never during a match. Mute game audio while it plays.

### 6.4 Ad provider

- **AdMob only at launch.** Splitting small income over several networks keeps each one below its payout minimum.
- All game code talks to one interface, `IRewardedAdProvider` (`IsReady`, `Load`, `Show(onEarned, onClosed)`).
  Versions: `AdMobProvider` (Android), `FakeAdProvider` (editor: a 3-second popup), `NullAdProvider` (everything else).
- **Web version:** Google's Unity plugin is for Android and iOS, so WebGL uses `NullAdProvider` and hides all ad buttons.
  A CrazyGames provider comes only after their written answer (decision 11).
- Use Google's test ad ID in every development build. Tapping your own real ads can get the account blocked.

---

## 7. Screens

All screens: `UITheme` colours and fonts, 48 px edge padding inside the safe area, touch targets at least 120 × 120, text at least 32 px,
the existing press and pop-in motion. Sizes are for 1920 × 1080. Build with uGUI and existing prefabs.

**Screen flow additions**
```
First launch → Age question → Main Menu   (under 13 → Blocked screen)
Main Menu → Shop → Item Preview → (Confirm popup) → Item Preview
Main Menu → Quests panel → (Bonus coins ad) / Chest popup
Match → Results → [2x COINS] → Main Menu → Ad popup → Ad → Main Menu
```

**New theme tokens:** `rarityRare` #B57BFF (purple: far from team blue, team red and success green). Common uses `textDim`, epic uses
`accent`. New sprites: coin, star, chest, gift, shop bag, play-video. Always show the shape with the colour.

### 7.1 Main Menu changes
```
┌──────────────────────────────────────────────────────┐
│ [Player name]                    [● 1,240]   [⚙]     │ ← coin pill opens the shop
│                                                      │
│   (your bandit with              FLAG BANDITS        │
│    equipped hat + wrap)          [   ▶ PLAY   ]      │
│                                  [ PRIVATE ROOM ]    │
│ [▷ Double your last match +48]                       │ ← only when an offer exists
│ [Shop] [Quests !] [Pass🔒] [Profile]         v0.1    │
└──────────────────────────────────────────────────────┘
```
- Coin pill 300 × 96 inside a 300 × 120 touch area. Offer card 560 × 120. PLAY stays the largest and brightest button.
- Bottom buttons 220 × 120 (now 220 × 96, below the minimum).
- "!" on Quests only when something can be claimed. No badge on Shop.
- After the first paying match, a popup gives the welcome gift: "150 coins + Rookie badge" `[OPEN SHOP]` `[LATER]`.

### 7.2 Shop
```
┌──────────────────────────────────────────────────────┐
│ [←]  SHOP                                 [● 1,240]  │
│ [SPECIAL][ HATS ][ WRAPS ][EFFECTS][BADGES][ MINE ]  │
│ ┌──────┐┌──────┐┌──────┐┌──────┐┌──────┐┌──────┐     │
│ │ icon ││ icon ││ icon ││ icon ││ icon ││ icon │     │
│ │Pot   ││Straw ││Outlaw││Raccoon│ ...                │
│ │● 250 ││OWNED ││ ₹49  ││◆◆ 900│                     │
│ └──────┘└──────┘└──────┘└──────┘└──────┘└──────┘     │
│   (second row, then scroll down)                     │
└──────────────────────────────────────────────────────┘
```
| Part | Size |
|---|---|
| Back button | 120 × 120, top-left |
| Tabs | 6 × (284 × 120), gap 24 = 1824 wide |
| Cards | 284 × 336, gap 24; 6 per row at 1920, more on wider phones |
| Card content | Icon 200 × 200, name 32 px, price row 36 px |

- **SPECIAL:** the Supporter Pack (double-width card), then money items. Hidden while `moneyShopEnabled` is off, and the shop opens on HATS.
- **MINE:** owned items, with a "none" card first for each slot.
- Order: coin items by price, then money items. The whole catalogue is always visible. No daily rotation: 21 items are too few,
  and rotation creates pressure to buy.
- Card states: price / `OWNED` / `✓ EQUIPPED` / `PENDING`. A coin price the player cannot afford stays readable in `textDim`; it is not locked.
- Tapping a card opens Item Preview. Nothing is bought from the grid.
- If store prices have not loaded, money cards show "…" and cannot be bought. Offline: "Shop needs internet" `[RETRY]`.

### 7.3 Item Preview
```
┌──────────────────────────────────────────────────────┐
│ [←]                                       [● 1,240]  │
│                              ★ EPIC                  │
│    (your bandit wearing      GOLDEN FOX MASK         │
│     the item, drag to turn)  "Finders keepers."      │
│                                                      │
│    [ Blue ◆ | Red ▲ ]        [   ● 2,500   ]         │
│                              Looks only. No bonus.   │
└──────────────────────────────────────────────────────┘
```
- Left half: the character on the menu pedestal with the player's other equipped items. Drag to turn.
  The Blue/Red switch shows how teammates and enemies will see it.
- Wrap: `[1][2][3][4]` buttons switch between the four weapons. Capture effect: `[PLAY]` shows it on a flag stand. Badge: shown on a `PlayerCard`.
- Supporter Pack: lists its three items, and tapping one previews it. Text: "One-time purchase. No coins inside."
- Main button 520 × 160:

| State | Button | Tap |
|---|---|---|
| Coin item, enough coins | `● 250` | Confirm popup "Buy Straw Hat for 250 coins?" `[BUY]` `[CANCEL]` |
| Coin item, not enough | `● 250` dimmed, "120 more coins" below | Opens Quests. Never offers a money item instead |
| Money item | Store price, e.g. `₹49` | Confirm popup with name and price, then Google's payment sheet |
| Payment waiting | `PAYMENT PENDING` | Popup "We will unlock it when Google confirms your payment." |
| Owned | `EQUIP` | Equips at once |
| Equipped | `REMOVE` | Back to the default |

After buying: a short pop, "UNLOCKED!", and the button becomes `EQUIP`. Do not equip automatically.

### 7.4 Quests panel
Panel 1400 × 860 over the menu. Left: quest rows 760 × 120 (text, progress bar, `[CLAIM]` or `● 30`), scrolling when there are more than 5.
Right: weekly gift with 3 dots, chest progress "3 / 5" with `[ODDS]`, and bonus coins `[▷ +30 coins]`.

### 7.5 Results changes
- Card height 770 → **850**, so the ad button can grow from 84 px to the 120 px minimum. Bottom-anchored buttons keep their place.
- Coins pill 800 × 58 at y = −113: `+48 coins  (25 finish, 15 win, 8 flags)`. Show it after the match is recorded (1.5 s after the end), counting up.
- Ad button 560 × 120, centre 216 px from the bottom: `2x COINS (ad in menu)`.
- If the match paid nothing, show the reason: "Joined too late for coins", "No coins: you were away" or "Daily match coins reached".

### 7.6 Age question and blocked screen
- First screen after the splash, before any ad, analytics or server code starts. Everyone sees it once, also after an update.
- Title "When were you born?", two dropdowns (month, year), `[CONTINUE]`. No default year, no hint that 13 matters.
- **Blocked:** "Sorry, you can't play Flag Bandits yet." `[CLOSE]`. Do not state the age limit, because that invites a second try.

---

## 8. Saving and ownership

| Data | Stored | Why |
|---|---|---|
| Settings, control layout, age band, equipped items | Device | Harmless if changed or lost |
| Coins, coin items, quests, weekly gift, chest, ad counts | **Server.** The device keeps a copy for display | Phones can be edited, and a lost phone would lose everything |
| Money items | **Google Play is the proof**, the server checks it. The device keeps a copy | Fake purchases must not unlock items |
| Double coins offer and unsent claims | Device, sent with an ID | Survives closing the app |

### 8.1 Server: Unity Gaming Services
Free at this size (report, section 4). The project is not linked to a Unity Cloud project yet.

- **Sign-in:** anonymous, automatic, after the age question. Linking a Google account is optional (8.5).
- **Storage:** Cloud Save **Protected** data. The player can read it; only server code can write it.
- **Logic:** one Cloud Code C# module, `Economy`. On Unity 6.3 it uses the older `.ccmr` module format (`.ccmu` needs 6000.5+).

| Server function | Does |
|---|---|
| `GetState` | Coins, items, quests, gift, chest, ad counts, server time |
| `ReportMatch(matchId, seconds, result, mode, kills, carrierKills, flagsTaken, captures)` | Works out the coins itself and updates quests, week and chest |
| `BuyWithCoins(itemId)` | Checks price and balance, takes coins and adds the item in one step |
| `Claim(kind, id)` | Quest, weekly gift, chest, welcome gift |
| `ClaimAd(claimId, placement)` | Checks the daily limit, adds coins |
| `VerifyPurchase(productId, token)` | Asks Google, then adds or removes the item |
| `DeleteMyData` | Deletes the player's data |

**Server checks:** every ID counts once, so a repeat returns the first answer. Reports at least 110 s apart. At most 55 coins a match
and 400 a day. The client sends what happened, **never an amount of coins**.

**What this does not stop:** a cheater can still report matches that never happened, up to 400 coins a day. That is acceptable because
coins only buy looks. Another player's hat is also whatever their game claims to wear. Do not spend time on this now.

### 8.2 Buying with real money
1. Unity IAP (`com.unity.purchasing` 5.4 or later). All six products are **non-consumable** (bought once, kept forever).
2. Payment arrives → `VerifyPurchase` → server adds the item → **then** confirm the purchase to the store.
   Google refunds purchases that are not confirmed within 3 days.
3. The same purchase can arrive more than once. The server ignores repeats.
4. **Pending payments** (slow payment methods): show `PENDING`, unlock only when paid.
5. **Reinstall or new phone:** Google Play returns the purchases on the first fetch, so no restore button is needed on Android. iOS needs one later.
   An empty answer while offline does **not** mean "owns nothing".
6. **Refunds:** each start checks purchases again. A refunded item is removed and unequipped without a message.
7. One purchase token works for at most 5 player IDs [T]. That covers reinstalls and second phones and stops mass sharing.
8. **Web version:** no money items. Hide SPECIAL and all money cards.

### 8.3 What players can lose
Without a linked account, uninstalling loses **coins and coin items**; money items come back. Say so in Settings → Account: "Your coins are saved
for this install only." My recommendation: add `[SAVE MY PROGRESS]` (link Google Play Games) in step 9, so buyers do not lose their coin items.

### 8.4 Showing items to other players
Add one small networked value to `NetworkPlayer`: hat, wrap, effect and badge as numbers, written by the owner at spawn.
Each item has a permanent `networkId` (1 to 255; 0 = default). An unknown number shows the default, so old builds do not break.
`LobbyPlayerInfo` needs the badge number for player cards.

### 8.5 Optional sign-in, gift and unique names (requested by Rishi, 2027-01-02, not built)

| Topic | Rule |
|---|---|
| Guests | Play everything and earn everything. The game never blocks or nags them |
| Signing in | `[SAVE MY PROGRESS]` in Settings → Account links the anonymous player to a Google account. Default, Rishi can change it: **Sign in with Google**, not Google Play Games. Google's page says Play Games is [not meant as the main system for game progress](https://developer.android.com/games/pgs/overview), and [Sign in with Google](https://developer.android.com/identity/sign-in/credential-manager-siwg) also works on the web. **[CHECK]** that Unity's service can link an anonymous player to it. Coins and items then survive a new phone |
| Gift, once per account | An exclusive badge plus 150 coins [T]. The badge is a new item and needs the next free permanent number (22) |
| Welcome gift | Stays for everyone (150 coins + Rookie badge), signed in or not |
| Unique names | Unity's service adds a number to each name, for example `Bandit#1234`. Show the number only where two players could be mixed up, such as the profile and a later friends list |

- Only looks and coins as a gift, never anything that helps in a match.
- Build it with step 9, or with step 7 if the Play account exists by then. The badge needs art (step 6).

---

## 9. Age, consent and privacy

This is my reading of the rules, not legal advice.

| Topic | Do this |
|---|---|
| Age check | Under 13 until the whole birth month has passed, because only month and year are known |
| Google's age data (Rishi's idea, 2027-01-02) | Only as an **extra** check, never instead of our question. Google's Play Age Signals can return 0-12, 13-15, 16-17 or 18+, but in most places only if the player shares it. No answer = our own question decides. A game sign-in alone gives no age. **[CHECK]** India, APKs from outside the Play Store, a Unity plugin, and what the data may be used for |
| What is stored | Only the band: `Under13`, `Teen` (13 to 17) or `Adult`. Never the birth date. Never sent to analytics |
| Under 13 | Blocked on this device. Asked again after 30 days [T], because phones are shared in families. **[CHECK]** the number with a lawyer |
| Teens and adults | Same game, same shop, same ads |
| Ads | Non-personalised for everyone, teen protection tag for teens, content rating at most **PG** [T] |
| Advertising ID | Remove the `AD_ID` permission from the Android build and declare "not used" in Play Console. **[CHECK]** that AdMob still fills ads |
| Consent message | Not needed for ads in India today (my reading). **Required before opening the UK, EU or Switzerland**, because non-personalised ads still use identifiers there. Use Google's own consent tool |
| India from 13 May 2027 | Everyone under 18 counts as a child. Ask a lawyer whether the anonymous player ID needs a parent's consent |
| Data deletion | Settings → Account → `[DELETE MY DATA]`, plus a web page. Warn that coins and coin items are gone |
| Store page | Ages 13+, "contains ads" and "in-app purchases" ticked, pictures that do not look made for small children |

**How to switch personalised ads off:** in the current plugin the age setting is `AgeRestrictedTreatment` (`Child`, `Teen`, `Unspecified`). I did not
find a documented "off for everyone" switch in the Unity guide. **[CHECK]** at build time: the ad request extra `npa = 1`, and the AdMob console setting.

**Order at start:** splash → age question → server sign-in → ads (only if `adsEnabled`). Nothing may start earlier.

---

## 10. Countries

1. **3a:** India only, coins only.
2. **3b:** money shop in India, then a few higher-income countries. Rishi picks them then. Before each one check: age laws (some US states
   have their own), the consent message for the UK and EU, and ping. Photon now runs in the `in` region only, so far-away players will lag.
3. Finish Google's identity check for Indian sellers before selling abroad. Start it early, because it can take time.

---

## 11. Settings assets and code

New assets in `Assets/_Project/Settings/`:

| Asset | Fields |
|---|---|
| `EconomySettings` | The flags from section 3 and `questSwapEnabled`; all coin values, caps and match rules from 5.1; quest list, count and stack limit; weekly days and gift; chest interval and odds; welcome gift |
| `AdSettings` | Daily limits, `minMatchesBeforeAds` 3, bonus coins 30, content rating, ad unit IDs, `useTestAds` |
| `CosmeticCatalog` | List of all `CosmeticItem` assets, price per rarity, defaults |
| `CosmeticItem` (one per item, in `Settings/Cosmetics/`) | `id`, `networkId`, `slot`, `displayName`, `description`, `icon`, `rarity`, `priceType` (Free / Coins / Money), `playProductId`, prefab or material, `packItems` |
| `AgeGateSettings` | `minimumAge` 13, `retryDays` 30 |

- **One source of numbers:** the server needs the same values. An editor menu item exports `EconomySettings` and the catalogue to the
  server's config file. Never type them twice.
- Texts go in `UIStrings.asset`. Ad unit IDs are not secret. The Google key for checking purchases **is**: it lives only on the server.

New scripts in `Assets/_Project/Scripts/Economy/`:

| Script | Job |
|---|---|
| `EconomyService` | The only entry point for UI and gameplay: balance, buy, claim, equip, `OnChanged` |
| `IEconomyBackend` | `LocalBackend` (device only, for development) and `CloudBackend` |
| `MatchRewardReporter` | Tracks time and idling. Called next to `MatchHistory.RecordMatch` in `PlayerStats` |
| `PlayerCosmetics` | Puts items on a player, bot or menu character |
| `AdService`, `IRewardedAdProvider` | Section 6 |
| `StoreService` | Unity IAP |
| `AgeGate` | Section 9 |

Existing code to change: `ResultsOverlayUI` (remove the fixed 50 / 35 / 25), `MenuController`, `WeaponVisuals` (accept a wrap material),
`UIConfettiBurst` and the capture event (effect of the scoring player), `UIPlayerCard` and the scoreboard (badge).

**Numbers to record**, with no personal data: `coins_earned` (source), `item_viewed`, `item_bought` (coins or money), `ad_offered`, `ad_watched`,
`ad_failed`, `quest_claimed`, `chest_opened`.

---

## 12. Build steps

One step per session, each tested before the next. Tiers are from `AGENTS.md`.

| Step | Work | Test | Tier |
|---|---|---|---|
| 0 | Hide the fake coins and the ad button while `coinsEnabled` is off | Finish a match: no coins shown | TINY |
| 1 | `AgeGate` + blocked screen | All age cases in section 13 | FAST |
| 2 | Settings assets, `EconomyService` + `LocalBackend`, match coins, Results breakdown | Win, lose, join late, idle | FAST |
| 3 | `PlayerCosmetics` with 2 test hats, 1 wrap, 1 effect, 1 badge, synced online | Two clients see each other's items | STRONG |
| 4 | Shop + Item Preview, coin items, menu coin pill | Buy, equip, restart the game | FAST |
| 5 | Quests, weekly gift, chest, welcome gift | Change the test clock by a day and a week | FAST |
| 6 | Art for the 12 coin items + Rookie badge | Fairness limits in 4.2 | Rishi + FAST |
| 7 | Unity Cloud link, sign-in, `CloudBackend`, server module, delete data. **3a can start** | Clear app data; edit the local copy; repeat a claim | STRONG |
| 8 | `AdService` with `FakeAdProvider`, then AdMob test ads on a phone | The table in 6.3 | FAST |
| 9 | Unity IAP, `VerifyPurchase`, 6 products, `[SAVE MY PROGRESS]`, art for money items | Play licence testers: buy, cancel, pending, refund, reinstall | STRONG |
| 10 | Privacy policy, Play forms, turn on ads, then the money shop. **3b starts** | Full check of section 13 on 2 phones | Rishi + STRONG |

Only Rishi can do these: create the Unity Cloud, AdMob and Play accounts, the identity check, tax forms, product prices, and buying or making art.
Asset packs: note each licence in `docs/ASSETS.md` and make sure it allows selling the item inside a game.

---

## 13. Acceptance checks

**Coins**
- [ ] Win with 1 capture and no other flag action: 25 + 15 + 8 = 48. Loss with nothing: 25. Best case never above 55.
- [ ] Joining 90 s before the end pays 0 and says why. Leaving early pays 0.
- [ ] Match coins stop at 400 a day; quests still pay.
- [ ] A new player with three losses and the "Finish 2 matches" quest has at least 250 coins.
- [ ] Changing the phone's clock changes nothing.
- [ ] Sending the same match, claim or ad ID twice pays once.
- [ ] Editing the saved data on the device does not change the balance after a restart.

**Shop**
- [ ] No screen or product sells coins, chests, or anything containing them.
- [ ] Every money price matches Google's payment sheet, in rupees for an Indian account.
- [ ] Cancelled payment: nothing changes. Pending payment: item stays locked until paid.
- [ ] Reinstall: money items come back without a button. Refund: item is gone after the next start.
- [ ] Offline start: owned money items still show as owned.
- [ ] WebGL build: no money items, no ad buttons, no errors.
- [ ] All buttons at least 120 × 120 and texts at least 32 px, checked on a 20:9 phone.

**In a match**
- [ ] Hitting a player works the same with and without a hat (same collider).
- [ ] Teams are readable at 50 m [T] with every hat, seen from both teams.
- [ ] No hat reaches more than 0.25 m above the head or 0.1 m past the body, measured in the editor.
- [ ] Hats do not block the own camera when it is close to a wall, or clip the carried flag.
- [ ] 8v8 with hats stays under about 150 draw calls and at least 30 FPS on the cheap test phone.
- [ ] An older build showing an unknown item displays the default.

**Ads and age**
- [ ] No ad can start while connected to a room. The rematch works normally after an offer was shown.
- [ ] The offer is hidden in the first 3 matches and after 3 doubles that day.
- [ ] Closing the ad early gives nothing and keeps the offer. No video available does not use up a try.
- [ ] Born 13 years ago this month: blocked. Born 13 years ago last month: allowed.
- [ ] Under 13: no server, ad or analytics request leaves the phone. Closing and reopening the app stays blocked.
- [ ] The birth date is not stored anywhere on the device or server.

---

## 14. Still to confirm

| What | Who | Before |
|---|---|---|
| Account ownership and income sharing (decision 12) | Rishi | Step 9 |
| GST and exporter registration question | Accountant | Step 9 |
| Is an anonymous ID a child's personal data in India? Is a 30-day retry fine? | Lawyer | 13 May 2027 |
| Lowest allowed price in India | Rishi, in Play Console | Step 9 |
| How non-personalised ads are switched off, and ad supply without the advertising ID | Builder | Step 8 |
| CrazyGames: are ads between matches required? | Rishi, by email | Web release |
| Play Age Signals: does it answer in India, and for what may it be used? | Builder | The sign-in of 8.5 |
| Do real matches pay about 40 coins? | First 100 test matches | 3a |

**Sources checked for this spec, 31 December 2026**

- Unity: [purchases](https://docs.unity.com/en-us/iap/purchases.md), [restoring](https://docs.unity.com/en-us/iap/restore-purchases.md),
  [checking receipts](https://docs.unity.com/en-us/iap/receipt-validation.md), [setup](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing.md)
- AdMob: [rewarded ad rules](https://support.google.com/admob/answer/7313578), [age and content settings](https://developers.google.com/admob/unity/targeting),
  [platforms](https://developers.google.com/admob/unity/quick-start), [test ads](https://developers.google.com/admob/unity/test-ads),
  [non-personalised ads](https://support.google.com/admob/answer/7676680)
- Everything else: the report and this project's code
