import { AdOutcome, Guest, PortalFeatures, PortalPlatform, PortalPlayer, PortalProduct, PortalPurchase } from "../core/portal";
import { loadGlobal } from "../core/script";

type MsnRecord = Record<string, unknown>;

interface MsnAd {
  instanceId: string;
  showAdsCompletedAsync: Promise<unknown>;
}

interface MsnSdk {
  getSignedInUserAsync(): Promise<MsnRecord>;
  signInAsync(): Promise<MsnRecord>;
  cloudSave: {
    saveDataAsync(params: { data: MsnRecord; gameId: string }): Promise<unknown>;
    getDataAsync(params: { gameId: string }): Promise<MsnRecord | null>;
  };
  submitGameResultsAsync(score: number): Promise<unknown>;
  showDisplayAdsAsync(placements: string[]): Promise<unknown>;
  hideDisplayAdsAsync(): Promise<unknown>;
  loadAdsAsync(options: { isRewardedAd: boolean; canBackfill: boolean }): Promise<MsnAd>;
  showAdsAsync(instanceId: string): Promise<MsnAd>;
  iap: {
    purchaseAsync(params: { productId: string }): Promise<{ code?: string; description?: string }>;
    consumeAsync(params: { productId: string }): Promise<{ code?: string; description?: string }>;
    getAllAddOnsAsync(params: { productId: string }): Promise<unknown>;
    getAllPurchasesAsync(params: { productId: string }): Promise<{ receipts?: MsnRecord[] }>;
  };
}

const SdkUrl = "https://assets.msn.com/staticsb/statics/latest/msstart-games-sdk/msstart-v1.0.0-rc.23.min.js";
const BannerPlacement = "bottom:320x50";

export class MsnPlatform extends PortalPlatform {
  public readonly name = "msn";

  private sdk!: MsnSdk;
  private user: PortalPlayer = Guest;
  private gameId = "";

  protected async start(): Promise<void> {
    this.gameId = this.required("gameId");
    this.sdk = await loadGlobal(SdkUrl, () => (window as unknown as { $msstart?: MsnSdk }).$msstart);
    this.applyUser(await this.sdk.getSignedInUserAsync().catch(() => null));
  }

  protected features(): PortalFeatures {
    return { interstitial: true, rewarded: true, banner: true, mute: false };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.show(false).then((ad) => ad.showAdsCompletedAsync.then(() => "shown" as AdOutcome, () => "shown" as AdOutcome), () => "notShown" as AdOutcome);
  }

  protected showRewarded(): Promise<AdOutcome> {
    return this.show(true).then((ad) => ad.showAdsCompletedAsync.then(() => "rewarded" as AdOutcome, () => "closed" as AdOutcome), () => "notShown" as AdOutcome);
  }

  protected showBanner(): Promise<boolean> {
    return this.sdk.showDisplayAdsAsync([BannerPlacement]).then(() => true, () => false);
  }

  protected hideBanner(): Promise<unknown> {
    return this.sdk.hideDisplayAdsAsync().catch(() => undefined);
  }

  protected loadData(): Promise<string> {
    if (this.user.authorized === false) {
      return super.loadData();
    }

    return this.sdk.cloudSave.getDataAsync({ gameId: this.gameId }).then((data) => {
      const value = data?.[this.saveKey()];
      return typeof value === "string" && value.length > 0 ? value : this.localData();
    });
  }

  protected saveData(data: string): Promise<unknown> {
    return this.user.authorized ? this.sdk.cloudSave.saveDataAsync({ data: { [this.saveKey()]: data }, gameId: this.gameId }) : super.saveData(data);
  }

  protected player(): PortalPlayer {
    return this.user;
  }

  protected authorize(): Promise<unknown> {
    return this.user.authorized ? Promise.resolve() : this.sdk.signInAsync().then((data) => this.applyUser(data));
  }

  protected setScore(_id: string, score: number): Promise<unknown> {
    return this.sdk.submitGameResultsAsync(score);
  }

  protected products(): Promise<PortalProduct[]> {
    return this.sdk.iap.getAllAddOnsAsync({ productId: this.gameId }).then((addOns) => (Array.isArray(addOns) ? addOns : []).map((addOn: MsnRecord) => {
      const price = (addOn.price ?? {}) as MsnRecord;
      const amount = Number(price.listPrice ?? 0);
      const currency = typeof price.currencyCode === "string" ? price.currencyCode : "";
      return { id: String(addOn.productId ?? ""), price: amount, currency, formatted: `${amount} ${currency}`.trim() };
    }), () => []);
  }

  protected purchases(): Promise<PortalPurchase[]> {
    return this.sdk.iap.getAllPurchasesAsync({ productId: this.gameId }).then((result) => (result.receipts ?? []).map((receipt) => this.owned(String(receipt.productId ?? ""))), () => []);
  }

  protected async purchase(id: string): Promise<PortalPurchase> {
    await this.authorize();
    const result = await this.sdk.iap.purchaseAsync({ productId: id });

    if (result.code === "IAP_PURCHASE_FAILURE") {
      throw new Error(result.description ?? result.code);
    }

    return this.owned(id);
  }

  protected async consume(token: string): Promise<unknown> {
    const result = await this.sdk.iap.consumeAsync({ productId: token });

    if (result.code === "IAP_CONSUME_FAILURE") {
      throw new Error(result.description ?? result.code);
    }

    return result;
  }

  protected appId(): string {
    return this.gameId;
  }

  private show(rewarded: boolean): Promise<MsnAd> {
    return this.sdk.loadAdsAsync({ isRewardedAd: rewarded, canBackfill: false }).then((ad) => this.sdk.showAdsAsync(ad.instanceId));
  }

  private owned(productId: string): PortalPurchase {
    return { productId, token: productId };
  }

  private applyUser(data: MsnRecord | null): void {
    if (data === null) {
      return;
    }

    const profile = (data.playerInformation ?? data) as MsnRecord;
    const id = profile.playerId ?? profile.publisherPlayerId;
    this.user = { authorized: true, id: typeof id === "string" ? id : "", name: typeof profile.playerDisplayName === "string" ? profile.playerDisplayName : "", avatar: typeof profile.userAvatarUrl === "string" ? profile.userAvatarUrl : "" };
  }
}
