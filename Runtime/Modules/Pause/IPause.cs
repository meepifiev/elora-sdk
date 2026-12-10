using System;
using System.Collections.Generic;

namespace Elora.SDK
{
    public interface IPause : IModule
    {
        bool IsPaused { get; }
        IReadOnlyCollection<string> Sources { get; }

        event Action<bool> Changed;

        void ShowContinuePrompt(Action onContinue = null);
    }
}
