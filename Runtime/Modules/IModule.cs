using System;

namespace Elora.SDK
{
    public interface IModule
    {
        ModuleState State { get; }
        bool IsSupported { get; }
        bool IsReady { get; }

        void WhenReady(Action onReady);
    }
}
