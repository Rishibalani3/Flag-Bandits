# Flag Bandits: how to earn money and keep players

Research report, 30 December 2026. It guides later design specs; it is not a spec itself. It is not legal or tax advice.

**How to read the claims**

- A linked statement is a sourced fact. "Weak source" means a vendor blog, a third-party estimate or an old figure.
- **(est.)** means my own estimate or calculation.
- Prices are in US dollars unless marked. I used ₹93.5 per $1, the [28 December rate](https://deccanherald.com/business/markets/rupee-slumps-50-paise-to-close-at-9351-against-us-dollar-4269981).
- I assumed the developer account will be registered in India. If not, the payout and tax rows in section 4 change.

---

## 1. One-page summary

**Recommendation.** Launch with two income sources and nothing else:

1. **Cosmetics sold directly for real money.** Outfits, hats, weapon skins and one Supporter Pack, each with a visible price. No paid currency and no paid random boxes.
2. **Opt-in rewarded ads.** The player chooses to watch a video for a fixed, stated reward, mainly double coins on the results screen.

Add a **season pass** only after players are proven to come back. A pass sells a reason to return, so it cannot create one.

**The main numbers**

| Question | Answer |
|---|---|
| Middle-case income | About **$290 a month** at 10,000 installs a month (est.) |
| Low and high cases | About **$6** and **$4,200** a month (est.) |
| Income per 1,000 daily players | About **$325 a month** in the middle case; about **$100** if every player is in India (est.) |
| Running cost at launch | **$25 once**, then **$0 to $9 a month** up to roughly 4,000 daily players |
| Daily players to cover that cost | About **30** in the middle case, about **350** in the worst India-only case (est.) |
| First real cost jump | Photon goes from $8 to **$125 a month** past roughly 4,000 daily players |
| Retention to aim for | 30% of new players back next day, 6.5% after a week, 1.7% after a month (top quarter of mobile games) |

**What this means**

- **Costs are not the danger. Too few players is.** The game is very cheap to run, but only about [1.3% of mobile games released in 2025](https://www.pocketgamer.biz/report-only-2500-of-190000-mobile-games-released-in-2025-surpassed-500000-downloads/) passed 500,000 downloads. My high case assumes you are roughly in that group.
- **India brings players; the US and Europe bring money.** In the middle case, 20% of players produce 77% of purchase income (est.).
- **Do not buy ads to grow at first.** A new player earns about 1 cent in India and 11 cents in the US and Europe (est.). An install costs about [3 cents in India and $2.60 in the US](https://www.appsflyer.com/blog/measurement-analytics/gaming-app-market-benchmarks-q3/).
- **Bots decide whether the game survives.** Finding ten humans in ten seconds needs about 420 people online at once (est.).

**Four changes to the current backlog**

| Backlog idea | Change |
|---|---|
| Login streak | Replace with "play any 3 days this week". No reset, no loss. |
| Free spin for an ad | Drop it. Use a fixed reward. |
| Ranked ladder, clans and weekend modes as extra queues | Do not split players. Keep one queue and swap what is in it. |
| Season pass at launch | Move it to after soft launch, behind a retention test. |

---

## 2. The earning model

### Words you will need

| Term | Meaning |
|---|---|
| **DAU / MAU** | Daily / monthly active users: different people who play in a day / month |
| **D1, D7, D30 retention** | Share of new players who come back 1, 7 or 30 days after installing |
| **IAP** | In-app purchase: anything bought with real money in the game |
| **Conversion** | Share of players who ever pay |
| **ARPPU** | Average revenue per paying user |
| **ARPDAU** | Average revenue per daily active user, per day |
| **eCPM** | What you earn per 1,000 ad views |
| **CPI** | Cost per install, if you advertise the game |
| **CCU** | Concurrent users: people connected at the same moment. Photon bills on this |

### Options compared

| Option | What the player pays for | Evidence | Verdict |
|---|---|---|---|
| **Direct cosmetics** | Looks and identity | Among Us sells bundles directly at [$1.99 to $2.99](https://apps.apple.com/us/app/id1351168404). Works, but the biggest earners I checked also sell power or characters. | **Launch** |
| **Rewarded ads** | Time, not money | In action games [28.1% of daily players watch](https://unity.com/resources/mobile-growth-monetization-report-2024), 3.6 views each. Low income in India. | **Launch** |
| **Supporter / starter pack** | A cheap first purchase | Mini Militia sells a starter pack at [₹179 / $1.99](https://apps.apple.com/in/app/id405885221). I found no good conversion figure. | **Launch**, one pack |
| **Season (battle) pass** | A reward track over weeks | In casual hybrid games it was only [1% to 11% of revenue](https://appmagic.rocks/files/img-blog/EN_Monetization_Report_2025.pdf). Needs steady new content. | **Later** |
| **Ad removal** | No interruptions | You have no forced ads, so there is nothing to remove. No-ads offers also ["rarely reach the top"](https://appmagic.rocks/files/img-blog/EN_Monetization_Report_2025.pdf). | **Skip** |
| **Paid currency (gems)** | Tokens, then items | Adds legal duties in several places (section 8). Stumble Guys [now sells its pass for cash](https://www.stumbleguys.com/news/update100), not gems. | **Skip at launch** |
| **Paid random boxes** | A chance at an item | [PEGI 16 by default](https://pegi.info/index.php/news/pegi-expands-age-rating-criteria-interactive-risk-categories) since June 2026 and banned for minors in Brazil. | **Never** |
| **Selling weapons or stats** | Power | Breaks your own rule. | **Never** |

### How the money reaches you

**A purchase.** The player pays in Google Play. Google keeps its fee and pays you [around the 15th of the next month](https://support.google.com/googleplay/android-developer/answer/137997). You keep about 85 cents of each dollar, before tax.

**An ad view.** An advertiser pays the ad network (for example Google AdMob). The network keeps its share and credits you. AdMob pays [around the 21st of the next month](https://support.google.com/admob/answer/2772140), but only once you reach [$100](https://support.google.com/admob/answer/2772208).

That threshold matters. In the middle case ads earn about $27 a month, so the first payout takes about four months (est.). Using several ad networks early splits the money below each one's minimum, so **start with AdMob alone**.

> Older Unity ad tutorials are out of date. The ironSource ad network [stops serving on 31 December 2026](https://unity.com/products/ironsource-ads-sunset). Put ads behind one small interface in code so the provider can be swapped.

---

## 3. How it works inside Flag Bandits

### Where things go

| Place | What appears | Rule |
|---|---|---|
| **Results screen** | Coins earned, then a "Double coins" ad button | "Play Again" stays the main button. Hide the offer for a player's first 3 matches. |
| **Lobby** | Your bandit in its outfit, 3 daily quests, a daily gift | One quest swap a day by ad, optional |
| **Shop** (now locked in the menu) | 6 to 8 items with fixed prices, and a full catalogue | No fake countdowns. Show items on the player's own character. |
| **Private room** | Everyone's outfits, victory poses | Free showcase for the shop |
| **In a match** | Nothing for sale and no ads | Never offer a respawn, ammo or health for an ad |

**Fairness rules for skins**

- Blue and Red must stay readable at a distance.
- Hitboxes never change.
- No outfit may blend into the map.

### Currency: one, earned only

Use **coins**, earned by playing and never sold. Real-money items show a real price. This is the simplest version to build and avoids most of the rules in section 8.

Sample economy (est., tune after testing):

| Source | Coins |
|---|---|
| Average match (finish + win + flag actions) | 40 |
| Each daily quest (3 a day) | 30 |
| Double coins ad (up to 3 a day) | +40 |
| Daily gift ad (1 a day) | 30 |
| Welcome gift | 150 |

- Three matches plus three quests gives 3 × 40 + 3 × 30 = **210 coins a day** without ads.
- Common item 300, rare 900, epic 2,500. That is about 1.5, 4.5 and 12 days of play.
- A new player gets 150 + 3 × 40 + 30 = **300 coins in the first session**, enough for a first hat. That early reward matters more than the exact prices.

**Bonus chest.** A chest every few matches is fine if it is free, cosmetic and can never be opened or sped up with money. Count matches played, not only wins, so weaker players get it too. Publish the odds. Do not confuse it with the "mystery boxes" planned as in-match pickups.

### Sample price list (est.)

| Item | US | India |
|---|---|---|
| Hat or mask | $0.99 | ₹49 |
| Weapon skin | $1.99 | ₹79 |
| Starter outfit (once per player) | $1.99 | ₹79 |
| Outfit | $2.99 | ₹129 |
| Supporter Pack: outfit, badge and victory pose (no coins) | $2.99 | ₹149 |
| Premium outfit with capture effect | $4.99 | ₹249 |
| Season pass (later) | $3.99 | ₹149 |

Why India is cheaper: most games I checked simply charge about ₹90 to ₹115 per dollar, but Stumble Guys charges India [₹59](https://apps.apple.com/in/app/id1541153375) for a pack that costs $1.99 in the US, and its India pass is ₹119 to ₹149. Mini Militia's pass is [₹449](https://apps.apple.com/in/app/id405885221). Google Play [no longer offers pricing templates](https://support.google.com/googleplay/android-developer/answer/6334373?hl=en), so set the rupee price on each product yourself.

### Sample season (later, est.)

**"Season 1: Dust and Gold"**, 8 weeks, 24 tiers of 500 XP, so 12,000 XP in total.

| | Free track | Paid track (adds) |
|---|---|---|
| Rewards | 8: 4 coin gifts, 2 hats, 1 emote, 1 badge | 16: 1 new outfit, 2 recolours, 3 hats, 2 weapon skins, 2 emotes, 2 capture effects, 2 banners, 2 titles |

- XP: 60 per match, 60 per daily quest, 200 for each of 3 weekly quests.
- Playing 3 days a week, 3 matches a day: 540 + 540 + 600 = 1,680 XP a week, finished in about **7 weeks**.
- Playing 5 days a week: 2,400 XP a week, finished in **5 weeks**.
- All rewards are visible before buying, and none are random. The paid track holds no coins, so coins stay unbuyable.
- Mostly recolours and effects, because one person has to make it all.

---

## 4. Costs and break-even

### Running costs

| Cost | Amount | Notes |
|---|---|---|
| Google Play account | [$25 once](https://support.google.com/googleplay/android-developer/answer/6112435) | |
| Google Play fee | 15% of purchases | On your first $1M a year. You [must enrol](https://support.google.com/googleplay/android-developer/answer/10632485) for the 15% rate. In the US, UK and Europe it is now [10% plus a 5% billing fee](https://support.google.com/googleplay/android-developer/answer/16954621). |
| Photon, up to 100 CCU | [Free](https://ai.photonengine.com/pricing.md) | Commercial use allowed, one app. Extra players are refused. |
| Photon, 200 CCU | [$8 a month](https://ai.photonengine.com/pricing.md) | New since 18 December 2026. Older guides quote $95 a year. |
| Photon, 500 / 1,000 / 2,000 CCU | [$125 / $250 / $500 a month](https://ai.photonengine.com/pricing.md) | |
| Unity | [Free under $200,000 a year](https://unity.com/products/pricing-updates) | The Runtime Fee was cancelled |
| Accounts, saves, small server checks | Free at this size | [Unity Gaming Services free limits](https://unity.com/products/gaming-services/pricing), including analytics up to 50,000 monthly players |
| Web domain | about $11 a year | Optional; useful for the privacy policy |
| Apple (later) | [$99 a year](https://developer.apple.com/programs/whats-included/) | Plus [15% of purchases](https://developer.apple.com/app-store/small-business-program/) in the small business programme |

Not included: your AI tool subscriptions, art packs, and your time. Those are probably your largest real costs.

**The free Photon plan covers the whole closed beta.** Even 50 testers online together is under 100 CCU.

### How many players each Photon plan holds

Photon estimates [1 CCU for every 20 daily players](https://ai.photonengine.com/pricing.md). If your players mostly come online in the same evening hours, plan for half that (est.).

| Plan | Daily players, Photon's estimate | Daily players, cautious (est.) |
|---|---|---|
| Free, 100 CCU | 2,000 | 1,000 |
| $8, 200 CCU | 4,000 | 2,000 |
| $125, 500 CCU | 10,000 | 5,000 |

Photon adds up the peak of **each region**, so staying in one region is also cheaper. Traffic above 3 GB per CCU costs [$0.10 per GB in Asia](https://ai.photonengine.com/pricing.md) on the larger plans. I could not find how much a Shared Mode shooter uses, so measure it in the beta.

### Break-even (est.)

Break-even daily players = monthly cost ÷ monthly income per daily player. Income figures come from section 5.

| To cover | Worst: India only, low | Low | Middle | High |
|---|---|---|---|---|
| Income per 1,000 daily players, per month | $25 | $95 | $325 | $785 |
| **$9 a month** (Photon $8 + domain) | 353 | 94 | **28** | 11 |
| **$134 a month** (Photon $125 + domain + Apple) | 5,248 | 1,407 | **413** | 171 |
| **$1,000 a month** (a small income for you) | 39,167 | 10,496 | **3,081** | 1,275 |

The only awkward zone is an India-only audience with weak spending: between about 4,000 and 5,200 daily players, the $125 plan costs more than the game earns.

### Getting paid from India, and tax

- **Do this early.** New Indian developers must [pass BillDesk identity checks](https://support.google.com/paymentscenter/answer/7421525) before selling to anyone outside India. For an individual the page lists PAN and Aadhaar. A sole proprietorship also needs a business current account.
- **Sales to Indian players:** GST (India's sales tax) is [your responsibility](https://support.google.com/googleplay/android-developer/answer/138000), not Google's. Google also withholds [0.1% income tax with a PAN, 5% without](https://support.google.com/googleplay/android-developer/answer/9384608).
- **Sales abroad:** Google collects and pays local sales tax in many countries.
- **GST registration** generally starts at [₹20 lakh yearly turnover](https://gstcouncil.gov.in/sites/default/files/2024-05/notfctn-65-central-tax-english.pdf) for services. Sources disagree on whether exporters below that must register. Ask a chartered accountant this one question before you switch on purchases.
- **US tax forms:** Apple requires one. AdMob says it ["rarely"](https://support.google.com/admob/answer/4381375) withholds.

---

## 5. Realistic numbers

### Retention

| | D1 | D7 | D30 |
|---|---|---|---|
| Median mobile game, 2025 | ~22% | just under 4% | ~0.7% |
| Median in Asia | 17.5% | 2.7% | 0.5% |
| Top quarter | just above 30% | 6% to 7% | 1.6% to 1.8% |
| Action games, India, Android | 27.3% | 5.3% | not published |
| Action games, US, Android | 23.5% | 5.8% | not published |

The first three rows are from [GameAnalytics](https://www.gameanalytics.com/reports/2026-mobile-pc-gaming-benchmarks), covering 16,262 games. The last two are from [AppsFlyer](https://www.appsflyer.com/blog/measurement-analytics/gaming-app-market-benchmarks-q3/) and cover players brought in by ads. **I found no published figures for shooters alone.**

### Paying players

Share of new shooter players who buy anything within 30 days, [AppsFlyer, Q3 2026](https://www.appsflyer.com/blog/measurement-analytics/gaming-app-market-benchmarks-q3/), Android:

| India | Indonesia | Brazil | Germany | US | UK |
|---|---|---|---|---|---|
| 0.57% | 0.79% | 1.34% | 2.08% | 3.09% | 3.12% |

These are mostly large games with ad budgets. An unknown game without power for sale should expect less.

You will also see "[about 26% of Indian gamers pay](https://gamedevreports.substack.com/p/niko-partners-the-indian-games-market)". That counts anyone who paid in any game. Do not use it to plan one game.

### Rewarded ad rates (eCPM, Android)

| Market | Rate per 1,000 views | Source |
|---|---|---|
| India | $1.51 | [TopOn, first half 2025](https://mores.toponad.com/reports/TopOn%20Global%20Mobile%20Games%20Monetization%20Report%20_%202025%20H1.pdf) |
| India | $2.43 | [Lumikai, 2025](https://respawn.outlookindia.com/gaming/gaming-news/lumikai-india-gaming-market-1-5-billion-rmg-ban-2025) |
| Europe and North America | $10.66 | TopOn, same report |
| US | about $13 to $30 | [Appodeal](https://appodeal.com/wp-content/uploads/2025/03/Quarterly_Mobile_eCPM_Report_-_Q4_2024.pdf) and [Tenjin](https://gamedevreports.substack.com/p/tenjin-ad-monetization-in-mobile-00b), both 2024 |

**Expect less than these.** For legal safety I recommend ads that are not based on personal data (section 8). Facebook's own test found revenue fell [more than 50%](https://developers.facebook.com/blog/post/2020/06/18/value-of-personalized-ads-thriving-app-ecosystem) without personalisation. That is an ad seller's figure from 2020, but it is the best I found.

### ARPDAU

I found no reliable figure for shooters or for India. Two rough checks: Free Fire at about [$0.03 a day](https://www.blog.udonis.co/mobile-marketing/mobile-games/free-fire-player-count) (weak source), and Shell Shockers, a browser shooter, at about 1 to 4 cents (est., from [its founder's figures](https://newsletter.gamediscover.co/p/deep-dive-shell-shockers-multi-million)). My middle case is 1.1 cents.

### Three scenarios (est.)

**Assumptions.** All three assume 80% of installs from India and similar markets, and 20% from the US and Europe.

| Assumption | Low | Middle | High | Basis |
|---|---|---|---|---|
| Installs a month | 1,000 | 10,000 | 50,000 | High is close to the top 1.3% of games. Others are guesses. |
| Days played per install, first 90 days | 1.9 | 2.7 | 3.2 | Calculated from Asia median, between median and top quarter, and top quarter |
| Payers, India / US+EU | 0.1% / 0.5% | 0.3% / 1.5% | 0.57% / 3% | High equals the AppsFlyer benchmark |
| Spend per payer, India / US+EU | $1.50 / $5 | $3 / $8 | $5 / $10 | Midcore average is [$9.80 over 90 days](https://gamedevreports.substack.com/p/appsflyer-app-monetization-in-2026) |
| Ad views per daily player | 0.3 | 0.6 | 1.0 | High equals Unity's action-game figure (28.1% × 3.6) |
| Ad rate used, India / US+EU | $0.60 / $4.30 | $0.75 / $5.30 | $1.70 / $14 | Table above, cut by 60%, 50% and 30% for non-personalised ads |

**Results per month**

| | Low | Middle | High |
|---|---|---|---|
| Daily players | 63 | 900 | 5,333 |
| Paying players | 2 | 54 | 528 |
| Purchases, before fees | $6 | $312 | $4,140 |
| Purchases, after 15% fee | $5 | $265 | $3,519 |
| Ad income | $1 | $27 | $666 |
| **Total to you, before tax** | **$6** | **$292** | **$4,185** |
| Per year | $72 | $3,505 | $50,215 |
| Photon plan needed | Free | Free | $125 a month |

**The middle case, step by step**

1. India: 8,000 installs × 0.3% = 24 payers × $3 = $72.
2. US and Europe: 2,000 installs × 1.5% = 30 payers × $8 = $240.
3. Purchases: $312 × 0.85 = **$265**.
4. Days played: 10,000 × 2.7 = 27,000. Divided by 30, that is 900 daily players.
5. Ads in India: 21,600 days × 0.6 views × $0.75 ÷ 1,000 = $9.72.
6. Ads in the US and Europe: 5,400 × 0.6 × $5.30 ÷ 1,000 = $17.17.
7. Total: $265 + $27 = **$292**.

**What moves the middle case most**

| Change | Effect on income |
|---|---|
| Double the installs | +100% |
| Double the share who pay | +91% |
| US and Europe from 20% to 40% of players | +70% |
| Double the ad views per player | +9% |

So **do not chase more ad views**. Good skins and players from richer countries matter far more. Doubling retention shows only +9% here because the model fixes spending per install. In reality, longer play gives more chances to buy and keeps matches full.

With **every** player in India, the middle case falls from $292 to **$89 a month**.

---

## 6. Keeping players

### The biggest risk is an empty game

*Last Flag*, another capture-the-flag shooter, launched in April 2026 with famous founders. It [never passed 600 concurrent players on Steam](https://kotaku.com/online-shooter-from-imagine-dragons-lead-singer-is-winding-down-less-than-three-weeks-after-launch-2000692550) and was winding down within three weeks. It cost $14.99 on PC, so it is not the same case, but it is the closest one I found.

**The queue sum (est.).** A 6-minute match plus a 1-minute break is 420 seconds. So in any 10 seconds, about 1 in 42 online players joins the queue.

- Ten humans in 10 seconds needs about **420 people online**.
- Two humans in 10 seconds needs about **84**.

The "under 10 seconds" goal is right, but only bots can deliver it. The best addition is letting a human **replace a bot in a running match**. With it, 50 people online can already fill five rooms.

### Ranked: effect against build effort

Ranking is my judgement. Evidence strength is shown because much of this field has no good tests.

| # | Feature | Effect | Effort | Evidence |
|---|---|---|---|---|
| 1 | **One queue, bots start the match, humans replace bots** | Very high | Medium | Strong logic. One developer's sums show [three modes instead of one](https://joostdevblog.blogspot.com/2015/09/designing-matchmaking-for-smaller.html) raised waiting from about 2 to 7 minutes. |
| 2 | **Gentle first 1 to 2 matches** | High | Low | Good. Slightly weak bots in PUBG went with [about 50% more playtime](https://news.ufl.edu/2026/07/ai-game-opponents/). |
| 3 | **Smooth, crash-free game on cheap phones** | High | Medium | Google may show games less often above [1.09% crashes](https://developer.android.com/topic/performance/vitals) |
| 4 | **Rematch, stay in the room, share a code** | High | Low | Moderate. Mini Militia's original developer [relaunched it around local Wi-Fi play](https://play.google.com/store/apps/details?id=com.appsomniacs.mmc&hl=en_IN). |
| 5 | **Coins, levels, first unlock in session one** | Medium-high | Medium | Moderate |
| 6 | **3 daily and 3 weekly quests** | Medium | Low-medium | Mixed. Good when met in normal play, [a chore when forced](https://research-portal.uu.nl/ws/files/140472596/3549489.pdf). |
| 7 | **Free bonus chest** | Medium | Low | Moderate. Brawl Stars' recovery [began around its free drops](https://mobilegamer.biz/supercell-explains-brawl-stars-big-comeback-from-an-all-time-low-to-8-8x-revenue/), but much else changed too. |
| 8 | **Weekend rules** ("Shotguns Only") that replace the normal mode | Medium | Low | New modes give [short bumps](https://supercell.com/brawlstars/en/blog/community/2025-in-review-franks-blog-post/) |
| 9 | **Friends list and party** | Medium-high | Medium | Only vendor data |
| 10 | **Second map** | Medium | High | Logical, not measured |
| 11 | **Visible rank inside the one queue** | Low-medium | Low | Mixed |
| 12 | **Season pass** | Medium | High | Every large comparable has one; none is solo-made |
| 13 | **Clans** | Low now | High | [Negligible without chat and events](https://naavik.co/f2p-mobile/building-clan-features/) |

### Your backlog against the evidence

| Idea | Verdict | Reason |
|---|---|---|
| Bot-assisted first matches | **Supported** | Aim for a close win, not a walkover. In 36.9 million EA matches, [quitting was lowest after a win that followed losses](https://arxiv.org/pdf/1702.06820) (about 2.7%), against 3.7% after three straight wins and 5.1% after three losses. |
| Queue under 10 seconds | **Supported**, with bots | See the sum above |
| 3 daily quests | **Mixed** | Finishable in 2 to 3 normal matches. Let missed ones stack. "Play with a friend" beats "win 3". |
| Login streak | **Weakened** | [Broken streaks reduce motivation](https://www.udel.edu/udaily/2024/march/power-of-streaks-motivation-jackie-silverman), and India's draft child rules target them. |
| Bonus chest | **Supported** if never tied to money | |
| Badges | **Unproven** | Use Google Play achievements; they are cheap |
| Ranked ladder | **Weakened** for now | It splits a small crowd. Shared Mode also trusts clients, so cheats would spoil it. |
| Rematch button | **Supported** | Cheap, keeps groups together |
| Clans | **Too early** | |
| Weekend modes | **Supported** only as a replacement | Same rule for the planned Crown and Bomb modes |
| Cosmetic-only shop | **Supported**, modest income | |
| Season pass | **Right idea, later** | |
| Slow coin earning | **Mixed** | Slow is fine after a fast first unlock |
| Ad: double coins | **Supported** | Do not also sell coins, or the ad competes with the shop |
| Ad: quest swap | **No evidence either way** | Low priority |
| Ad: free spin | **Weakened** | No evidence found, and it looks like gambling to a rating board |

### Be open about bots

I found no rule that forces a free game to label bots. But a US jury awarded [$420 million against a game company](https://www.kelleydrye.com/viewpoints/blogs/ad-law-access/game-company-hit-with-420-million-false-advertising-verdict) partly because its adverts implied human opponents. Those were cash-prize games, so your risk is far lower. It is still easy to avoid: say "bots fill empty spots" in the store text, tag them on the scoreboard, and never write "real players only".

### Finding players in India

Indian gamers discover games through [social media (58.7%), short-video apps (46.6%) and streamers (45.3%)](https://gamedevreports.substack.com/p/niko-partners-the-indian-games-market). Short clips of flag captures and mortar hits are your cheapest marketing. New competition: [Free Fire India launched on 28 October 2026](https://techcrunch.com/2026/10/28/free-fire-returns-to-india-as-garena-launches-localized-version-four-years-after-ban/). Do not compete on realism. "Six-minute capture the flag with friends" is a clearer pitch.

---

## 7. Platforms

| | Web portals | Google Play | Apple (later) |
|---|---|---|---|
| **Best use** | Testing, early crowd, some ad income | Main home of the game | Higher-spending players |
| **Purchases** | Mostly not available | Yes | Yes |
| **Ads** | Portal's own ads only | Your choice | Your choice |
| **Fee** | Portal keeps a share | 15% | 15% + $99 a year |
| **Coming back** | Weak: top CrazyGames shooters average [6.5% D1](https://docs.crazygames.com/resources/monetizing-action/) | 22% median | Often higher; US action games 32.8% on iOS |

**CrazyGames is the best portal fit.**

- It does [not require exclusivity](https://files.crazygames.com/documents/developer_terms_20250818.pdf).
- It needs a [first download of 50 MB or less](https://docs.crazygames.com/requirements/intro/) (20 MB for its mobile homepage) and content suitable for PEGI 12.
- Purchases are [by invitation only](https://docs.crazygames.com/sdk/in-game-purchases/).
- Its standard revenue share is not published.

**Poki does not fit now.** It allows [no in-app purchases](https://developers.poki.com/guide/requirements-quality), and its preferred deal is [five years of web exclusivity](https://developers.poki.com/guide/revenue-deal-types).

**Can you refuse forced ads on portals?** Probably. CrazyGames' ad rules never call mid-game ads mandatory, and one of its guides says [relying on rewarded ads "may be the better fit"](https://docs.crazygames.com/resources/monetizing-driving/) for some driving games. No portal guarantees it, so **ask CrazyGames in writing**. The portal may still show its own ads around the game. Skipping mid-game ads also has a price: they are often [40% to 60% of casual-game earnings](https://docs.crazygames.com/resources/midgame-ads-pacing/) there.

**Expect small web income.** Published examples run from about [$0.50 per 1,000 plays without mid-game ads](https://abhisundu.com/posts/marketing-free-games/) to about [€4 per 1,000 players](https://browsergaming.com/guides/how-browser-games-make-money/) (weak sources). At 50,000 plays a month, $0.50 to $4 per 1,000 is roughly $25 to $200 (est.).

**Web will not feed Android much.** CrazyGames [bans app-store links inside games](https://docs.crazygames.com/requirements/gameplay/). I found no measured rate of web players moving to mobile.

---

## 8. Rules and risks

The pattern: almost every loot-box rule depends on whether money is involved, directly or through a currency that can be bought. **If coins can never be bought, most of the risk disappears.**

| Rule | What it means for you |
|---|---|
| **Google Play payments** | Digital items [use Play's billing](https://support.google.com/googleplay/android-developer/answer/9858738?hl=en), with exceptions in some countries. The exceptions save a tiny game little. |
| **Google Play age groups** | Ticking any under-13 group brings in the strict [Families rules](https://support.google.com/googleplay/android-developer/answer/9867159?hl=en). Google may also reject a 13+ app whose store pictures look made for young children. **This is a real risk for a cartoon game.** |
| **New Play accounts** | Personal accounts need [12 testers for 14 days in a row](https://support.google.com/googleplay/android-developer/answer/14151465). Run your closed beta through Play's closed testing and it counts. |
| **Rewarded ads** | AdMob: the player [clearly opts in](https://support.google.com/admob/answer/7313578), the reward is stated first, and it is never cash or tradeable. |
| **Apple** | Purchases must be restorable, bought currency may not expire, and loot-box odds must be shown ([guidelines](https://developer.apple.com/app-store/review/guidelines/)). |
| **India: privacy (DPDP Act)** | A child is anyone **under 18**. The law [bans tracking and targeted ads at children](https://www.dpdpa.com/dpdpa2023/chapter-2/section9.html) and requires a parent's verified consent before using a child's personal data. It applies from **13 May 2027**. Fines for child-data breaches reach [₹200 crore](https://static.pib.gov.in/WriteReadData/specificdocs/documents/2025/nov/doc20251117695301.pdf). |
| **India: draft child-safety guidelines** | A [consultation draft](https://ncpcr.gov.in/suggestion/view.php?file=draft-guidelines-social-media-gaming.pdf) would switch off login rewards, streaks, countdowns and limited-time offers for child accounts. It is not law and its force is doubtful, but it shows the direction. |
| **India: Online Gaming Act** | Bans games played for money stakes; [casual games are allowed](https://pib.gov.in/PressReleasePage.aspx?PRID=2256973). Fixed-price cosmetics very likely fall outside it (my reading). Never add cash prizes, paid entry or item trading. |
| **US: children under 13 (COPPA)** | The updated rule has been [fully in force since 22 April 2026](https://www.govinfo.gov/content/pkg/FR-2025-04-22/html/2025-05904.htm). |
| **US: state age laws** | Texas is live. California and Alabama start 1 January 2027, with [Utah and Louisiana](https://www.privacyworld.blog/2026/11/app-store-age-verification-laws-your-questions-answered-updated/) later in 2027. Several are being challenged in court, so check again before a US launch. |
| **Europe** | Consent message needed for [personalised ads](https://support.google.com/admob/answer/13554116?hl=en). A [proposed law](https://commission.europa.eu/document/download/0575d59f-554f-4a9e-b54b-e6b717175809_en?filename=Proposal+for+a+Digital+Fairness+Act_0.pdf) would ban paid random rewards for minors. |
| **Brazil** | Paid loot boxes are [banned in games minors are likely to use](https://www.planalto.gov.br/ccivil_03/_ato2023-2026/2025/lei/L15211.htm). |

### Safest starting setup (my interpretation)

1. Declare the game for ages 13 and up, with store art that does not look aimed at small children.
2. Ask birth month and year neutrally at first launch, before any ad or analytics code starts. Store only the age band.
3. Use non-personalised ads for everyone, everywhere.
4. Guest play by default. Collect as little as possible. No chat.
5. Use generated or filtered names, with a report button.
6. Offer account deletion in the game and on a web page.
7. Show the price and a confirm step before every purchase.

**Still open:** whether an anonymous guest ID counts as a child's personal data in India. Get legal advice on that before May 2027.

### Other risks

- **Cheating.** Shared Mode trusts each player's device. A cheater could fake coins. Because coins buy only looks, damage is limited, but save balances on a server and cap daily earnings.
- **Paid items must be verified on a server**, or fake purchases will unlock them.
- **Developer time.** A shop, pass and events need new art forever. This is the strongest reason to start small.

---

## 9. Roadmap

Each stage has a gate. Do not build the next stage until the gate is passed.

### Stage 1: before the closed beta

**Build**

- Finish mobile controls and performance.
- One queue with bot start, humans replacing bots, and bot tags.
- Gentle first two matches; rematch button; room code sharing.
- Basic analytics: install, match start, match end, quit, crash, queue time, traffic per player.
- Age question, privacy policy, guest accounts.

**Do not build** any shop, ads or pass yet. **Start the paperwork:** Play account and BillDesk checks.

### Stage 2: closed beta, 20 to 50 people

**The question is "is it fun and does it work?", not "will it earn?".** With 50 people, a 30% D1 result could really be anywhere from 17% to 43% (est.), so retention numbers here prove little.

**Gate to pass**

- At least 12 testers stay 14 days (needed for Play).
- Crashes below 1.09% of daily users.
- A typical tester chooses to play 3 or more matches in a sitting.
- Most testers say they would be disappointed if the game vanished.
- Photon peak and traffic measured.

### Stage 3: soft launch

**3a. Retention first.** Release in India without a shop. Add coins, levels, quests, the first unlocks and the free chest. You need at least 1,000 installs to trust D1 and about 3,000 to say anything about D30. If free growth is too slow, 1,000 India installs would cost about $30 at the average rate (est.). Bought players are often lower quality, so use them to learn, not to profit.

**3b. Money second.** When D1 and D7 pass, add the direct shop, the Supporter Pack and the double-coins ad. Then open to a few higher-income countries, once BillDesk checks and age rules are handled. Put the web version on CrazyGames.

### Stage 4: full launch and after

In this order, each only if the last one worked: second map, friends and party, the first 8-week season, visible rank, iOS, clans.

**Gate for the season pass:** D30 at or above 1.5%, at least 1,000 daily players, and one finished season of content **before** you sell it (est.).

### The few numbers to track

| Metric | Stop and rethink | Fix, then retest | Continue |
|---|---|---|---|
| **D1** | below 18% | 18% to 28% | above 28% |
| **D7** | below 3% | 3% to 6% | above 6% |
| **D30** | below 0.5% | 0.5% to 1.5% | above 1.5% |
| **Wait for a match** | over 30 s | 10 to 30 s | under 10 s |
| **Crash rate** | above 1.09% | 0.5% to 1.09% | below 0.5% |
| **Payers within 30 days**, India / US+EU | below 0.1% / 0.5% | up to 0.3% / 1.5% | above 0.3% / 1.5% |
| **Daily players who watch an ad** | below 8% | 8% to 17% | above 17% |

The retention limits follow the median and top-quarter figures in section 5. The rest are my estimates, apart from Google's 1.09%.

**Rules for changing course**

- **D1 stays below 18% after two serious updates:** stop building shop features. The match itself needs work, or the project should become a smaller "play with friends" game.
- **Retention is good but almost nobody pays:** check prices and skin quality before adding any new system.
- **Players come only from India:** keep costs under the $8 plan and treat ads and low rupee prices as the income.
- **Do not judge the shop early.** At 0.3%, 1,000 installs gives about 3 buyers. Wait for about 10,000.

---

## 10. What I could not find

- Retention, daily income or first-purchase figures for shooters alone, or daily income for India.
- A trustworthy season pass conversion rate. Figures such as "18.4% of players buy the pass" are widely copied but have no traceable source, so I left them out.
- Income for any solo-made free mobile team shooter, or for Mini Militia.
- CrazyGames' standard revenue share, or its rules for inviting games to sell items.
- Controlled tests of daily quests, clans, ranked modes or notifications in mobile shooters.
- What it costs a small team to produce a season.
- How well a game does when bots are clearly labelled.

**Least certain parts of this report:** installs per month, spend per payer, and how far non-personalised ads cut income. Replace them with your own data as soon as you have it.

---

## 11. Decisions you need to make

| # | Decision | My recommendation |
|---|---|---|
| 1 | Launch model: direct cosmetics plus opt-in ads, with no paid currency? | **Accepted by Rishi, 30 Dec 2026** |
| 2 | Move the season pass to after soft launch? | **Accepted by Rishi, 30 Dec 2026**, behind the D30 gate |
| 3 | Replace the login streak with "any 3 days this week", and drop the free spin? | Yes to both |
| 4 | Promise that coins and chests can never be bought? | Yes, and write it into `AGENTS.md` |
| 5 | Keep one queue, with special modes replacing the normal one? | **Accepted by Rishi, 2 Jan 2027** |
| 6 | Tag bots openly? | **Accepted by Rishi, 2 Jan 2027** |
| 7 | Minimum age: 13 and up, or accept Google's Families rules? | 13 and up |
| 8 | What happens to under-13s at the age question? | Do not let them in at first; it is the simplest safe choice |
| 9 | Non-personalised ads for everyone, accepting lower income? | Yes |
| 10 | Which country first? | India to test retention, then a few richer countries for income |
| 11 | Is CrazyGames acceptable if it insists on ads between matches? | Ask them first. If they insist, only after the results screen, or skip the portal. |
| 12 | Who owns the Play, Photon and AdMob accounts, and how is income shared? | Decide in writing now. `PROGRESS.md` shows a second contributor. |
| 13 | What monthly income would make this worth continuing, and by when? | Set it before soft launch. $1,000 a month needs about 3,100 daily players in the middle case. |
