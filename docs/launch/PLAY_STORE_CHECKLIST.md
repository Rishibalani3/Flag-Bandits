# Play Store checklist: from today to a live closed beta

Written 2 January 2027. Google changes its rules often, so open the linked page before each step.
**[CHECK]** = I could not confirm it. This is not legal or tax advice.

Related files: [forms](PLAY_FORMS_ANSWERS.md) · [privacy policy](PRIVACY_POLICY_DRAFT.md) ·
[signing key](SIGNING_KEY_GUIDE.md) · [beta plan](CLOSED_BETA_PLAN.md) · [analytics](ANALYTICS_PLAN.md) ·
[automatic test builds](AUTO_BUILD_GUIDE.md)

## Words

| Word | Meaning |
|---|---|
| Play Console | Google's website where you publish apps |
| AAB | Android App Bundle, the file you upload. Google makes the APKs from it |
| Upload key | Your key. It proves an upload is from you |
| App signing key | The key Google signs the installed app with |
| Internal test | Quick test, up to 100 people. Does **not** count for the 14 days |
| Closed test | Invited testers. This one counts |
| Production access | Permission to publish for everyone (after the beta) |

## 1. Decide these first

These are hard or impossible to change later.

| # | Decision | My suggestion |
|---|---|---|
| 1 | Who owns the Play account: you, or a business with Akshay? Write it down, with how money is shared | Decide before step A1 |
| 2 | Personal or organisation account (section 2). Rishi wants one account for Rishi and Akshay together, later | Personal, if you have no registered business |
| 3 | Game name and package name. Today: "Flag Bandits", `com.flagbandits.game`. The package name can never change after the first upload **[CHECK]** | Search Play Store and the trademark register for the name yourself first |
| 4 | Developer name and contact email shown in the store | A new email used only for the game |
| 5 | Are you OK with your legal name and country being public? | See section 2 |

## 2. Personal or organisation account

| | Personal | Organisation |
|---|---|---|
| Test before publishing | [12 testers for 14 days](https://support.google.com/googleplay/android-developer/answer/14151465), for accounts made after 13 November 2023 | The rule's page names only personal accounts **[CHECK]** |
| You need | Legal name and address, government ID and a card in your name, an Android phone | Also a [D-U-N-S number](https://support.google.com/googleplay/android-developer/answer/13628312) (free, up to 30 days), organisation name, address, phone and website |
| Fee | [US$25 once](https://support.google.com/googleplay/android-developer/answer/6112435) | Same |
| [Shown to the public](https://support.google.com/googleplay/android-developer/answer/13628312) | Legal name, country, developer email. **Full address if you earn money on Play** | Organisation details **[CHECK]** |
| Identity check | [Government ID and card](https://support.google.com/googleplay/android-developer/answer/6112435); which Indian ID is accepted **[CHECK]** | D-U-N-S based **[CHECK]** what else |
| Change later | The [page](https://support.google.com/googleplay/android-developer/answer/10840893) says you can change type, not how | Going back to personal needs a new account **[CHECK]** |

**Suggestion:** a personal account now. It is the fastest way to the beta. Look at this again **before** you add a shop
or ads, because of the public address. Ask an accountant whether a sole proprietorship can get a D-U-N-S number **[CHECK]**.

You must be [18 or older](https://support.google.com/googleplay/android-developer/answer/6112435). Prepaid cards are not accepted.

### Moving the game to another account later

It is [possible](https://support.google.com/googleplay/android-developer/answer/6230247):

- Both accounts must be active. The new one pays its own US$25.
- You need the transaction ID of the new account's registration fee.
- Users, statistics, ratings, comments and the store page move. **Test groups do not**: testers may have to join again.
- Google support answers within two business days after the new owner approves.
- The app signing key is held by Google, so you do not hand it over yourself **[CHECK]**. The new owner can reset the upload key.
- Never move during the 14-day test. Whether a move affects production access is not stated **[CHECK]**.

## 3. What is already fine

Checked in the APK built from `9b3ff9d` on 2 January 2027.

| Rule | Result |
|---|---|
| Must [target Android 16 (API 36)](https://support.google.com/googleplay/android-developer/answer/11926878) | Yes |
| Must [support 16 KB memory pages](https://developer.android.com/guide/practices/page-sizes) (updates blocked from 1 February 2027 without it) | Yes, all 7 native libraries |
| 64-bit code | Yes (`arm64-v8a` only) |
| Size limit (500 MB download) | About 44 MB |
| Permissions | Only internet and network state |

Two things to watch:

- **Only 64-bit.** Some cheap phones run 32-bit Android and cannot install the game. If a tester cannot install it,
  a builder adds the `ARMv7` architecture.
- Google has announced [API 37 for August 2027](https://developer.android.com/blog/posts/google-play-adaptive-quality-standards) (exact day **[CHECK]**).

## 4. Steps, in order

**Who:** R = only you (your identity, money, phone or signature) · B = a builder session (Claude or another AI) ·
A = Akshay · T = testers.

### A. Account (start early)

| # | Step | Who |
|---|---|---|
| A1 | Make a new Google account for the game. Turn on 2-Step Verification | R |
| A2 | Sign up at [play.google.com/console/signup](https://play.google.com/console/signup). Choose the type. Pay US$25 | R |
| A3 | Finish the identity check (Google may ask for an ID and a card in your legal name) | R |
| A4 | Install the **Play Console app** on your Android phone and confirm the device (personal accounts must) | R |
| A5 | Verify contact email and phone with the codes Google sends | R |

### B. Fix these in the game before the first upload

| # | Item | Why | Who |
|---|---|---|---|
| B1 | Own app icon | No Android icon is set, so the game shows Unity's default icon | R/A art, B |
| B2 | "Privacy policy" button in the game | Google wants the [policy link inside the app](https://support.google.com/googleplay/android-developer/answer/10144311) too. There is none today | B |
| B3 | Player names: generated only, **or** filter + report + block | Other players see typed names. That may count as [user content](https://support.google.com/googleplay/android-developer/answer/9876937) **[CHECK]**. See [forms, section 7](PLAY_FORMS_ANSWERS.md) | **Decided 2027-01-02: typed names**, so filter, report and block are needed. B |
| B4 | Show the real version in the menu | It always says `v0.1`, so testers cannot report their build | B |
| B5 | Switch off Unity's statistics setting and check what the phone contacts | [Forms, section 5](PLAY_FORMS_ANSWERS.md) | B, R |
| B6 | Decide about encrypting game traffic | [Forms, section 6](PLAY_FORMS_ANSWERS.md) | R decides, B |
| B7 | Keep coins, ads and money shop switched off | Decided: no shop or ads in the beta. All three are off today | B checks |
| B8 | Basic analytics (can also come in an update during the test) | [Analytics plan](ANALYTICS_PLAN.md) | R decides, B |

### C. Prepare

| # | Step | Who |
|---|---|---|
| C1 | Fill the gaps in the [privacy policy](PRIVACY_POLICY_DRAFT.md). Have a lawyer check it. Put it on a public web page (for example Google Sites). Not a PDF | R |
| C2 | Make the upload key and the first signed AAB: [signing key guide](SIGNING_KEY_GUIDE.md) | **R only** |
| C3 | Store icon, feature graphic, screenshots (section 5) | R/A, B can crop and write |
| C4 | Feedback form and tester list, 25 to 30 people: [beta plan](CLOSED_BETA_PLAN.md) | R |

### D. Create the app and test it yourself

| # | Step | Who |
|---|---|---|
| D1 | Play Console → Create app: name, language, **Game**, **Free** (free cannot become paid later **[CHECK]**) | R |
| D2 | At the first release, accept [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756) and let Google create the app signing key | R |
| D3 | [Internal test](https://support.google.com/googleplay/android-developer/answer/9845334): upload the AAB, add yourself and Akshay, install from Play, play one online match. The first link can take hours (up to 48) | R, A |

Internal test builds need no data safety form, so you can do D3 before section E.
A phone with an APK you shared by hand must uninstall it once before the Play version installs.

### E. Forms and store page

| # | Step | Who |
|---|---|---|
| E1 | App content: privacy policy, ads, app access, target audience, content rating, data safety, advertising ID and the other questions. Use the [proposed answers](PLAY_FORMS_ANSWERS.md) | R (answers are your legal statement) |
| E2 | Main store listing: texts and pictures (section 5) | R |

### F. Closed test

| # | Step | Who |
|---|---|---|
| F1 | Testing → Closed testing: choose countries (India, plus where testers live), add your Google Group, add a feedback email or form link | R |
| F2 | Release the AAB to that track and send it for review | R |
| F3 | When the app status is **Published**, send testers the opt-in link | R |
| F4 | At least 12 testers opt in **and stay for 14 days in a row**. Invite 25 so dropouts do not hurt | T, R |

**The closed beta is live at F3.**

### G. After 14 days

Apply for production access in Play Console. Google [asks](https://support.google.com/googleplay/android-developer/answer/14151465)
how you found testers, how they used the game, what feedback you got and how you collected it, who the game is for,
expected installs, and what you changed. So **keep notes during the test**. The review usually takes 7 days or less.

## 5. Store texts and pictures

Limits: [name 30 characters, short description 80, full description 4,000](https://support.google.com/googleplay/android-developer/answer/9859152).
Do not write "free", "best", "#1", "new" or "play now", and avoid ALL CAPS and emojis
([metadata rules](https://support.google.com/googleplay/android-developer/answer/9898842)).

**App name:** `Flag Bandits`

**Short description** (61 characters):

```text
Capture the flag shooter. Short matches with friends or bots.
```

**Full description** (draft; check it against the build you upload):

```text
Flag Bandits is a capture the flag shooter with short matches.

Two teams, two bases, two flags. Steal the enemy flag and bring it home.
A normal Quick Play match ends at 3 captures or after 6 minutes.

- Play online with friends in a private room with a 5-letter code
- Or press Play for a quick match. Bots fill empty places and are marked as bots
- Pistol, rifle, shotgun, grenades and melee
- A mortar on the clock tower in the middle of the town
- Ladders, rooftops and doors you can lock
- Move and resize the touch controls

You need an internet connection. For players aged 13 and older.
This is an early test version.
```

| Picture | [Rule](https://support.google.com/googleplay/android-developer/answer/9866151) |
|---|---|
| App icon | 512 × 512 PNG, at most 1 MB |
| Feature graphic | 1024 × 500, JPEG or PNG without transparency |
| Phone screenshots | 2 to 8. Crop to 1920 × 1080 (wider phone shots may be refused **[CHECK]**) |
| Tablet screenshots, video | Optional |

The art is cartoon style. Google [may reject](https://support.google.com/googleplay/android-developer/answer/9867159) a
13+ game whose store pictures look made for young children. Show action, weapons and flags, not cute mascots.

## 6. Also know

- **APK files you send by hand:** Google is adding [developer verification](https://developer.android.com/developer-verification)
  for apps installed outside Play: Brazil, Indonesia, Singapore and Thailand from 30 September 2026, the rest of the
  world in 2027. No India date yet **[CHECK]**. A Play account lets you register the package name.
- **Money:** the beta needs no payments profile for selling and no BillDesk check. Do those before a shop.
- **Updates during the test:** upload a new AAB with a higher version code. I found no rule that this restarts the 14 days **[CHECK]**.
