using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class Shop : MonoBehaviour
    {
        private const string CoinsProduct = "coins_1000";
        private const string RemoveAdsProduct = "remove_ads";
        private const string CoinsKey = "Coins";

        private void Start()
        {
            EloraSDK.WhenReady(OnReady);
        }

        public void OnBuyCoinsClicked()
        {
            EloraSDK.Payments.Purchase(
                productId: CoinsProduct,
                onSuccess: () => GiveProduct(CoinsProduct),
                onError: () => Debug.Log("Coins were not bought"));
        }

        public void OnRemoveAdsClicked()
        {
            EloraSDK.Payments.Purchase(
                productId: RemoveAdsProduct,
                onSuccess: () => GiveProduct(RemoveAdsProduct),
                onError: () => Debug.Log("Remove ads was not bought"));
        }

        public bool AreAdsRemoved()
        {
            return EloraSDK.Payments.IsAlreadyPurchased(RemoveAdsProduct);
        }

        public string CoinsPriceText()
        {
            ProductData product = EloraSDK.Payments.GetProductData(CoinsProduct);
            return product.IsValid ? product.Formatted : "";
        }

        private void OnReady()
        {
            if (EloraSDK.Payments.IsSupported == false)
            {
                gameObject.SetActive(false);
                return;
            }

            EloraSDK.Payments.RestorePurchases(OnRestoreData);
        }

        private void OnRestoreData(IRestoreData restoreData)
        {
            if (restoreData == null)
            {
                return;
            }

            foreach (string productId in restoreData.PendingProducts)
            {
                restoreData.RestoreProduct(productId, () => GiveProduct(productId));
            }
        }

        private void GiveProduct(string productId)
        {
            if (productId == CoinsProduct)
            {
                EloraSDK.Data.SetInt(CoinsKey, EloraSDK.Data.GetInt(CoinsKey) + 1000);
            }
        }
    }
}
