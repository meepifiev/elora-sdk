import { AdOutcome, PortalPlatform } from "../core/portal";
import { loadScript } from "../core/script";

interface AdBreak {
  type: string;
  name: string;
  beforeReward?(show: () => void): void;
  adViewed?(): void;
  adDismissed?(): void;
  adBreakDone(placement: { breakStatus: string }): void;
}

interface XiaomiPage {
  funmax?: { loadStart?(): void; loadReady?(): void };
  adsbygoogle?: { push(options: unknown): unknown };
}

const AdsUrl = "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js";

export class XiaomiPlatform extends PortalPlatform {
  public readonly name = "xiaomi";

  private adsReady = false;

  protected async start(): Promise<void> {
    const page = this.page();
    const attributes: Record<string, string> = { "data-ad-client": this.required("adSenseId"), "data-ad-frequency-hint": "180s", crossorigin: "anonymous" };

    if (this.settings.testMode === true) {
      attributes["data-adbreak-test"] = "on";
    }

    this.safely(() => page.funmax?.loadStart?.());

    await loadScript(AdsUrl, attributes).then(() => {
      page.adsbygoogle = page.adsbygoogle ?? ([] as unknown as { push(options: unknown): unknown });
      page.adsbygoogle.push({ preloadAdBreaks: "on", sound: "on", onReady: () => undefined });
      this.adsReady = true;
    }, () => undefined);
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.adBreak((resolve) => ({
      type: "start",
      name: "interstitial",
      adBreakDone: (placement) => resolve(placement.breakStatus === "viewed" ? "shown" : "notShown"),
    }));
  }

  protected showRewarded(): Promise<AdOutcome> {
    let result: AdOutcome = "notShown";

    return this.adBreak((resolve) => ({
      type: "reward",
      name: "reward",
      beforeReward: (show) => show(),
      adViewed: () => { result = "rewarded"; },
      adDismissed: () => { result = "closed"; },
      adBreakDone: () => resolve(result),
    }));
  }

  protected gameReady(): void {
    this.safely(() => this.page().funmax?.loadReady?.());
  }

  private adBreak(create: (resolve: (result: AdOutcome) => void) => AdBreak): Promise<AdOutcome> {
    const ads = this.page().adsbygoogle;

    if (this.adsReady === false || ads === undefined) {
      return Promise.resolve("notShown");
    }

    return new Promise((resolve) => ads.push(create(resolve)));
  }

  private page(): XiaomiPage {
    return window as unknown as XiaomiPage;
  }

  private safely(action: () => void): void {
    try {
      action();
    } catch (error) {
      console.warn("[Elora SDK] Xiaomi loader call failed.", error);
    }
  }
}
