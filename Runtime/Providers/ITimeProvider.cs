using System;

namespace Elora.SDK.Providers
{
    public interface ITimeProvider : IProvider
    {
        bool IsServerTime { get; }
        DateTimeOffset Now { get; }
    }
}
