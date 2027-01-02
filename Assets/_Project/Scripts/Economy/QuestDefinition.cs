using System;

namespace FlagBandits.Economy
{
    public enum QuestCounter
    {
        Matches = 0,
        FlagsTaken = 1,
        Captures = 2,
        CarrierKills = 3,
        Kills = 4,
        PrivateMatches = 5
    }

    /// <summary>One possible daily quest. The id is saved, so never rename or reuse it.</summary>
    [Serializable]
    public class QuestDefinition
    {
        public string id;
        public string text;
        public int goal;
        public QuestCounter counter;

        public QuestDefinition(string id, string text, int goal, QuestCounter counter)
        {
            this.id = id;
            this.text = text;
            this.goal = goal;
            this.counter = counter;
        }
    }
}
