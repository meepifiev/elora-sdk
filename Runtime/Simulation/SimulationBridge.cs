#if UNITY_EDITOR
using System;

namespace Elora.SDK.Simulation
{
    public static class SimulationBridge
    {
        public static event Action<SimulationAdRequest> AdRequested;
        public static event Action<SimulationPurchaseRequest> PurchaseRequested;
        public static event Action PlatformChanged;

        public static SimulationPlatformProvider ActivePlatform { get; private set; }
        public static SimulationSettings ActiveSettings => ActivePlatform?.Settings;

        public static bool HasAdPresenter => AdRequested != null;
        public static bool HasPurchasePresenter => PurchaseRequested != null;

        internal static void RequestAd(SimulationAdRequest request)
        {
            AdRequested?.Invoke(request);
        }

        internal static void RequestPurchase(SimulationPurchaseRequest request)
        {
            PurchaseRequested?.Invoke(request);
        }

        internal static void RegisterPlatform(SimulationPlatformProvider platform)
        {
            ActivePlatform = platform;
            PlatformChanged?.Invoke();
        }

        internal static void UnregisterPlatform(SimulationPlatformProvider platform)
        {
            if (ActivePlatform != platform)
            {
                return;
            }

            ActivePlatform = null;
            PlatformChanged?.Invoke();
        }
    }
}
#endif
