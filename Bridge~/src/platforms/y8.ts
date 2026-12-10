import { AdOutcome, Guest, PortalEntry, PortalFeatures, PortalPlatform, PortalPlayer } from "../core/portal";
import { loadGlobal } from "../core/script";

interface Y8User {
  pid?: string;
  nickname?: string;
  avatars?: { thumb_url?: string; medium_url?: string };
}

interface Y8AdBreak {
  type: string;
  name: string;
  beforeAd?(): void;
  beforeReward?(show: () => void): void;
  adViewed?(): void;
  adBreakDone?(placement: { breakStatus: string }): void;
}

interface Y8Sdk {
  init(application: { appId: string; autoLogin: boolean }, ads: { gameId: string; preloadAdBreaks: string; sound: string }): Promise<void>;
  onAuth(callback: (user: Y8User | null) => void): void;
  login(): Promise<void>;
  getPlatformLocale(): Promise<string>;
  showAd(options: Y8AdBreak): Promise<void>;
  requestBanner(options: { id: string; width: number; height: number }): Promise<void>;
  clearBanner(id: string): void;
  saveLeaderboardScore(options: { table: string; points: number }): Promise<void>;
  getLeaderboardScores(options: { table: string; mode: string }): Promise<{ items: Array<{ playerid?: string; playername?: string; points?: number; rank?: number }> }>;
  saveData(options: { key: string; value: string }): Promise<void>;
  loadData(options: { key: string }): Promise<string | null>;
}

const SdkUrl = "https://cdn.y8.com/minimal-sdk/2-0/y8.min.js";
const BannerWidth = 728;
const BannerHeight = 90;

export class Y8Platform extends PortalPlatform {
  public readonly name = "y8";

  private sdk!: Y8Sdk;
  private user: PortalPlayer = Guest;
  private locale = "";

  protected async start(): Promise<void> {
    const appId = this.required("appId");
    const gameId = this.required("gameId");
    const factory = await loadGlobal(SdkUrl, () => (window as unknown as { y8?: { sdk?: () => Y8Sdk } }).y8?.sdk);
    this.sdk = factory();
    this.sdk.onAuth((user) => this.applyUser(user));
    await this.sdk.init({ appId, autoLogin: true }, { gameId, preloadAdBreaks: "on", sound: "on" });
    this.locale = await this.sdk.getPlatformLocale().catch(() => "");
  }

  protected features(): PortalFeatures {
    return { interstitial: true, rewarded: true, banner: true, mute: false };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    let opened = false;
    return this.sdk.showAd({ type: "next", name: "next", beforeAd: () => { opened = true; } }).then(() => (opened ? "shown" : "notShown"), () => "notShown" as AdOutcome);
  }

  protected showRewarded(): Promise<AdOutcome> {
    let opened = false;
    let viewed = false;

    return this.sdk.showAd({
      type: "reward",
      name: "reward",
      beforeAd: () => { opened = true; },
      beforeReward: (show) => show(),
      adViewed: () => { viewed = true; },
    }).then(() => (viewed ? "rewarded" : opened ? "closed" : "notShown"), () => "notShown" as AdOutcome);
  }

  protected showBanner(): Promise<boolean> {
    return this.sdk.requestBanner({ id: this.banner(BannerWidth, BannerHeight).id, width: BannerWidth, height: BannerHeight }).then(() => true, () => {
      this.removeBanner();
      return false;
    });
  }

  protected hideBanner(): void {
    const container = this.banner(BannerWidth, BannerHeight);
    this.sdk.clearBanner(container.id);
    this.removeBanner();
  }

  protected loadData(): Promise<string> {
    if (this.user.authorized === false) {
      return super.loadData();
    }

    return this.sdk.loadData({ key: this.saveKey() }).then((value) => value ?? this.localData());
  }

  protected saveData(data: string): Promise<unknown> {
    return this.user.authorized ? this.sdk.saveData({ key: this.saveKey(), value: data }) : super.saveData(data);
  }

  protected player(): PortalPlayer {
    return this.user;
  }

  protected authorize(): Promise<unknown> {
    return this.user.authorized ? Promise.resolve() : this.sdk.login();
  }

  protected loadsEntries(): boolean {
    return true;
  }

  protected setScore(id: string, score: number): Promise<unknown> {
    return this.user.authorized ? this.sdk.saveLeaderboardScore({ table: id, points: score }) : Promise.reject(new Error("The Y8 player is not signed in."));
  }

  protected loadEntries(id: string): Promise<PortalEntry[]> {
    return this.sdk.getLeaderboardScores({ table: id, mode: "alltime" }).then(({ items }) => items.map((item) => ({
      rank: item.rank ?? 0,
      score: item.points ?? 0,
      name: item.playername ?? "",
      avatar: "",
      isCurrentPlayer: this.user.authorized && item.playerid === this.user.id,
    })));
  }

  protected appId(): string {
    return this.setting("appId");
  }

  protected language(): string {
    return this.locale.length > 0 ? this.locale : super.language();
  }

  private applyUser(user: Y8User | null): void {
    this.user = user === null ? Guest : { authorized: true, id: user.pid ?? "", name: user.nickname ?? "", avatar: user.avatars?.medium_url ?? user.avatars?.thumb_url ?? "" };
  }
}
