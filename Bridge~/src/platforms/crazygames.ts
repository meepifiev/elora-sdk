import { AdOutcome, Guest, PortalFeatures, PortalPlatform, PortalPlayer } from "../core/portal";
import { loadGlobal } from "../core/script";

interface CrazyGamesUser {
  username?: string;
  profilePictureUrl?: string;
}

interface CrazyGamesSdk {
  init(): Promise<unknown>;
  user: {
    isUserAccountAvailable: boolean;
    systemInfo?: { locale?: string; device?: { type?: string } };
    getUser(): Promise<CrazyGamesUser | null>;
    showAuthPrompt(): Promise<unknown>;
  };
  data: { getItem(key: string): string | null; setItem(key: string, value: string): void };
  banner: { requestResponsiveBanner(containerId: string): Promise<unknown>; clearAllBanners(): void };
  ad: { requestAd(type: string, callbacks: { adStarted(): void; adFinished(): void; adError(error: unknown): void }): void };
  game: {
    loadingStart(): void;
    loadingStop(): void;
    gameplayStart(): void;
    gameplayStop(): void;
    settings: { muteAudio: boolean };
    addSettingsChangeListener(listener: (settings: { muteAudio: boolean }) => void): void;
  };
}

const SdkUrl = "https://sdk.crazygames.com/crazygames-sdk-v3.js";
const BannerWidth = 728;
const BannerHeight = 90;

export class CrazyGamesPlatform extends PortalPlatform {
  public readonly name = "crazygames";

  private sdk!: CrazyGamesSdk;
  private user: PortalPlayer = Guest;

  protected async start(): Promise<void> {
    this.sdk = await loadGlobal(SdkUrl, () => (window as unknown as { CrazyGames?: { SDK?: CrazyGamesSdk } }).CrazyGames?.SDK);
    await this.sdk.init();
    this.sdk.game.loadingStart();
    this.sdk.game.addSettingsChangeListener((settings) => this.notifyMute(settings.muteAudio));
    await this.refreshUser();
  }

  protected features(): PortalFeatures {
    return { interstitial: true, rewarded: true, banner: true, mute: true };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.request("midgame", "shown");
  }

  protected showRewarded(): Promise<AdOutcome> {
    return this.request("rewarded", "rewarded");
  }

  protected showBanner(): Promise<boolean> {
    return this.sdk.banner.requestResponsiveBanner(this.banner(BannerWidth, BannerHeight).id).then(() => true, () => {
      this.removeBanner();
      return false;
    });
  }

  protected hideBanner(): void {
    this.sdk.banner.clearAllBanners();
    this.removeBanner();
  }

  protected loadData(): Promise<string> {
    return Promise.resolve(this.sdk.data.getItem(this.saveKey()) ?? "");
  }

  protected saveData(data: string): Promise<unknown> {
    this.sdk.data.setItem(this.saveKey(), data);
    return Promise.resolve();
  }

  protected player(): PortalPlayer {
    return this.user;
  }

  protected authorize(): Promise<unknown> {
    if (this.sdk.user.isUserAccountAvailable === false) {
      return Promise.resolve();
    }

    return this.sdk.user.showAuthPrompt().then(() => this.refreshUser());
  }

  protected gameReady(): void {
    this.sdk.game.loadingStop();
  }

  protected gameplayStart(): void {
    this.sdk.game.gameplayStart();
  }

  protected gameplayStop(): void {
    this.sdk.game.gameplayStop();
  }

  protected language(): string {
    return this.sdk.user.systemInfo?.locale ?? super.language();
  }

  protected muted(): boolean {
    return this.sdk.game.settings.muteAudio === true;
  }

  protected deviceType(): string {
    const type = this.sdk.user.systemInfo?.device?.type;
    return type === "desktop" || type === "mobile" || type === "tablet" ? type : super.deviceType();
  }

  private request(type: string, finished: AdOutcome): Promise<AdOutcome> {
    return new Promise((resolve) => {
      this.sdk.ad.requestAd(type, {
        adStarted: () => undefined,
        adFinished: () => resolve(finished),
        adError: () => resolve("notShown"),
      });
    });
  }

  private async refreshUser(): Promise<void> {
    const user = this.sdk.user.isUserAccountAvailable ? await this.sdk.user.getUser().catch(() => null) : null;
    this.user = user === null ? Guest : { authorized: true, id: user.username ?? "", name: user.username ?? "", avatar: user.profilePictureUrl ?? "" };
  }
}
