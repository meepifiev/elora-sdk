using System;

namespace Elora.SDK.Providers
{
    public interface IGameLabelProvider : IProvider
    {
        bool CanShow { get; }

        void ShowDialog(Action<bool> onResult);
    }
}
