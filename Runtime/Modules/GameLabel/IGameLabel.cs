using System;

namespace Elora.SDK
{
    public interface IGameLabel : IModule
    {
        bool CanShow { get; }

        void ShowDialog(Action<bool> onResult);
    }
}
