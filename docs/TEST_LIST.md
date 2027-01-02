# Test list - combined version of 2027-01-02

Everything is in the branch `phase10/maps-weapons-shop-online` (the same as the local `phase10/test-all`, plus Akshay's GitHub build and two privacy settings).
Write down what feels wrong in a few words, for example "3: sprint button too small".

**Before you start:** every phone needs the **same new APK**. Old APKs can't play with it.
The APK: `C:\UnityBuilds\APKs\FlagBandits_2027-01-02_1923_2cd106b.apk`. Connect the phone by USB and run this, then tap the file in the phone's
Downloads folder:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" push "C:\UnityBuilds\APKs\FlagBandits_2027-01-02_1923_2cd106b.apk" /sdcard/Download/
```

## A. PC, in Unity (about 20 minutes)

Open `Assets/_Project/Scenes/Lobby.unity` and press Play. The game asks for your birth month and year once.

| # | Do this | It should |
|---|---|---|
| 1 | PLAY (Quick Play on Ruined Town) | Start a match against a bot |
| 2 | Hold Shift while running | Zoom the view out a little, with dust at your feet |
| 3 | Pick up the rifle **and** the shotgun, switch with keys 1 to 4 | Keep both. Running is slower with a big gun in hand, full speed with pistol or knife |
| 4 | Take the flag, then hold **G** for half a second | Drop the flag. You can take it back after 1.5 s |
| 5 | Carry the flag with the rifle or shotgun in hand | Work, but slower |
| 6 | Throw two grenades at a bot | Kill it if both land close (within about 1 m) |
| 7 | Private Room → Create → map **Desert Rally** → Ready → Start | Load the desert map |
| 8 | Drive a buggy with **E** and wait near a bot of your team | A bot gets in as gunner |
| 9 | Look at the bars while you drive and when you shoot an enemy buggy | Show the health of the buggy |
| 10 | Shoot at an enemy driver, then at the car | Hurt whoever you aim at |
| 11 | Climb the Skull and use the mortar | Work like on Ruined Town, with more range |
| 12 | Drive over the coloured pads and press **G** | Use rockets (gunner), mines or oil (driver) |
| 13 | Stand on a worm hole when it shakes | Throw you into the air |
| 14 | Private Room → **Sky Islands**. There are no bots yet | Load the islands |
| 15 | Jump, then hold **Space** | Fly, but not over a whole island. The tank is full again after half a second |
| 16 | Fly through rings and updrafts, land on a whale, cross the crumbling bridge | Push you, lift you, carry you, fall behind you |
| 17 | Fall off an island | Kill you ("The Void") |

**Shop:** tick `Flag Bandits > Testing > Show Coins In Editor`, press Play in the Lobby, then click
`Flag Bandits > Testing > Add 1,000 Test Coins`. Open the shop, buy and wear a hat, open the quests. Untick it afterwards.

## B. Phone, with the new APK (about 15 minutes)

| # | Do this | It should |
|---|---|---|
| 18 | Sprint with the stick at its edge | Be easy to notice now |
| 19 | Settings → Controls → Sprint → **Sprint button**, play again | Show a button above the stick. Tell me which way you like more |
| 20 | Carry the flag and hold the **DROP** button (where the grenade was) | Drop the flag |
| 21 | Open the layout editor, also while carrying the flag | Show the right buttons and save |
| 22 | Private Room → Sky Islands: fly with the stick at its edge, then by holding Jump | Both work. Tell me which one you like |
| 23 | Private Room → Desert Rally with bots | Run smoothly |
| 24 | Compare the ping on Wi-Fi and on mobile data | Tell me both numbers |

## C. Two people (two phones, or phone and PC)

| # | Do this | It should |
|---|---|---|
| 25 | One plays Quick Play, the other presses PLAY a minute later | Join the same match in place of a bot |
| 26 | One leaves in the middle | A bot comes back |
| 27 | Ride one buggy together: one drives, one shoots | Work for both |
| 28 | Drop the flag next to your teammate | They can take it at once |
