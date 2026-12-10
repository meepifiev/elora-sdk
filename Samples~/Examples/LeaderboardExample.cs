using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class LeaderboardExample : MonoBehaviour
    {
        private const string LevelsLeaderboard = "levels";
        private const int TopCount = 10;
        private const int AroundCount = 3;

        public void OnLevelCompleted(int level)
        {
            EloraSDK.Leaderboards.SetScore(LevelsLeaderboard, level);
        }

        public void OnLeaderboardOpened()
        {
            if (EloraSDK.Leaderboards.CanLoad == false)
            {
                return;
            }

            EloraSDK.Leaderboards.Load(LevelsLeaderboard, TopCount, AroundCount, ShowPage);
        }

        private void ShowPage(LeaderboardPage page)
        {
            foreach (LeaderboardEntry entry in page.Entries)
            {
                Debug.Log(entry.Rank + ". " + entry.PlayerName + ": " + entry.Score + (entry.IsCurrentPlayer ? " (you)" : ""));
            }
        }
    }
}
