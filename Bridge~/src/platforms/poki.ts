import { AdOutcome, PortalPlatform } from "../core/portal";
import { loadGlobal } from "../core/script";

interface PokiSdk {
  init(): Promise<unknown>;
  gameLoadingFinished(): void;
  gameplayStart(): void;
  gameplayStop(): void;
  commercialBreak(onStart: () => void): Promise<unknown>;
  rewardedBreak(onStart: () => void): Promise<boolean>;
}

const SdkUrl = "https://game-cdn.poki.com/scripts/v2/poki-sdk.js";

export class PokiPlatform extends PortalPlatform {
  public readonly name = "poki";

  private sdk!: PokiSdk;

  protected async start(): Promise<void> {
    this.sdk = await loadGlobal(SdkUrl, () => (window as unknown as { PokiSDK?: PokiSdk }).PokiSDK);
    await this.sdk.init().catch(() => undefined);
  }

  protected showInterstitial(): Promise<AdOutcome> {
    let opened = false;
    return this.sdk.commercialBreak(() => { opened = true; }).then(() => (opened ? "shown" : "notShown"), () => "notShown" as AdOutcome);
  }

  protected showRewarded(): Promise<AdOutcome> {
    let opened = false;
    return this.sdk.rewardedBreak(() => { opened = true; }).then((rewarded) => (rewarded ? "rewarded" : opened ? "closed" : "notShown"), () => "notShown" as AdOutcome);
  }

  protected gameReady(): void {
    this.sdk.gameLoadingFinished();
  }

  protected gameplayStart(): void {
    this.sdk.gameplayStart();
  }

  protected gameplayStop(): void {
    this.sdk.gameplayStop();
  }
}
