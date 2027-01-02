# Closed beta plan

**The question of this beta:** is the game fun, and does it work? Not "will it earn?".
With so few people, "how many come back" proves little: a 30% result could really be 17% to 43%
([research, section 9](../design/MONETIZATION_RESEARCH.md)).

## 1. Who and how many

- Invite **25 to 30** people. Google needs [12 who stay opted in for 14 days in a row](https://support.google.com/googleplay/android-developer/answer/14151465).
  More than 50 is not needed.
- **13 or older.** Anyone under 18 asks a parent first.
- Mix them: cheap and good phones, Wi-Fi and mobile data, shooter players and people who do not play shooters.

**Where to find them** (you and Akshay):

1. Friends, classmates, colleagues and family.
2. Friends of those friends: ask each person to bring one.
3. Groups you already belong to (WhatsApp, Discord, college or hobby groups). Ask the group owner first.

Avoid paid "we give you 12 testers" services. They tell you nothing about the game, and Google can ask for more
testing when testers barely use the app.

## 2. Invite

1. Make a Google Group for testers. Add the group in Play Console (closed test).
2. Each tester sends you the email of the Google account used in **their** Play Store. Add it to the group. Keep this
   list private.
3. Send the opt-in link.

Message you can copy:

```text
I am testing my mobile game before release and need a few testers for 2 weeks.
It is a short-match capture the flag shooter for Android. Age 13+ (under 18: ask a parent).
You would: install it from Play, play a few matches on 3 or more days, and answer a short form.
Please stay in the test for the full 14 days, even if you play less in the second week.
Interested? Send me the email of your Play Store account.
```

## 3. What testers do

1. Join the group, open the link, tap **Become a tester**.
2. Install the game from Google Play.
3. Play at least **3 matches on 3 different days**.
4. Join at least one play night.
5. **Do not leave the test** for 14 days.
6. Report problems (section 5). Answer the form on day 7 and day 14.

## 4. Two weeks

Few players means you rarely meet by chance. Fix two **play nights** a week (for example Wednesday and Saturday,
8 to 9 pm) and share a room code in the group.

| Day | You do |
|---|---|
| Before | Internal test works; forms accepted; feedback form ready |
| 0 | Send the link |
| 1–2 | Check who opted in and installed. Remind the rest |
| First play night | Play with them. Watch without explaining: what confuses people? |
| 7 | Send the form. Fix the worst problems, upload an update |
| 14 | Send the form again. Write down what you changed |
| After | Apply for production access, using your notes |

## 5. How problems are reported

One Google Form, linked in the group and in Play Console:

- Phone model and Android version
- Game version (phone Settings → Apps → Flag Bandits)
- Wi-Fi or mobile data
- What happened, and what you expected
- Can you make it happen again? (always / sometimes / once)
- Screenshot or video (optional)

Testers can also send private feedback through Google Play. Keep one list and sort it:
**1** crash or cannot play → **2** rule broken (flag, score, damage) → **3** annoying → **4** idea.
Fix 1 and 2 during the beta.

## 6. Questions for testers

No names are needed in the form. Ask the age group (13–17 or 18+) and the phone model.

1. How would you feel if you could no longer play this game? (very disappointed / a bit / not at all)
2. Last time you played, how many matches did you play in one go? (1 / 2 / 3–4 / 5 or more)
3. Why did you stop that time?
4. What confused you in your first match?
5. How are the touch controls? (1 to 5) What would you change?
6. Did you see lag or freezing? (never / sometimes / often)
7. Did the game close or get stuck? What were you doing?
8. How was the wait for a match? (fast / fine / too long)
9. Would you ask a friend to play it? Why or why not?
10. What is the one thing we should fix first?

## 7. Numbers to pass before the soft launch

From [research, section 9](../design/MONETIZATION_RESEARCH.md).

### Beta gate: all five

| Gate | How to measure |
|---|---|
| At least 12 testers stay 14 days | Play Console |
| Crashes below **1.09%** of daily users | Play Console → Android vitals, plus tester reports |
| A typical tester chooses to play **3 or more matches in a sitting** | Question 2, or analytics |
| Most testers would be disappointed if the game vanished | Question 1: more than half say "very" or "a bit" (my reading of "most") |
| Photon peak players and traffic measured | Photon dashboard after a play night. Write both down |

Android vitals [shows data only when there is enough of it](https://developer.android.com/topic/performance/vitals),
so with 25 testers it may be empty. Also, one crash among 25 daily players is 4%. In practice: **no crash that can be
repeated**.

### Soft launch numbers (not measurable in the beta)

Needs at least 1,000 installs for next-day return, about 3,000 for 30-day return.

| Number | Stop and rethink | Fix, then retest | Continue |
|---|---|---|---|
| Come back next day (D1) | below 18% | 18% to 28% | above 28% |
| Come back after 7 days (D7) | below 3% | 3% to 6% | above 6% |
| Come back after 30 days (D30) | below 0.5% | 0.5% to 1.5% | above 1.5% |
| Wait for a match | over 30 s | 10 to 30 s | under 10 s |
| Crash rate | above 1.09% | 0.5% to 1.09% | below 0.5% |

Payer and ad numbers come later, with the shop.
