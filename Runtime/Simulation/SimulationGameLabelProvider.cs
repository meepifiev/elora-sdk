#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationGameLabelProvider : IGameLabelProvider
    {
        private bool _requested;

        public bool CanShow => _requested == false;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }

        public void ShowDialog(Action<bool> onResult)
        {
            _requested = true;
            onResult(true);
        }
    }
}
#endif
