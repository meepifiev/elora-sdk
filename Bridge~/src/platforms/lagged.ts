import { AdOutcome, Guest, PortalPlatform, PortalPlayer } from "../core/portal";
import { loadGlobal } from "../core/script";

interface LaggedSdk {
  init(developerId: string, publisherId: string): void;
  User: { get(callback: (response: { user?: { id?: number; name?: string; avatar?: string } }) => void): void };
  APIAds: { show(callback: () => void): void };
  GEvents: { reward(canShow: (success: boolean, show: () => void) => void, onReward: (success: boolean) => void): void };
  Scores: { save(params: { score: number; board: string }, callback: (response: { success: boolean; errormsg?: string }) => void): void };
}

const SdkUrl = "https://lagged.com/api/rev-share/lagged.js";

export class LaggedPlatform extends PortalPlatform {
  public readonly name = "lagged";

  private sdk!: LaggedSdk;
  private user: PortalPlayer = Guest;

  protected async start(): Promise<void> {
    const developerId = this.required("developerId");
    const publisherId = this.required("publisherId");
    this.sdk = await loadGlobal(SdkUrl, () => (window as unknown as { LaggedAPI?: LaggedSdk }).LaggedAPI);
    this.sdk.init(developerId, publisherId);

    await new Promise<void>((resolve) => {
      this.sdk.User.get((response) => {
        const user = response?.user;

        if (user !== undefined && typeof user.id === "number" && user.id > 0) {
          this.user = { authorized: true, id: String(user.id), name: user.name ?? "", avatar: user.avatar ?? "" };
        }

        resolve();
      });
    });
  }

  protected showInterstitial(): Promise<AdOutcome> {
    return new Promise((resolve) => this.sdk.APIAds.show(() => resolve("shown")));
  }

  protected showRewarded(): Promise<AdOutcome> {
    return new Promise((resolve) => {
      this.sdk.GEvents.reward(
        (success, show) => {
          if (success) {
            show();
          } else {
            resolve("notShown");
          }
        },
        (success) => resolve(success ? "rewarded" : "closed"),
      );
    });
  }

  protected player(): PortalPlayer {
    return this.user;
  }

  protected setScore(id: string, score: number): Promise<unknown> {
    return new Promise<void>((resolve, reject) => {
      this.sdk.Scores.save({ score, board: id }, (response) => {
        if (response.success) {
          resolve();
        } else {
          reject(new Error(response.errormsg ?? "Lagged did not save the score."));
        }
      });
    });
  }
}
