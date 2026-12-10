using System;

namespace Elora.SDK.Providers
{
    public interface IDataProvider : IProvider
    {
        int MaximumBytes { get; }
        int RecommendedBytes { get; }

        void Load(Action<DataLoadResult, string> onLoaded);
        void Save(string serialized, Action<bool> onSaved);
    }
}
