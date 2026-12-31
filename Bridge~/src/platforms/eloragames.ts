import { AdOutcome, Guest, PortalEntry, PortalFeatures, PortalPlatform, PortalPlayer, PortalProduct, PortalPurchase } from "../core/portal";
import { BridgeError, ResultNames, ResultCode } from "../core/types";

interface Profile {
  id: string;
  name: string;
  avatar: string;
}

interface Product {
  id: string;
  stars: number;
  /** The price in the currency of the storefront. Absent when it sells for Telegram Stars. */
  price?: number;
  currency?: string;
  formatted?: string;
}

interface ShellFeatures {
  rewarded: boolean;
  interstitial: boolean;
  payments: boolean;
  leaderboards: boolean;
}

interface Welcome {
  player: Profile;
  language: string;
  data: string;
  products: Product[];
  purchases: PortalPurchase[];
  features: ShellFeatures;
}

interface RatingEntry {
  rank: number;
  score: number;
  name: string;
  photo: string;
  me: boolean;
}

interface ShellMessage {
  elora?: number;
  id?: number;
  result?: unknown;
  error?: string;
  event?: string;
}

interface Waiting {
  resolve(value: unknown): void;
  reject(error: unknown): void;
}

const Protocol = 1;
const AnyOrigin = "*";
const TimeoutMilliseconds = 10000;
const NoTimeout = 0;
const Stars = "XTR";
const NoFeatures: ShellFeatures = { rewarded: false, interstitial: false, payments: false, leaderboards: false };

/** The game runs in a frame of the storefront and asks it for everything through messages. */
export class EloraGamesPlatform extends PortalPlatform {
  public readonly name = "eloragames";

  private readonly waiting = new Map<number, Waiting>();
  private origin = AnyOrigin;
  private lastId = 0;
  private welcome: Welcome | undefined;
  private notifyHiding: () => void = () => undefined;

  public watchHiding(notify: () => void): void {
    this.notifyHiding = notify;
  }

  protected async start(): Promise<void> {
    if (window.parent === window) {
      return;
    }

    window.addEventListener("message", (event: MessageEvent) => this.receive(event));
    this.welcome = await this.request("init", { coins: true }) as Welcome;
  }

  protected features(): PortalFeatures {
    const { interstitial, rewarded } = this.offered();
    return { interstitial, rewarded, banner: false, mute: false };
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return this.ad("interstitial");
  }

  protected showRewarded(): Promise<AdOutcome> {
    return this.ad("rewarded");
  }

  protected loadData(): Promise<string> {
    return this.welcome === undefined ? super.loadData() : Promise.resolve(this.welcome.data);
  }

  protected saveData(data: string): Promise<unknown> {
    return this.welcome === undefined ? super.saveData(data) : this.request("save", data);
  }

  protected player(): PortalPlayer {
    return this.welcome === undefined ? Guest : { authorized: true, ...this.welcome.player };
  }

  protected language(): string {
    return this.welcome !== undefined && this.welcome.language.length > 0 ? this.welcome.language : super.language();
  }

  /** The storefront keeps its own loading scene above the game until it hears this. */
  protected gameReady(): Promise<unknown> | void {
    return this.welcome === undefined ? undefined : this.request("ready");
  }

  protected hasLeaderboards(): boolean {
    return this.offered().leaderboards;
  }

  protected loadsEntries(): boolean {
    return this.hasLeaderboards();
  }

  protected setScore(id: string, score: number): Promise<unknown> {
    return this.request("score", { board: id, score });
  }

  protected async loadEntries(id: string): Promise<PortalEntry[]> {
    const { entries } = await this.request("rating", { board: id }) as { entries: RatingEntry[] };
    return entries.map(({ rank, score, name, photo, me }) => ({ rank, score, name, avatar: photo, isCurrentPlayer: me }));
  }

  protected hasPayments(): boolean {
    return this.offered().payments;
  }

  protected products(): Promise<PortalProduct[]> {
    const products = this.hasPayments() ? this.welcome?.products ?? [] : [];
    return Promise.resolve(products.map(({ id, stars, price = stars, currency = Stars, formatted = `${stars} Stars` }) => ({ id, price, currency, formatted })));
  }

  protected async purchases(): Promise<PortalPurchase[]> {
    if (this.welcome === undefined) {
      return [];
    }

    return (await this.request("purchases") as { purchases: PortalPurchase[] }).purchases;
  }

  protected purchase(id: string): Promise<PortalPurchase> {
    return this.request("purchase", { id }, NoTimeout) as Promise<PortalPurchase>;
  }

  protected consume(token: string): Promise<unknown> {
    return this.request("consume", { token });
  }

  private offered(): ShellFeatures {
    return this.welcome?.features ?? NoFeatures;
  }

  /** The player may watch an ad or pay for as long as they want, so these requests wait without a limit. */
  private async ad(kind: string): Promise<AdOutcome> {
    return this.welcome === undefined ? "notShown" : (await this.request("ad", { kind }, NoTimeout) as { result: AdOutcome }).result;
  }

  private request(method: string, data?: unknown, timeout = TimeoutMilliseconds): Promise<unknown> {
    const id = ++this.lastId;

    return new Promise((resolve, reject) => {
      const timer = timeout === NoTimeout ? undefined : window.setTimeout(() => {
        this.waiting.delete(id);
        reject(new BridgeError(ResultCode.Unavailable, `Elora Games did not answer to "${method}".`));
      }, timeout);

      const settle = (finish: () => void): void => {
        window.clearTimeout(timer);
        this.waiting.delete(id);
        finish();
      };

      this.waiting.set(id, {
        resolve: (value) => settle(() => resolve(value)),
        reject: (error) => settle(() => reject(error)),
      });
      window.parent.postMessage({ elora: Protocol, id, method, data }, this.origin);
    });
  }

  private receive(event: MessageEvent): void {
    const message = event.data as ShellMessage | null;

    if (event.source !== window.parent || message === null || typeof message !== "object" || message.elora !== Protocol) {
      return;
    }

    this.origin = event.origin;

    if (message.event === "pause" || message.event === "resume") {
      this.notifyPause(message.event === "pause");
    } else if (message.event === "closing") {
      this.notifyHiding();
    } else if (message.id !== undefined) {
      this.answer(this.waiting.get(message.id), message);
    }
  }

  private answer(waiting: Waiting | undefined, message: ShellMessage): void {
    if (message.error === undefined) {
      waiting?.resolve(message.result);
    } else {
      waiting?.reject(new BridgeError(ResultNames[message.error] ?? ResultCode.Unknown, message.error));
    }
  }
}
