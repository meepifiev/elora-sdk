using System;

namespace Elora.SDK
{
    public interface ITime : IModule
    {
        float Scale { get; set; }
        DateTimeOffset Now { get; }
        bool IsServerTime { get; }
    }
}
