using System;
using System.Collections.Generic;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Y8, PlatformId.Lagged, PlatformId.Msn, PlatformId.Facebook, PlatformId.Playgama, PlatformId.EloraGames)]
    public class PortalLeaderboardsProvider : BridgeProviderBase, ILeaderboardsProvider
    {
        public bool SupportsLoad { get; private set; }

        public void Initialize(Action<ProviderState> onInitialized)
        {
            bool supported = true;

            InitializeWith("leaderboards", "initialize", state => onInitialized(state == ProviderState.Ready && supported == false ? ProviderState.Unsupported : state), response =>
            {
                supported = response.GetBool("supported", true);
                SupportsLoad = response.GetBool("load");
            });
        }

        public void SetScore(string platformLeaderboardId, long score, Action<bool> onResult)
        {
            Call("leaderboards", "setScore", new BridgePayload().Set("id", platformLeaderboardId).Set("score", score), response => onResult(response.IsSuccess));
        }

        public void GetPlayerEntry(string platformLeaderboardId, Action<LeaderboardEntry?> onResult)
        {
            Call("leaderboards", "playerEntry", new BridgePayload().Set("id", platformLeaderboardId), response =>
            {
                if (response.IsSuccess == false || response.GetBool("found") == false)
                {
                    onResult(null);
                    return;
                }

                onResult(ToEntry(response.Values));
            });
        }

        public void Load(string platformLeaderboardId, int topCount, int aroundCount, Action<LeaderboardPage> onResult)
        {
            Call("leaderboards", "load", new BridgePayload().Set("id", platformLeaderboardId), response =>
            {
                List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
                LeaderboardEntry? current = null;

                foreach (object item in response.GetList("entries"))
                {
                    LeaderboardEntry entry = ToEntry(AsObject(item));
                    entries.Add(entry);

                    if (entry.IsCurrentPlayer)
                    {
                        current = entry;
                    }
                }

                onResult(new LeaderboardPage(entries, current));
            });
        }

        private LeaderboardEntry ToEntry(Dictionary<string, object> values)
        {
            return new LeaderboardEntry((int)GetLong(values, "rank"), GetLong(values, "score"), GetString(values, "name"), GetString(values, "avatar"), GetBool(values, "isCurrentPlayer"));
        }
    }
}
