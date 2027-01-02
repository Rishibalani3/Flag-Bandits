using System;
using System.Collections.Generic;

namespace FlagBandits.Economy
{
    /// <summary>Which quests are handed out and how a match moves them on (SHOP_ECONOMY.md section 5.3).</summary>
    public static class QuestRules
    {
        /// <summary>
        /// Adds the quests of the days since the last hand-out, so a missed day costs nothing. The first of a
        /// day is the easy one, unless it is still open. The list never holds a quest twice.
        /// </summary>
        /// <param name="days">Days since the last hand-out. 1 for a new player.</param>
        /// <param name="random">Returns 0 up to, not including, its argument.</param>
        /// <param name="serial">Grows with every quest, so each one has its own claim id.</param>
        public static void HandOut(List<QuestState> open, int days, EconomySettings settings, Func<int, int> random, ref int serial)
        {
            int perDay = Math.Max(1, settings.newQuestsPerDay);
            int wanted = Math.Min(days, settings.maxOpenQuests) * perDay;
            var choices = new List<QuestDefinition>();

            for (int i = 0; i < wanted && open.Count < settings.maxOpenQuests; i++)
            {
                choices.Clear();
                foreach (QuestDefinition quest in settings.quests)
                {
                    if (!open.Exists(q => q.id == quest.id)) choices.Add(quest);
                }
                if (choices.Count == 0) return;

                QuestDefinition pick = i % perDay == 0 ? choices.Find(q => q.id == settings.firstQuestId) : null;
                if (pick == null) pick = choices[random(choices.Count)];
                serial++;
                open.Add(new QuestState { id = pick.id, claimId = $"{pick.id}#{serial}" });
            }
        }

        public static QuestDefinition Find(EconomySettings settings, string id)
        {
            foreach (QuestDefinition quest in settings.quests)
            {
                if (quest.id == id) return quest;
            }
            return null;
        }

        public static void Advance(List<QuestState> open, MatchReport report, EconomySettings settings)
        {
            foreach (QuestState state in open)
            {
                QuestDefinition quest = Find(settings, state.id);
                if (quest == null) continue;
                state.progress = Math.Min(quest.goal, state.progress + Amount(quest.counter, report));
            }
        }

        private static int Amount(QuestCounter counter, MatchReport report)
        {
            switch (counter)
            {
                case QuestCounter.Matches: return 1;
                case QuestCounter.FlagsTaken: return report.FlagsTaken;
                case QuestCounter.Captures: return report.Captures;
                case QuestCounter.CarrierKills: return report.CarrierKills;
                case QuestCounter.Kills: return report.Kills;
                case QuestCounter.PrivateMatches: return report.IsPrivateRoom ? 1 : 0;
                default: return 0;
            }
        }
    }
}
