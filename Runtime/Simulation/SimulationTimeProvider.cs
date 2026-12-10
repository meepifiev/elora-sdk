#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationTimeProvider : ITimeProvider
    {
        public SimulationTimeProvider(bool isServerTime)
        {
            IsServerTime = isServerTime;
        }

        public bool IsServerTime { get; }
        public DateTimeOffset Now => DateTimeOffset.Now;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }
    }
}
#endif
