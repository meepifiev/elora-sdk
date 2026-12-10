import { AdOutcome, PortalFeatures, PortalPlatform } from "../core/portal";
import { loadScript } from "../core/script";

interface GameDistributionSdk {
  showAd(type?: string, options?: { containerId: string }): Promise<unknown>;
  preloadAd(type: string): Promise<unknown>;
}

interface GameDistributionPage {
  GD_OPTIONS?: { gameId: string; onEvent(event: { name: string }): void };
  gdsdk?: GameDistributionSdk;
}

const SdkUrl = "https://html5.api.gamedistribution.com/main.min.js";
const BannerWidth = 728;
const BannerHeight = 90;

export class GameDistributionPlatform extends PortalPlatform {
  public readonly name = "gamedistribution";

  private sdk!: GameDistributionSdk;
  private opened = false;
  private rewarded = false;

  protected start(): Promise<void> {
    const page = window as unknown as GameDistributionPage;
    const gameId = this.required("gameId");

    return new Promise<void>((resolve, reject) => {
      page.GD_OPTIONS = {
        gameId,
        onEvent: (event) => {
          switch (event.name) {
            case "SDK_READY":
              this.sdk = page.gdsdk as GameDistributionSdk;
              resolve();
              break;

            case "SDK_GAME_PAUSE":
              this.opened = true;
              break;

            case "SDK_REWARDED_WATCH_COMPLETE":
              this.rewarded = true;
              break;
          }
        },
      };

      loadScript(SdkUrl).catch(reject);
    });
  }

  protected features(): PortalFeatures {
    return { interstitial: true, rewarded: true, banner: true, mute: false };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    this.opened = false;
    return this.sdk.showAd("interstitial").then(() => (this.opened ? "shown" : "notShown"), () => "notShown" as AdOutcome);
  }

  protected showRewarded(): Promise<AdOutcome> {
    this.opened = false;
    this.rewarded = false;

    return this.sdk.preloadAd("rewarded")
      .then(() => this.sdk.showAd("rewarded"))
      .then(() => (this.rewarded ? "rewarded" : this.opened ? "closed" : "notShown"), () => "notShown" as AdOutcome);
  }

  protected showBanner(): Promise<boolean> {
    return this.sdk.showAd("display", { containerId: this.banner(BannerWidth, BannerHeight).id }).then(() => true, () => {
      this.removeBanner();
      return false;
    });
  }

  protected appId(): string {
    return this.setting("gameId");
  }
}
