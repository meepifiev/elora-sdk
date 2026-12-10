using System.Collections.Generic;

namespace Elora.SDK
{
    public readonly struct LeaderboardPage
    {
        public LeaderboardPage(IReadOnlyList<LeaderboardEntry> entries, LeaderboardEntry? currentPlayer)
        {
            Entries = entries;
            CurrentPlayer = currentPlayer;
        }

        public IReadOnlyList<LeaderboardEntry> Entries { get; }
        public LeaderboardEntry? CurrentPlayer { get; }
    }
}
