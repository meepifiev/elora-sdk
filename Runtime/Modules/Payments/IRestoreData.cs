using System;
using System.Collections.Generic;

namespace Elora.SDK
{
    public interface IRestoreData
    {
        IReadOnlyList<string> AllPurchases { get; }
        IReadOnlyList<string> PendingProducts { get; }
        void RestoreProduct(string productId, Action onProductRestore);
    }
}
