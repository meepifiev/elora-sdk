using System;

namespace Elora.SDK.Providers
{
    public interface IProvider
    {
        void Initialize(Action<ProviderState> onInitialized);
    }
}
