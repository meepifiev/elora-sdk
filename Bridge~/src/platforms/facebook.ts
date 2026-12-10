import { AdOutcome, PortalFeatures, PortalPlatform, PortalPlayer, PortalProduct, PortalPurchase } from "../core/portal";
import { loadGlobal } from "../core/script";

interface FacebookAd {
  loadAsync(): Promise<unknown>;
  showAsync(): Promise<unknown>;
}

interface FacebookPurchase {
  productID: string;
  purchaseToken: string;
}

interface FacebookSdk {
  initializeAsync(): Promise<unknown>;
  setLoadingProgress(value: number): void;
  startGameAsync(): Promise<unknown>;
  getLocale(): string | null;
  getPlatform(): string | null;
  getSupportedAPIs(): string[];
  onPause(callback: () => void): void;
  player: {
    getID(): string | null;
    getName(): string | null;
    getPhoto(): string | null;
    getDataAsync(keys: string[]): Promise<Record<string, unknown>>;
    setDataAsync(data: Record<string, unknown>): Promise<unknown>;
  };
  tournament: { postScoreAsync(score: number): Promise<unknown> };
  loadBannerAdAsync(placementId: string): Promise<unknown>;
  hideBannerAdAsync(): Promise<unknown>;
  getInterstitialAdAsync(placementId: string): Promise<FacebookAd>;
  getRewardedVideoAsync(placementId: string): Promise<FacebookAd>;
  payments: {
    onReady(callback: () => void): void;
    getCatalogAsync(): Promise<Array<{ productID: string; price: string; priceCurrencyCode: string; priceAmount?: number }>>;
    getPurchasesAsync(): Promise<FacebookPurchase[]>;
    purchaseAsync(options: { productID: string }): Promise<FacebookPurchase>;
    consumePurchaseAsync(token: string): Promise<unknown>;
  };
}

interface FacebookPage {
  FBInstant?: FacebookSdk;
  ELORASDK_PAGE?: { facebookReady?: Promise<unknown> };
}

const SdkUrl = "https://connect.facebook.net/en_US/fbinstant.8.0.js";
const PaymentsApi = "payments.purchaseAsync";
const ClosedEarlyCode = "USER_INPUT";

export class FacebookPlatform extends PortalPlatform {
  public readonly name = "facebook";

  private sdk!: FacebookSdk;
  private paymentsReady = false;
  private gameStarted = false;

  protected async start(): Promise<void> {
    const page = window as unknown as FacebookPage;
    this.sdk = await loadGlobal(SdkUrl, () => page.FBInstant);
    await (page.ELORASDK_PAGE?.facebookReady ?? this.sdk.initializeAsync());
    this.sdk.onPause(() => this.notifyPause(true));

    if (this.sdk.getSupportedAPIs().includes(PaymentsApi)) {
      this.sdk.payments.onReady(() => { this.paymentsReady = true; });
    }
  }

  protected features(): PortalFeatures {
    return {
      interstitial: this.setting("interstitialPlacementId").length > 0,
      rewarded: this.setting("rewardedPlacementId").length > 0,
      banner: this.setting("bannerPlacementId").length > 0,
      mute: false,
    };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.show(this.sdk.getInterstitialAdAsync(this.setting("interstitialPlacementId")), "shown");
  }

  protected showRewarded(): Promise<AdOutcome> {
    return this.show(this.sdk.getRewardedVideoAsync(this.setting("rewardedPlacementId")), "rewarded");
  }

  protected showBanner(): Promise<boolean> {
    return this.sdk.loadBannerAdAsync(this.setting("bannerPlacementId")).then(() => true, () => false);
  }

  protected hideBanner(): Promise<unknown> {
    return this.sdk.hideBannerAdAsync().catch(() => undefined);
  }

  protected loadData(): Promise<string> {
    return this.sdk.player.getDataAsync([this.saveKey()]).then((data) => {
      const value = data[this.saveKey()];
      return typeof value === "string" ? value : "";
    });
  }

  protected saveData(data: string): Promise<unknown> {
    return this.sdk.player.setDataAsync({ [this.saveKey()]: data });
  }

  protected player(): PortalPlayer {
    const id = this.sdk.player.getID() ?? "";
    return { authorized: id.length > 0, id, name: this.sdk.player.getName() ?? "", avatar: this.sdk.player.getPhoto() ?? "" };
  }

  protected setScore(_id: string, score: number): Promise<unknown> {
    return this.sdk.tournament.postScoreAsync(score);
  }

  protected products(): Promise<PortalProduct[]> {
    if (this.paymentsReady === false) {
      return Promise.resolve([]);
    }

    return this.sdk.payments.getCatalogAsync().then((catalog) => catalog.map((product) => ({
      id: product.productID,
      price: Number(product.priceAmount ?? 0),
      currency: product.priceCurrencyCode,
      formatted: product.price,
    })), () => []);
  }

  protected purchases(): Promise<PortalPurchase[]> {
    return this.paymentsReady ? this.sdk.payments.getPurchasesAsync().then((purchases) => purchases.map(this.owned), () => []) : Promise.resolve([]);
  }

  protected purchase(id: string): Promise<PortalPurchase> {
    return this.paymentsReady ? this.sdk.payments.purchaseAsync({ productID: id }).then(this.owned) : Promise.reject(this.unavailable("Purchases"));
  }

  protected consume(token: string): Promise<unknown> {
    return this.sdk.payments.consumePurchaseAsync(token);
  }

  protected gameReady(): Promise<unknown> | void {
    if (this.gameStarted) {
      return undefined;
    }

    this.gameStarted = true;
    this.sdk.setLoadingProgress(100);
    return this.sdk.startGameAsync();
  }

  protected language(): string {
    return this.sdk.getLocale() ?? super.language();
  }

  protected deviceType(): string {
    const platform = this.sdk.getPlatform();
    return platform === "WEB" ? "desktop" : platform === null ? super.deviceType() : "mobile";
  }

  private show(request: Promise<FacebookAd>, finished: AdOutcome): Promise<AdOutcome> {
    return request
      .then((ad) => ad.loadAsync().then(() => ad))
      .then((ad) => ad.showAsync().then(() => finished, (error: { code?: string }) => (finished === "rewarded" && error?.code === ClosedEarlyCode ? "closed" : "notShown") as AdOutcome), () => "notShown" as AdOutcome);
  }

  private owned(purchase: FacebookPurchase): PortalPurchase {
    return { productId: purchase.productID, token: purchase.purchaseToken };
  }
}
