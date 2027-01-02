using UnityEngine;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Single centralized source for all user-facing UI strings (localization ready).
    /// Stored at Assets/_Project/Settings/UIStrings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "UIStrings", menuName = "Flag Bandits/UI Strings")]
    public class UIStrings : ScriptableObject
    {
        [Header("Brand")]
        public string gameTitle = "FLAG BANDITS";
        public string versionLabel = "v0.1";
        public string comingSoon = "Coming soon";
        public string loadingLabel = "Loading...";

        [Header("Main Menu & Flow Buttons")]
        public string playButton = "PLAY";
        public string privateRoomButton = "PRIVATE ROOM";
        public string createRoomButton = "CREATE ROOM";
        public string joinRoomButton = "JOIN ROOM";
        public string joinButton = "JOIN";
        public string readyButton = "READY";
        public string unreadyButton = "UNREADY";
        public string startButton = "START";
        public string leaveButton = "LEAVE";
        public string cancelButton = "CANCEL";
        public string playAgainButton = "PLAY AGAIN";
        public string menuButton = "MENU";
        public string settingsButton = "Settings";
        public string swapButton = "Swap";
        public string copyButton = "Copy";
        public string shareButton = "Share";
        public string exitButton = "EXIT";
        public string confirmButton = "CONFIRM";
        public string shopLocked = "Shop";
        public string passLocked = "Pass";
        public string profileLocked = "Profile";

        [Header("Teams")]
        public string teamBlueName = "BLUE";
        public string teamOrangeName = "RED";
        public string emptySlot = "(empty)";
        public string botBadge = "BOT";

        [Header("Matchmaking & Private Lobby")]
        public string findingPlayersFormat = "Finding players... {0}";
        public string roomCodePrefix = "Room code:";
        public string codeCopiedToast = "Code copied";
        public string enterCodePrompt = "Enter 5-letter room code";
        public string mapLabel = "Map";
        public string mapRuinedTown = "Ruined Town";
        public string timeLabel = "Time";
        public string minutesSuffix = " min";
        public string capturesLabel = "Captures";
        public string teamSizeLabel = "Team size";
        public string botsLabel = "Bots";
        public string totalBotsLabel = "Total bots";
        public string blueBotsLabel = "Blue bots";
        public string orangeBotsLabel = "Red bots";
        public string needThreePlayers = "Need at least 2 players to start";

        [Header("HUD & CTF")]
        public string flagAtBase = "At base";
        public string flagTaken = "Taken";
        public string flagDropped = "Dropped";
        public string carrierBanner = "YOU HAVE THE FLAG — GET HOME!";
        public string teamCapturedFormat = "{0} CAPTURED!";
        public string teamTookFlagFormat = "{0} TOOK THE FLAG!";
        public string flagDroppedBanner = "FLAG DROPPED!";
        public string flagReturnedBanner = "FLAG RETURNED!";
        public string baseRespawnLabel = "Base";
        public string nearMidFormat = "{0} — near mid";
        public string killedByFormat = "Killed by {0} ({1})";

        [Header("Results & Settings")]
        public string victoryTitle = "VICTORY";
        public string defeatTitle = "DEFEAT";
        public string drawTitle = "DRAW";
        public string mvpLabel = "MVP";
        public string doubleCoinsAd = "2x COINS (ad in menu)";
        public string coinsFormat = "+{0} coins";
        public string coinsFinishFormat = "{0} finish";
        public string coinsWinFormat = "{0} win";
        public string coinsDrawFormat = "{0} draw";
        public string coinsFlagsFormat = "{0} flags";
        public string coinsCapped = "daily limit";
        public string coinsJoinedTooLate = "Joined too late for coins";
        public string coinsWasAway = "No coins: you were away";
        public string coinsDailyCap = "Daily match coins reached";
        public string controlsTab = "Controls";
        public string audioTab = "Audio";
        public string graphicsTab = "Graphics";
        public string accountTab = "Account";

        [Header("Touch Hints")]
        public string fireHint = "Hold FIRE and drag\nto aim + shoot";
        public string sprintHint = "Push to the edge\nto sprint";

        [Header("Age Question")]
        public string ageQuestion = "When were you born?";
        public string monthPlaceholder = "Month";
        public string yearPlaceholder = "Year";
        public string continueButton = "CONTINUE";
        public string ageBlocked = "Sorry, you can't play Flag Bandits yet.";
        public string closeButton = "CLOSE";
        public string[] monthNames = new[]
        {
            "January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"
        };

        [Header("Loading Tips")]
        public string[] loadingTips = new[]
        {
            "Flag carriers are slow — escort them!",
            "A rifle or shotgun in hand slows a flag carrier down even more.",
            "Dropped flags return to base after 10 seconds.",
            "Lock side-lane doors to stall escaping flag carriers!",
            "Watch the 15m minimum range ring when aiming the Clock Tower mortar."
        };

        // Track desert-rally
        [Header("Buggy")]
        public string buggyHealthFormat = "{0} / {1}";
        public string gunHot = "GUN HOT";

        // ---- shop track ----
        [Header("Shop")]
        public string shopTitle = "SHOP";
        public string tabSpecial = "SPECIAL";
        public string tabHats = "HATS";
        public string tabWraps = "WRAPS";
        public string tabEffects = "EFFECTS";
        public string tabBadges = "BADGES";
        public string tabMine = "MINE";
        public string noneItem = "None";
        public string ownedLabel = "OWNED";
        public string equippedLabel = "EQUIPPED";
        public string giftLabel = "GIFT";
        public string moneyPriceUnknown = "…";
        public string equipButton = "EQUIP";
        public string removeButton = "REMOVE";
        public string moreCoinsFormat = "{0} more coins";
        public string buyQuestionFormat = "Buy {0} for {1} coins?";
        public string buyButton = "BUY";
        public string unlockedLabel = "UNLOCKED!";
        public string looksOnly = "Looks only. No bonus.";
        public string rarityCommonName = "COMMON";
        public string rarityRareName = "RARE";
        public string rarityEpicName = "EPIC";
        public string playEffectButton = "PLAY";
        public string giftFromWelcome = "Comes with the welcome gift";

        [Header("Quests, Gifts and Chest")]
        public string questsButton = "Quests";
        public string shopButtonLabel = "Shop";
        public string questsTitle = "QUESTS";
        public string claimButton = "CLAIM";
        public string noQuests = "New quests come tomorrow.";
        public string weeklyGiftTitle = "WEEKLY GIFT";
        public string weeklyGiftHint = "Play on 3 days this week";
        public string chestTitle = "BANDIT CHEST";
        public string chestProgressFormat = "{0} / {1}";
        public string openButton = "OPEN";
        public string oddsButton = "ODDS";
        public string oddsTitle = "CHEST ODDS";
        public string oddsCoinsFormat = "{0} coins: {1}%";
        public string oddsItemFormat = "A new common item: {0}%";
        public string oddsNoItemFormat = "You own them all? You get {0} coins instead.";
        public string niceButton = "NICE!";
        public string chestGaveCoinsFormat = "{0} coins!";
        public string chestGaveItemFormat = "New item: {0}";
        public string bonusCoinsFormat = "+{0} coins";
        public string coinsReceivedFormat = "+{0} coins";
        public string welcomeGiftTitle = "WELCOME GIFT";
        public string welcomeGiftFormat = "{0} coins + Rookie badge";
        public string openShopButton = "OPEN SHOP";
        public string laterButton = "LATER";

        /// <summary>Takes the real team. Returns the name this viewer sees: own team BLUE, enemy RED.</summary>
        public string GetTeamName(Team team)
        {
            switch (TeamView.ToDisplay(team))
            {
                case Team.TeamA: return teamBlueName;
                case Team.TeamB: return teamOrangeName;
                default: return string.Empty;
            }
        }

        public string GetFlagStateLabel(FlagState state)
        {
            switch (state)
            {
                case FlagState.AtBase: return flagAtBase;
                case FlagState.Carried: return flagTaken;
                case FlagState.Dropped: return flagDropped;
                default: return string.Empty;
            }
        }

        public string GetRandomTip()
        {
            if (loadingTips == null || loadingTips.Length == 0) return string.Empty;
            return loadingTips[Random.Range(0, loadingTips.Length)];
        }

        // Track "jetpack": how to fly (UI_DESIGN.md section 16.4)
        [Header("Jetpack Hints")]
        public string flyHintBoth = "Hold JUMP, or push\nto the edge to fly";
        public string flyHintJump = "Hold JUMP\nto fly";
        public string flyHintStick = "Tap JUMP, then push\nto the edge to fly";
        public string flyHintDesktop = "Hold SPACE in the air to fly";

        // Track "weapons": flag carrier, dropping the flag, sprint button
        [Header("Carrier & Sprint")]
        public string carrierSlowTag = "SLOW";
        public string carrierNoBigGuns = "CARRYING FLAG: NO BIG GUNS";
        public string dropFlagButton = "DROP";
        public string dropFlagPrompt = "Hold G to drop the flag";
        public string flagDroppedToast = "FLAG DROPPED";
        public string sprintButtonHint = "Drag up to the button\nto sprint";
        public string sprintSettingLabel = "Sprint";
        public string sprintSettingEdge = "Stick edge";
        public string sprintSettingButton = "Sprint button";

        // Track "join-match": joining a match that is already running
        [Header("Joining a Running Match")]
        public string joiningMatch = "Joining a running match...";
        public string joinedRunningMatch = "You joined a running match";
        public string joinedRoomFormat = "{0} joined";
        public string joinedOwnTeamFormat = "{0} joined your team";
        public string joinedEnemyTeamFormat = "{0} joined the enemy team";
        public string nextMatchTitle = "NEXT MATCH";

        [Header("Anti-Air Cannon")]
        public string cannonUse = "[E] USE CANNON";
        public string cannonUseLabel = "USE CANNON";
        public string cannonInUse = "CANNON IN USE";
        public string cannonCarrier = "DROP FLAG TO USE CANNON";
        public string cannonOperating = "[LMB] FIRE  |  [E] EXIT";
        public string cannonExitLabel = "EXIT";
    }
}
