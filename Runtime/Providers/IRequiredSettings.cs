using System.Collections.Generic;

namespace Elora.SDK.Providers
{
    public interface IRequiredSettings
    {
        IReadOnlyList<string> MissingSettings { get; }
    }
}
