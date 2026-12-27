import { AdOutcome, Guest, PortalFeatures, PortalPlatform, PortalPlayer } from "../core/portal";
import { loadGlobal } from "../core/script";
import { BridgeError, ResultCode } from "../core/types";

interface TelegramUser {
  id: number;
  first_name?: string;
  last_name?: string;
  username?: string;
  language_code?: string;
  photo_url?: string;
}

type StorageCallback<T> = (error: unknown, value?: T) => void;

interface TelegramCloudStorage {
  setItem(key: string, value: string, callback: StorageCallback<boolean>): void;
  getItem(key: string, callback: StorageCallback<string>): void;
  getItems(keys: string[], callback: StorageCallback<Record<string, string>>): void;
}

interface TelegramApp {
  initData?: string;
  initDataUnsafe?: { user?: TelegramUser };
  platform?: string;
  CloudStorage?: TelegramCloudStorage;
  ready(): void;
  expand(): void;
  isVersionAtLeast(version: string): boolean;
  disableVerticalSwipes?(): void;
  onEvent(name: string, handler: () => void): void;
}

interface AdsgramController {
  show(): Promise<{ done?: boolean }>;
  addEventListener(event: string, handler: () => void): void;
}

interface AdsgramSdk {
  init(options: { blockId: string }): AdsgramController;
}

interface TmadsSdk {
  init(appKey: string): void;
  show(position: string): void;
  hide(): void;
  addCallback(name: string, handler: () => void): void;
  checkInterstitialAd(): Promise<unknown>;
  showInterstitialAd(): Promise<unknown>;
  checkRewardedAd(): Promise<unknown>;
  showRewardedAd(): Promise<unknown>;
}

interface TelegramPage {
  Telegram?: { WebApp?: TelegramApp };
  Adsgram?: AdsgramSdk;
  TMAds?: TmadsSdk;
}

type Show = () => Promise<AdOutcome>;

interface CloudHead {
  slot: string;
  count: number;
  length: number;
  revision: number;
}

interface Advert {
  controller: AdsgramController;
  opened: boolean;
  rewarded: boolean;
}

const TelegramUrl = "https://telegram.org/js/telegram-web-app.js";
const AdsgramUrl = "https://sad.adsgram.ai/js/sad.min.js";
const TmadsUrl = "https://cdn.tmads.xyz/tmadsSdk.js";
const AdLoadTimeoutMilliseconds = 8000;
const CloudVersion = "6.9";
const SwipesVersion = "7.7";
const CloudTimeoutMilliseconds = 10000;
const ChunkCharacters = 4000;
const MaximumChunks = 64;
const ReadBatch = 16;
const WriteBatch = 4;
const LoadAttempts = 3;
const HeadFormat = "1";
const Slots = ["a", "b"];
const SilencedEvents = ["onBannerNotFound", "onNonStopShow", "onTooLongSession"];
const MobileClients = ["android", "android_x", "ios"];

export class TelegramPlatform extends PortalPlatform {
  public readonly name = "telegram";

  private app: TelegramApp | undefined;
  private storage: TelegramCloudStorage | undefined;
  private adsgram: Promise<AdsgramSdk | undefined> = Promise.resolve(undefined);
  private tmads: Promise<TmadsSdk | undefined> = Promise.resolve(undefined);
  private adverts: Record<string, Advert> = {};
  private bannerLoaded: ((visible: boolean) => void) | undefined;
  private bannerWatched = false;
  private inside = false;
  private revision = 0;
  private slot = Slots[1];
  private synced = false;
  private failedLoads = 0;

  protected async start(): Promise<void> {
    const page = window as unknown as TelegramPage;
    this.app = await loadGlobal(TelegramUrl, () => page.Telegram?.WebApp).catch(() => undefined);

    if (this.app !== undefined) {
      this.prepare(this.app);
    }

    if (this.inside === false) {
      return;
    }

    const appKey = this.setting("tmadsAppKey");

    if (this.setting("rewardedBlockId").length > 0 || this.setting("interstitialBlockId").length > 0) {
      this.adsgram = loadGlobal(AdsgramUrl, () => page.Adsgram).catch(() => undefined);
    }

    if (appKey.length > 0) {
      this.tmads = loadGlobal(TmadsUrl, () => page.TMAds).then((sdk) => {
        sdk.init(appKey);
        return sdk;
      }).catch(() => undefined);
    }
  }

  protected features(): PortalFeatures {
    const tmads = this.inside && this.setting("tmadsAppKey").length > 0;

    return {
      interstitial: tmads || (this.inside && this.setting("interstitialBlockId").length > 0),
      rewarded: tmads || (this.inside && this.setting("rewardedBlockId").length > 0),
      banner: tmads,
      mute: false,
    };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.mediate(() => this.adsgramInterstitial(), () => this.tmadsInterstitial());
  }

  protected showRewarded(): Promise<AdOutcome> {
    return this.mediate(() => this.adsgramRewarded(), () => this.tmadsRewarded());
  }

  protected async showBanner(): Promise<boolean> {
    const sdk = await this.tmads;

    if (sdk === undefined) {
      return false;
    }

    try {
      if (this.bannerWatched === false) {
        this.bannerWatched = true;
        sdk.addCallback("onAdLoadSuccess", () => this.bannerLoaded?.(true));
        sdk.addCallback("onAdLoadFail", () => this.bannerLoaded?.(false));
      }

      const loaded = new Promise<boolean>((resolve) => {
        this.bannerLoaded = resolve;
        window.setTimeout(() => resolve(false), AdLoadTimeoutMilliseconds);
      });
      sdk.show("bottom");
      const visible = await loaded;
      this.bannerLoaded = undefined;

      if (visible === false) {
        sdk.hide();
      }

      return visible;
    } catch {
      return false;
    }
  }

  protected async hideBanner(): Promise<void> {
    const sdk = await this.tmads;

    try {
      sdk?.hide();
    } catch {
      return;
    }
  }

  protected async loadData(): Promise<string> {
    const local = this.localData();
    const localRevision = this.localRevision();
    this.revision = Math.max(this.revision, localRevision);

    if (this.storage === undefined) {
      return local;
    }

    try {
      const head = await this.readHead();
      this.synced = true;
      this.failedLoads = 0;

      if (head === undefined) {
        return local;
      }

      this.slot = head.slot;
      this.revision = Math.max(this.revision, head.revision);

      if (head.revision <= localRevision && local.length > 0) {
        return local;
      }

      const data = await this.readChunks(head);
      this.writeLocal(data, head.revision);
      return data;
    } catch (error) {
      if (local.length > 0) {
        return local;
      }

      this.failedLoads++;

      if (this.failedLoads < LoadAttempts) {
        throw error;
      }

      this.storage = undefined;
      return "";
    }
  }

  protected async saveData(data: string): Promise<unknown> {
    const packed = pack(data);
    const chunks = split(packed);

    if (chunks.length > MaximumChunks) {
      throw new BridgeError(ResultCode.SizeLimit, `Telegram: the save takes ${chunks.length} cloud records, the limit is ${MaximumChunks}.`);
    }

    this.revision++;
    this.writeLocal(data, this.revision);

    if (this.storage === undefined) {
      return undefined;
    }

    if (this.synced === false) {
      const head = await this.readHead();
      this.synced = true;

      if (head !== undefined) {
        this.slot = head.slot;
        this.revision = Math.max(this.revision, head.revision + 1);
        this.writeLocal(data, this.revision);
      }
    }

    const revision = this.revision;

    const slot = this.slot === Slots[0] ? Slots[1] : Slots[0];

    for (let index = 0; index < chunks.length; index += WriteBatch) {
      await Promise.all(chunks.slice(index, index + WriteBatch).map((chunk, offset) => this.write(this.chunkKey(slot, index + offset), chunk)));
    }

    await this.write(this.cloudKey(), [HeadFormat, slot, chunks.length, packed.length, revision].join("."));
    this.slot = slot;
    return undefined;
  }

  protected player(): PortalPlayer {
    const user = this.user();

    if (user === undefined) {
      return Guest;
    }

    const fullName = [user.first_name, user.last_name].filter((part) => typeof part === "string" && part.length > 0).join(" ");
    return { authorized: true, id: String(user.id), name: fullName.length > 0 ? fullName : user.username ?? "", avatar: user.photo_url ?? "" };
  }

  protected hasLeaderboards(): boolean {
    return false;
  }

  protected hasPayments(): boolean {
    return false;
  }

  protected language(): string {
    const code = this.user()?.language_code;
    return typeof code === "string" && code.length > 0 ? code : super.language();
  }

  protected deviceType(): string {
    const detected = super.deviceType();
    return detected === "desktop" && MobileClients.includes(this.app?.platform ?? "") ? "mobile" : detected;
  }

  protected saveKey(): string {
    const user = this.user();
    return user === undefined ? super.saveKey() : `${super.saveKey()}.${user.id}`;
  }

  private prepare(app: TelegramApp): void {
    app.ready();
    app.expand();

    if (app.isVersionAtLeast(SwipesVersion) && app.disableVerticalSwipes !== undefined) {
      app.disableVerticalSwipes();
    }

    app.onEvent("deactivated", () => this.notifyPause(true));
    app.onEvent("activated", () => this.notifyPause(false));

    this.inside = typeof app.initData === "string" && app.initData.length > 0;

    if (this.inside && app.isVersionAtLeast(CloudVersion)) {
      this.storage = app.CloudStorage;
    }
  }

  private user(): TelegramUser | undefined {
    const user = this.app?.initDataUnsafe?.user;
    return user !== undefined && user !== null && typeof user.id === "number" ? user : undefined;
  }

  private async mediate(adsgram: Show, tmads: Show): Promise<AdOutcome> {
    const order = this.settings.tmadsFirst === true ? [tmads, adsgram] : [adsgram, tmads];

    for (const show of order) {
      const outcome = await show().catch(() => "notShown" as AdOutcome);

      if (outcome !== "notShown") {
        return outcome;
      }
    }

    return "notShown";
  }

  private async adsgramInterstitial(): Promise<AdOutcome> {
    const advert = await this.advert(this.setting("interstitialBlockId"));

    if (advert === undefined) {
      return "notShown";
    }

    advert.opened = false;
    return advert.controller.show().then<AdOutcome, AdOutcome>(() => "shown", () => (advert.opened ? "shown" : "notShown"));
  }

  private async adsgramRewarded(): Promise<AdOutcome> {
    const advert = await this.advert(this.setting("rewardedBlockId"));

    if (advert === undefined) {
      return "notShown";
    }

    advert.opened = false;
    advert.rewarded = false;

    return advert.controller.show().then<AdOutcome, AdOutcome>(
      (result) => (advert.rewarded || result?.done === true ? "rewarded" : advert.opened ? "closed" : "notShown"),
      () => (advert.rewarded ? "rewarded" : advert.opened ? "closed" : "notShown"),
    );
  }

  private async tmadsInterstitial(): Promise<AdOutcome> {
    const sdk = await this.tmads;

    if (sdk === undefined || (await this.loaded(sdk.checkInterstitialAd())) === false) {
      return "notShown";
    }

    return sdk.showInterstitialAd().then<AdOutcome, AdOutcome>(() => "shown", () => "notShown");
  }

  private async tmadsRewarded(): Promise<AdOutcome> {
    const sdk = await this.tmads;

    if (sdk === undefined || (await this.loaded(sdk.checkRewardedAd())) === false) {
      return "notShown";
    }

    return sdk.showRewardedAd().then<AdOutcome, AdOutcome>(() => "rewarded", () => "closed");
  }

  private loaded(check: Promise<unknown>): Promise<boolean> {
    return Promise.race([
      check.then(() => true, () => false),
      new Promise<boolean>((resolve) => window.setTimeout(() => resolve(false), AdLoadTimeoutMilliseconds)),
    ]);
  }

  private async advert(blockId: string): Promise<Advert | undefined> {
    const adsgram = await this.adsgram;

    if (adsgram === undefined || blockId.length === 0) {
      return undefined;
    }

    const existing = this.adverts[blockId];

    if (existing !== undefined) {
      return existing;
    }

    try {
      const advert: Advert = { controller: adsgram.init({ blockId }), opened: false, rewarded: false };
      advert.controller.addEventListener("onStart", () => { advert.opened = true; });
      advert.controller.addEventListener("onReward", () => { advert.rewarded = true; });
      SilencedEvents.forEach((name) => advert.controller.addEventListener(name, () => undefined));
      this.adverts[blockId] = advert;
      return advert;
    } catch {
      return undefined;
    }
  }

  private cloudKey(): string {
    return super.saveKey();
  }

  private chunkKey(slot: string, index: number): string {
    return `${this.cloudKey()}_${slot}_${index}`;
  }

  private localRevision(): number {
    const revision = Number(window.localStorage.getItem(`${this.saveKey()}.revision`) ?? "0");
    return Number.isInteger(revision) && revision > 0 ? revision : 0;
  }

  private writeLocal(data: string, revision: number): void {
    try {
      window.localStorage.setItem(this.saveKey(), data);
      window.localStorage.setItem(`${this.saveKey()}.revision`, String(revision));
    } catch {
      return;
    }
  }

  private async readHead(): Promise<CloudHead | undefined> {
    const text = await this.cloud<string>((storage, done) => storage.getItem(this.cloudKey(), done));
    const parts = typeof text === "string" ? text.split(".") : [];

    if (parts.length !== 5 || parts[0] !== HeadFormat || Slots.includes(parts[1]) === false) {
      return undefined;
    }

    const head: CloudHead = { slot: parts[1], count: Number(parts[2]), length: Number(parts[3]), revision: Number(parts[4]) };
    const valid = [head.count, head.length, head.revision].every((value) => Number.isInteger(value) && value >= 0) && head.count > 0 && head.count <= MaximumChunks;
    return valid ? head : undefined;
  }

  private async readChunks(head: CloudHead): Promise<string> {
    const keys = Array.from({ length: head.count }, (_, index) => this.chunkKey(head.slot, index));
    let packed = "";

    for (let index = 0; index < keys.length; index += ReadBatch) {
      const batch = keys.slice(index, index + ReadBatch);
      const values = await this.cloud<Record<string, string>>((storage, done) => storage.getItems(batch, done));
      packed += batch.map((key) => values?.[key] ?? "").join("");
    }

    if (packed.length !== head.length) {
      throw new Error("Telegram: the cloud save is incomplete.");
    }

    return unpack(packed);
  }

  private write(key: string, value: string): Promise<unknown> {
    return this.cloud<boolean>((storage, done) => storage.setItem(key, value, done));
  }

  private cloud<T>(call: (storage: TelegramCloudStorage, done: StorageCallback<T>) => void): Promise<T> {
    const storage = this.storage;

    if (storage === undefined) {
      return Promise.reject(new Error("Telegram: CloudStorage is not available."));
    }

    return new Promise<T>((resolve, reject) => {
      const timer = window.setTimeout(() => reject(new Error("Telegram: CloudStorage did not answer.")), CloudTimeoutMilliseconds);

      try {
        call(storage, (error, value) => {
          window.clearTimeout(timer);

          if (error !== null && error !== undefined) {
            reject(new Error(`Telegram: CloudStorage failed: ${String(error)}`));
            return;
          }

          resolve(value as T);
        });
      } catch (error) {
        window.clearTimeout(timer);
        reject(error);
      }
    });
  }
}

function pack(text: string): string {
  return text.replace(/[^\x20-\x7e]|%/g, (character) => (character === "%" ? "%25" : `%u${character.charCodeAt(0).toString(16).padStart(4, "0")}`));
}

function unpack(packed: string): string {
  return packed.replace(/%u([0-9a-f]{4})|%25/g, (_, code: string | undefined) => (code === undefined ? "%" : String.fromCharCode(parseInt(code, 16))));
}

function split(packed: string): string[] {
  const chunks: string[] = [];

  for (let index = 0; index < packed.length; index += ChunkCharacters) {
    chunks.push(packed.slice(index, index + ChunkCharacters));
  }

  return chunks.length > 0 ? chunks : [""];
}
