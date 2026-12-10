import { AdOutcome, PortalEntry, PortalFeatures, PortalPlatform, PortalPlayer, PortalProduct, PortalPurchase } from "../core/portal";
import { loadGlobal } from "../core/script";

type Listener = (state: string) => void;

interface PlaygamaAds {
  isInterstitialSupported: boolean;
  isRewardedSupported: boolean;
  isBannerSupported: boolean;
  showInterstitial(): void;
  showRewarded(): void;
  showBanner(position: string): void;
  hideBanner(): void;
  on(event: string, listener: Listener): void;
  off(event: string, listener: Listener): void;
}

interface PlaygamaBridge {
  initialize(): Promise<unknown>;
  platform: {
    id: string;
    language: string;
    isAudioEnabled: boolean;
    sendMessage(message: string): Promise<unknown>;
    on(event: string, listener: (value: boolean) => void): void;
  };
  device: { type: string };
  player: { isAuthorized: boolean; id: string | null; name: string | null; photos: string[]; authorize(): Promise<unknown> };
  storage: { get(key: string, parse: boolean): Promise<unknown>; set(key: string, value: string): Promise<unknown> };
  advertisement: PlaygamaAds;
  leaderboards: {
    type: string;
    setScore(id: string, score: number): Promise<unknown>;
    getEntries(id: string): Promise<Array<{ id: string; name: string; score: number; rank: number; photo: string | null }>>;
  };
  payments: {
    isSupported: boolean;
    getCatalog(): Promise<Array<{ id: string; price?: string | number; priceValue?: number; priceCurrencyCode?: string }>>;
    getPurchases(): Promise<Array<{ id: string }>>;
    purchase(id: string): Promise<{ id: string }>;
    consumePurchase(id: string): Promise<unknown>;
  };
}

const SdkUrl = "https://bridge.playgama.com/v2/stable/playgama-bridge.js";
const InterstitialEvent = "interstitial_state_changed";
const RewardedEvent = "rewarded_state_changed";
const EntriesBoard = "in_game";
const NoBoard = "not_available";

export class PlaygamaPlatform extends PortalPlatform {
  public readonly name = "playgama";

  private sdk!: PlaygamaBridge;

  protected async start(): Promise<void> {
    const page = window as unknown as { bridge?: PlaygamaBridge; ELORASDK_PAGE?: { playgamaReady?: Promise<unknown> } };
    this.sdk = await loadGlobal(SdkUrl, () => page.bridge);
    await (page.ELORASDK_PAGE?.playgamaReady ?? this.sdk.initialize());
    this.sdk.platform.on("audio_state_changed", (enabled) => this.notifyMute(enabled === false));
    this.sdk.platform.on("pause_state_changed", (paused) => this.notifyPause(paused));
  }

  protected features(): PortalFeatures {
    const ads = this.sdk.advertisement;
    return { interstitial: ads.isInterstitialSupported, rewarded: ads.isRewardedSupported, banner: ads.isBannerSupported, mute: true };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.watch(InterstitialEvent, () => this.sdk.advertisement.showInterstitial(), "shown");
  }

  protected showRewarded(): Promise<AdOutcome> {
    return this.watch(RewardedEvent, () => this.sdk.advertisement.showRewarded(), "closed");
  }

  protected showBanner(): Promise<boolean> {
    this.sdk.advertisement.showBanner("bottom");
    return Promise.resolve(true);
  }

  protected hideBanner(): void {
    this.sdk.advertisement.hideBanner();
  }

  protected loadData(): Promise<string> {
    return this.sdk.storage.get(this.saveKey(), false).then((value) => (typeof value === "string" ? value : ""));
  }

  protected saveData(data: string): Promise<unknown> {
    return this.sdk.storage.set(this.saveKey(), data);
  }

  protected player(): PortalPlayer {
    const player = this.sdk.player;
    return { authorized: player.isAuthorized, id: player.id ?? "", name: player.name ?? "", avatar: player.photos[0] ?? "" };
  }

  protected authorize(): Promise<unknown> {
    return this.sdk.player.authorize();
  }

  protected hasLeaderboards(): boolean {
    return this.sdk.leaderboards.type !== NoBoard;
  }

  protected hasPayments(): boolean {
    return this.sdk.payments.isSupported;
  }

  protected loadsEntries(): boolean {
    return this.sdk.leaderboards.type === EntriesBoard;
  }

  protected setScore(id: string, score: number): Promise<unknown> {
    return this.sdk.leaderboards.type === NoBoard ? super.setScore(id, score) : this.sdk.leaderboards.setScore(id, score);
  }

  protected loadEntries(id: string): Promise<PortalEntry[]> {
    if (this.loadsEntries() === false) {
      return Promise.resolve([]);
    }

    return this.sdk.leaderboards.getEntries(id).then((entries) => entries.map((entry) => ({
      rank: entry.rank,
      score: entry.score,
      name: entry.name,
      avatar: entry.photo ?? "",
      isCurrentPlayer: entry.id === this.sdk.player.id,
    })));
  }

  protected products(): Promise<PortalProduct[]> {
    if (this.sdk.payments.isSupported === false) {
      return Promise.resolve([]);
    }

    return this.sdk.payments.getCatalog().then((catalog) => catalog.map((product) => ({
      id: product.id,
      price: Number(product.priceValue ?? 0),
      currency: product.priceCurrencyCode ?? "",
      formatted: String(product.price ?? ""),
    })), () => []);
  }

  protected purchases(): Promise<PortalPurchase[]> {
    return this.sdk.payments.isSupported ? this.sdk.payments.getPurchases().then((purchases) => purchases.map(this.owned), () => []) : Promise.resolve([]);
  }

  protected purchase(id: string): Promise<PortalPurchase> {
    return this.sdk.payments.isSupported ? this.sdk.payments.purchase(id).then(this.owned) : super.purchase(id);
  }

  protected consume(token: string): Promise<unknown> {
    return this.sdk.payments.consumePurchase(token);
  }

  protected gameReady(): Promise<unknown> {
    return this.sdk.platform.sendMessage("game_ready");
  }

  protected gameplayStart(): Promise<unknown> {
    return this.sdk.platform.sendMessage("gameplay_started");
  }

  protected gameplayStop(): Promise<unknown> {
    return this.sdk.platform.sendMessage("gameplay_stopped");
  }

  protected appId(): string {
    return this.sdk.platform.id;
  }

  protected language(): string {
    return this.sdk.platform.language;
  }

  protected muted(): boolean {
    return this.sdk.platform.isAudioEnabled === false;
  }

  protected deviceType(): string {
    return this.sdk.device.type;
  }

  private watch(event: string, show: () => void, closed: AdOutcome): Promise<AdOutcome> {
    const ads = this.sdk.advertisement;

    return new Promise((resolve) => {
      let result: AdOutcome = "notShown";

      const listener: Listener = (state) => {
        if (state === "opened") {
          result = closed;
        } else if (state === "rewarded") {
          result = "rewarded";
        } else if (state === "closed" || state === "failed") {
          ads.off(event, listener);
          resolve(state === "failed" ? "notShown" : result);
        }
      };

      ads.on(event, listener);
      show();
    });
  }

  private owned(purchase: { id: string }): PortalPurchase {
    return { productId: purchase.id, token: purchase.id };
  }
}
