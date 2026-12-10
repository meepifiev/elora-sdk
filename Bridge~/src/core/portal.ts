import { showContinuePrompt } from "./continuePrompt";
import { BridgeError, EventCode, EventEmitter, ModuleAdapter, Payload, PlatformAdapter, ResultCode } from "./types";

export type AdOutcome = "shown" | "rewarded" | "closed" | "notShown";

export interface PortalFeatures {
  interstitial: boolean;
  rewarded: boolean;
  banner: boolean;
  mute: boolean;
}

export interface PortalPlayer {
  authorized: boolean;
  id: string;
  name: string;
  avatar: string;
}

export interface PortalProduct {
  id: string;
  price: number;
  currency: string;
  formatted: string;
}

export interface PortalPurchase {
  productId: string;
  token: string;
}

export interface PortalEntry {
  rank: number;
  score: number;
  name: string;
  avatar: string;
  isCurrentPlayer: boolean;
}

export const Guest: PortalPlayer = { authorized: false, id: "", name: "", avatar: "" };

const SaveKey = "elorasdk";
const BannerId = "elorasdk-banner";

export abstract class PortalPlatform implements PlatformAdapter {
  public abstract readonly name: string;
  public readonly modules: Record<string, ModuleAdapter>;

  protected settings: Payload = {};

  private emitter: EventEmitter = () => undefined;
  private started: Promise<void> | null = null;

  public constructor() {
    this.modules = {
      platform: {
        actions: {
          initialize: (payload) => this.initialize(payload),
          description: () => this.ready().then(() => this.describe()),
          continuePrompt: (payload) => showContinuePrompt(this.text(payload, "language", "en")),
        },
      },
      ads: {
        actions: {
          initialize: () => this.ready().then(() => this.features()),
          showInterstitial: () => this.ready().then(() => this.showInterstitial()).then((result) => ({ result })),
          showRewarded: (payload) => this.ready().then(() => this.showRewarded(this.text(payload, "rewardId"))).then((result) => ({ result })),
          showBanner: () => this.ready().then(() => this.showBanner()).then((visible) => ({ visible })),
          hideBanner: () => this.ready().then(() => this.hideBanner()).then(() => ({})),
        },
      },
      data: {
        actions: {
          load: () => this.ready().then(() => this.loadData()).then((data) => (data.length > 0 ? { result: "loaded", data } : { result: "empty", data: "" })),
          save: (payload) => this.ready().then(() => this.saveData(this.text(payload, "data"))).then(() => ({ saved: true })),
        },
      },
      player: {
        actions: {
          profile: () => this.ready().then(() => this.player()),
          authorize: () => this.ready().then(() => this.authorize()).catch(() => undefined).then(() => this.player()),
        },
      },
      leaderboards: {
        actions: {
          initialize: () => this.ready().then(() => ({ load: this.loadsEntries(), supported: this.hasLeaderboards() })),
          setScore: (payload) => this.ready().then(() => this.setScore(this.text(payload, "id"), Number(payload.score ?? 0))).then(() => ({})),
          playerEntry: (payload) => this.entries(payload).then((entries) => this.currentEntry(entries)),
          load: (payload) => this.entries(payload).then((entries) => ({ entries, currentRank: entries.find((entry) => entry.isCurrentPlayer)?.rank ?? 0 })),
        },
      },
      payments: {
        actions: {
          initialize: () => this.ready().then(() => Promise.all([this.products(), this.purchases()])).then(([products, purchases]) => ({ products, purchases, supported: this.hasPayments() })),
          purchase: (payload) => this.ready().then(() => this.purchase(this.text(payload, "id"))).catch((error) => { throw this.cancelled(error); }),
          consume: (payload) => this.ready().then(() => this.consume(this.text(payload, "token"))).then(() => ({ consumed: true })),
          refresh: () => this.ready().then(() => this.purchases()).then((purchases) => ({ purchases })),
        },
      },
      gameplay: {
        actions: {
          ready: () => this.ready().then(() => this.gameReady()).then(() => ({})),
          start: () => this.ready().then(() => this.gameplayStart()).then(() => ({})),
          stop: () => this.ready().then(() => this.gameplayStop()).then(() => ({})),
        },
      },
    };
  }

  public whenReady(): Promise<unknown> {
    return this.ready();
  }

  public bind(emit: EventEmitter): void {
    this.emitter = emit;
  }

  protected abstract start(): Promise<void>;

  protected features(): PortalFeatures {
    return { interstitial: true, rewarded: true, banner: false, mute: false };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return Promise.resolve("notShown");
  }

  protected showRewarded(_rewardId: string): Promise<AdOutcome> {
    return Promise.resolve("notShown");
  }

  protected showBanner(): Promise<boolean> {
    return Promise.resolve(false);
  }

  protected hideBanner(): Promise<unknown> | void {
    this.removeBanner();
  }

  protected loadData(): Promise<string> {
    return Promise.resolve(this.localData());
  }

  protected saveData(data: string): Promise<unknown> {
    window.localStorage.setItem(this.saveKey(), data);
    return Promise.resolve();
  }

  protected player(): PortalPlayer {
    return Guest;
  }

  protected authorize(): Promise<unknown> {
    return Promise.resolve();
  }

  protected hasLeaderboards(): boolean {
    return true;
  }

  protected hasPayments(): boolean {
    return true;
  }

  protected loadsEntries(): boolean {
    return false;
  }

  protected setScore(_id: string, _score: number): Promise<unknown> {
    return Promise.reject(this.unavailable("Leaderboards"));
  }

  protected loadEntries(_id: string): Promise<PortalEntry[]> {
    return Promise.resolve([]);
  }

  protected products(): Promise<PortalProduct[]> {
    return Promise.resolve([]);
  }

  protected purchases(): Promise<PortalPurchase[]> {
    return Promise.resolve([]);
  }

  protected purchase(_id: string): Promise<PortalPurchase> {
    return Promise.reject(this.unavailable("Purchases"));
  }

  protected consume(_token: string): Promise<unknown> {
    return Promise.reject(this.unavailable("Purchases"));
  }

  protected gameReady(): Promise<unknown> | void {
    return undefined;
  }

  protected gameplayStart(): Promise<unknown> | void {
    return undefined;
  }

  protected gameplayStop(): Promise<unknown> | void {
    return undefined;
  }

  protected appId(): string {
    return "";
  }

  protected language(): string {
    return typeof navigator !== "undefined" && typeof navigator.language === "string" ? navigator.language : "";
  }

  protected muted(): boolean {
    return false;
  }

  protected deviceType(): string {
    const userAgent = navigator.userAgent.toLowerCase();

    if (/ipad|tablet/.test(userAgent)) {
      return "tablet";
    }

    return /mobile|android|iphone/.test(userAgent) ? "mobile" : "desktop";
  }

  protected saveKey(): string {
    return SaveKey;
  }

  protected localData(): string {
    return window.localStorage.getItem(this.saveKey()) ?? "";
  }

  protected setting(key: string): string {
    return this.text(this.settings, key);
  }

  protected required(key: string): string {
    const value = this.setting(key);

    if (value.length === 0) {
      throw new BridgeError(ResultCode.InvalidParameters, `${this.name}: "${key}" is not set in the platform settings.`);
    }

    return value;
  }

  protected text(payload: Payload, key: string, fallback = ""): string {
    const value = payload[key];
    return typeof value === "string" ? value : fallback;
  }

  protected unavailable(what: string): BridgeError {
    return new BridgeError(ResultCode.Unavailable, `${what} are not available on ${this.name}.`);
  }

  protected notifyPause(paused: boolean): void {
    this.emitter(paused ? EventCode.Pause : EventCode.Resume, {});
  }

  protected notifyMute(muted: boolean): void {
    this.emitter(EventCode.MuteChanged, { muted });
  }

  protected banner(width: number, height: number): HTMLElement {
    const existing = document.getElementById(BannerId);

    if (existing !== null) {
      return existing;
    }

    const container = document.createElement("div");
    container.id = BannerId;
    container.style.cssText = `position:fixed;left:50%;bottom:0;transform:translateX(-50%);width:${width}px;height:${height}px;z-index:10`;
    document.body.appendChild(container);
    return container;
  }

  protected removeBanner(): void {
    document.getElementById(BannerId)?.remove();
  }

  private ready(): Promise<void> {
    if (this.started === null) {
      this.started = this.start();
    }

    return this.started;
  }

  private async initialize(payload: Payload): Promise<Record<string, unknown>> {
    this.settings = payload;
    await this.ready();
    return this.describe();
  }

  private describe(): Record<string, unknown> {
    return {
      appId: this.appId(),
      deviceType: this.deviceType(),
      language: this.language(),
      muted: this.muted(),
      mute: this.features().mute,
    };
  }

  private entries(payload: Payload): Promise<PortalEntry[]> {
    return this.ready().then(() => this.loadEntries(this.text(payload, "id")));
  }

  private currentEntry(entries: PortalEntry[]): Record<string, unknown> {
    const current = entries.find((entry) => entry.isCurrentPlayer);
    return current === undefined ? { found: false } : { found: true, ...current };
  }

  private cancelled(error: unknown): BridgeError {
    if (error instanceof BridgeError) {
      return error;
    }

    return new BridgeError(ResultCode.Cancelled, error instanceof Error ? error.message : String(error));
  }
}
