import { test } from "node:test";
import assert from "node:assert/strict";
import { build } from "esbuild";
import { fileURLToPath } from "node:url";
import path from "node:path";

const root = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const Stale = ["PokiSDK", "CrazyGames", "gdsdk", "GD_OPTIONS", "LaggedAPI", "y8", "$msstart", "funmax", "adsbygoogle", "FBInstant", "bridge", "onScript", "ELORASDK_PAGE", "Telegram", "Adsgram", "TMAds"];

async function load(name, className) {
  const result = await build({
    stdin: { contents: `export { ${className} as Platform } from "./src/platforms/${name}";`, resolveDir: root, loader: "ts" },
    bundle: true,
    format: "esm",
    write: false,
    logLevel: "silent",
  });

  return (await import(`data:text/javascript;base64,${Buffer.from(result.outputFiles[0].text).toString("base64")}`)).Platform;
}

function page(globals) {
  const storage = new Map();
  const scripts = [];

  for (const name of Stale) {
    delete globalThis[name];
  }

  Object.defineProperty(globalThis, "navigator", { value: { userAgent: "Mozilla/5.0 (Macintosh)", language: "en-US" }, configurable: true, writable: true });
  globalThis.document = {
    head: { appendChild: (script) => { scripts.push(script); queueMicrotask(() => { globals.onScript?.(script); script.onload?.(); }); } },
    body: { appendChild: () => undefined },
    createElement: () => ({ style: {}, setAttribute() {}, remove() {} }),
    querySelector: () => null,
    getElementById: () => null,
  };
  globalThis.window = Object.assign(globalThis, {
    localStorage: { getItem: (key) => storage.get(key) ?? null, setItem: (key, value) => storage.set(key, value) },
  }, globals);

  return { storage, scripts };
}

async function run(platform, moduleName, action, payload = {}) {
  return platform.modules[moduleName].actions[action](payload);
}

test("poki: ads, events and local saves", async () => {
  const calls = [];
  page({
    PokiSDK: {
      init: async () => calls.push("init"),
      gameLoadingFinished: () => calls.push("loaded"),
      gameplayStart: () => calls.push("start"),
      gameplayStop: () => calls.push("stop"),
      commercialBreak: async (onStart) => onStart(),
      rewardedBreak: async (onStart) => { onStart(); return true; },
    },
  });
  const platform = new (await load("poki", "PokiPlatform"))();
  platform.bind(() => undefined);

  const info = await run(platform, "platform", "initialize");
  assert.equal(info.deviceType, "desktop");
  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: true, rewarded: true, banner: false, mute: false });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "rewarded" });
  assert.deepEqual(await run(platform, "data", "load"), { result: "empty", data: "" });
  await run(platform, "data", "save", { data: "{\"a\":1}" });
  assert.deepEqual(await run(platform, "data", "load"), { result: "loaded", data: "{\"a\":1}" });
  await run(platform, "gameplay", "ready");
  await run(platform, "gameplay", "start");
  await run(platform, "gameplay", "stop");
  assert.deepEqual(calls, ["init", "loaded", "start", "stop"]);
  assert.deepEqual(await run(platform, "player", "profile"), { authorized: false, id: "", name: "", avatar: "" });
});

test("crazygames: account, cloud data and mute events", async () => {
  const data = new Map();
  const events = [];
  let listener = null;
  page({
    CrazyGames: {
      SDK: {
        init: async () => undefined,
        user: {
          isUserAccountAvailable: true,
          systemInfo: { locale: "ru-RU", device: { type: "mobile" } },
          getUser: async () => ({ username: "player", profilePictureUrl: "https://example.test/a.png" }),
          showAuthPrompt: async () => undefined,
        },
        data: { getItem: (key) => data.get(key) ?? null, setItem: (key, value) => data.set(key, value) },
        banner: { requestResponsiveBanner: async () => undefined, clearAllBanners: () => undefined },
        ad: { requestAd: (type, callbacks) => (type === "rewarded" ? callbacks.adFinished() : callbacks.adError("no fill")) },
        game: { loadingStart() {}, loadingStop() {}, gameplayStart() {}, gameplayStop() {}, settings: { muteAudio: true }, addSettingsChangeListener: (value) => { listener = value; } },
      },
    },
  });
  const platform = new (await load("crazygames", "CrazyGamesPlatform"))();
  platform.bind((code, payload) => events.push([code, payload]));

  assert.deepEqual(await run(platform, "platform", "initialize"), { appId: "", deviceType: "mobile", language: "ru-RU", muted: true, mute: true });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "notShown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
  await run(platform, "data", "save", { data: "save" });
  assert.equal(data.get("elorasdk"), "save");
  assert.deepEqual(await run(platform, "player", "profile"), { authorized: true, id: "player", name: "player", avatar: "https://example.test/a.png" });
  listener({ muteAudio: false });
  assert.deepEqual(events, [[3, { muted: false }]]);
});

test("gamedistribution: needs a game id and follows SDK events", async () => {
  page({});
  const Platform = await load("gamedistribution", "GameDistributionPlatform");
  await assert.rejects(run(new Platform(), "platform", "initialize", {}), /gameId/);

  page({
    onScript: () => {
      globalThis.gdsdk = {
        preloadAd: async () => undefined,
        showAd: async (type) => {
          globalThis.GD_OPTIONS.onEvent({ name: "SDK_GAME_PAUSE" });

          if (type === "rewarded") {
            globalThis.GD_OPTIONS.onEvent({ name: "SDK_REWARDED_WATCH_COMPLETE" });
          }
        },
      };
      globalThis.GD_OPTIONS.onEvent({ name: "SDK_READY" });
    },
  });
  const platform = new Platform();
  platform.bind(() => undefined);
  assert.equal((await run(platform, "platform", "initialize", { gameId: "abc" })).appId, "abc");
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
});

test("lagged: player, reward flow and score", async () => {
  const saved = [];
  page({
    LaggedAPI: {
      init: () => undefined,
      User: { get: (callback) => callback({ user: { id: 7, name: "Lag", avatar: "" } }) },
      APIAds: { show: (callback) => callback() },
      GEvents: { reward: (canShow, onReward) => canShow(true, () => onReward(true)) },
      Scores: { save: (params, callback) => { saved.push(params); callback({ success: true }); } },
    },
  });
  const platform = new (await load("lagged", "LaggedPlatform"))();
  platform.bind(() => undefined);
  await run(platform, "platform", "initialize", { developerId: "dev", publisherId: "pub" });
  assert.deepEqual(await run(platform, "player", "profile"), { authorized: true, id: "7", name: "Lag", avatar: "" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
  await run(platform, "leaderboards", "setScore", { id: "board", score: 12 });
  assert.deepEqual(saved, [{ score: 12, board: "board" }]);
  assert.deepEqual(await run(platform, "leaderboards", "initialize"), { load: false, supported: true });
});

test("y8: leaderboards and guest saves", async () => {
  page({
    y8: {
      sdk: () => ({
        init: async () => undefined,
        onAuth: () => undefined,
        login: async () => undefined,
        getPlatformLocale: async () => "es",
        showAd: async (options) => { options.beforeAd?.(); options.beforeReward?.(() => undefined); options.adViewed?.(); },
        requestBanner: async () => undefined,
        clearBanner: () => undefined,
        saveLeaderboardScore: async () => undefined,
        getLeaderboardScores: async () => ({ items: [{ playerid: "1", playername: "A", points: 5, rank: 1 }] }),
        saveData: async () => undefined,
        loadData: async () => null,
      }),
    },
  });
  const platform = new (await load("y8", "Y8Platform"))();
  platform.bind(() => undefined);
  assert.equal((await run(platform, "platform", "initialize", { appId: "app", gameId: "game" })).language, "es");
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
  assert.deepEqual(await run(platform, "leaderboards", "load", { id: "main" }), { entries: [{ rank: 1, score: 5, name: "A", avatar: "", isCurrentPlayer: false }], currentRank: 0 });
  assert.deepEqual(await run(platform, "leaderboards", "playerEntry", { id: "main" }), { found: false });
  await assert.rejects(run(platform, "leaderboards", "setScore", { id: "main", score: 1 }));
});

test("msn: cloud saves, ads and purchases", async () => {
  let cloud = {};
  page({
    $msstart: {
      getSignedInUserAsync: async () => ({ playerInformation: { playerId: "p1", playerDisplayName: "Ms" } }),
      signInAsync: async () => ({}),
      cloudSave: { saveDataAsync: async ({ data }) => { cloud = data; }, getDataAsync: async () => cloud },
      submitGameResultsAsync: async () => undefined,
      showDisplayAdsAsync: async () => undefined,
      hideDisplayAdsAsync: async () => undefined,
      loadAdsAsync: async () => ({ instanceId: "1" }),
      showAdsAsync: async () => ({ instanceId: "1", showAdsCompletedAsync: Promise.resolve() }),
      iap: {
        purchaseAsync: async () => ({}),
        consumeAsync: async () => ({ code: "IAP_CONSUME_FAILURE", description: "nope" }),
        getAllAddOnsAsync: async () => [{ productId: "coins", price: { listPrice: 1.5, currencyCode: "USD" } }],
        getAllPurchasesAsync: async () => ({ receipts: [{ productId: "coins" }] }),
      },
    },
  });
  const platform = new (await load("msn", "MsnPlatform"))();
  platform.bind(() => undefined);
  await run(platform, "platform", "initialize", { gameId: "g" });
  await run(platform, "data", "save", { data: "x" });
  assert.deepEqual(await run(platform, "data", "load"), { result: "loaded", data: "x" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
  assert.deepEqual(await run(platform, "payments", "initialize"), {
    products: [{ id: "coins", price: 1.5, currency: "USD", formatted: "1.5 USD" }],
    purchases: [{ productId: "coins", token: "coins" }],
    supported: true,
  });
  assert.deepEqual(await run(platform, "payments", "purchase", { id: "coins" }), { productId: "coins", token: "coins" });
  await assert.rejects(run(platform, "payments", "consume", { token: "coins" }), /nope/);
});

test("xiaomi: ad breaks through AdSense", async () => {
  const marks = [];
  const { scripts } = page({
    funmax: { loadStart: () => marks.push("start"), loadReady: () => marks.push("ready") },
    adsbygoogle: {
      push: (config) => {
        if (config.type === "reward") {
          config.beforeReward(() => undefined);
          config.adViewed();
        }

        config.adBreakDone?.({ breakStatus: "viewed" });
      },
    },
  });
  const platform = new (await load("xiaomi", "XiaomiPlatform"))();
  platform.bind(() => undefined);
  await run(platform, "platform", "initialize", { adSenseId: "ca-pub-1", testMode: true });
  assert.equal(scripts.length, 1);
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
  await run(platform, "gameplay", "ready");
  assert.deepEqual(marks, ["start", "ready"]);
});

test("facebook: placements decide what is supported", async () => {
  const stored = {};
  let started = 0;
  page({
    FBInstant: {
      initializeAsync: async () => undefined,
      setLoadingProgress: () => undefined,
      startGameAsync: async () => { started++; },
      getLocale: () => "pt_BR",
      getPlatform: () => "WEB",
      getSupportedAPIs: () => ["payments.purchaseAsync"],
      onPause: () => undefined,
      player: { getID: () => "42", getName: () => "Fb", getPhoto: () => null, getDataAsync: async () => stored, setDataAsync: async (data) => Object.assign(stored, data) },
      tournament: { postScoreAsync: async () => undefined },
      loadBannerAdAsync: async () => undefined,
      hideBannerAdAsync: async () => undefined,
      getInterstitialAdAsync: async () => ({ loadAsync: async () => undefined, showAsync: async () => undefined }),
      getRewardedVideoAsync: async () => ({ loadAsync: async () => undefined, showAsync: async () => { throw { code: "USER_INPUT" }; } }),
      payments: {
        onReady: (callback) => callback(),
        getCatalogAsync: async () => [{ productID: "gems", price: "$1", priceCurrencyCode: "USD", priceAmount: 1 }],
        getPurchasesAsync: async () => [],
        purchaseAsync: async () => ({ productID: "gems", purchaseToken: "t1" }),
        consumePurchaseAsync: async () => undefined,
      },
    },
  });
  const platform = new (await load("facebook", "FacebookPlatform"))();
  platform.bind(() => undefined);
  const info = await run(platform, "platform", "initialize", { interstitialPlacementId: "i", rewardedPlacementId: "r", bannerPlacementId: "" });
  assert.equal(info.language, "pt_BR");
  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: true, rewarded: true, banner: false, mute: false });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "closed" });
  await run(platform, "data", "save", { data: "fb" });
  assert.deepEqual(await run(platform, "data", "load"), { result: "loaded", data: "fb" });
  assert.deepEqual(await run(platform, "payments", "purchase", { id: "gems" }), { productId: "gems", token: "t1" });
  await run(platform, "gameplay", "ready");
  await run(platform, "gameplay", "ready");
  assert.equal(started, 1);
});

test("playgama: ad states map to results", async () => {
  const listeners = {};
  const messages = [];
  const emit = (event, state) => (listeners[event] ?? []).slice().forEach((listener) => listener(state));
  page({
    bridge: {
      initialize: async () => undefined,
      platform: { id: "playgama", language: "tr", isAudioEnabled: true, sendMessage: async (message) => messages.push(message), on: () => undefined },
      device: { type: "tablet" },
      player: { isAuthorized: false, id: null, name: null, photos: [], authorize: async () => undefined },
      storage: { get: async () => null, set: async () => undefined },
      advertisement: {
        isInterstitialSupported: true,
        isRewardedSupported: true,
        isBannerSupported: false,
        showInterstitial: () => { emit("interstitial_state_changed", "loading"); emit("interstitial_state_changed", "failed"); },
        showRewarded: () => { emit("rewarded_state_changed", "opened"); emit("rewarded_state_changed", "rewarded"); emit("rewarded_state_changed", "closed"); },
        showBanner: () => undefined,
        hideBanner: () => undefined,
        on: (event, listener) => { (listeners[event] = listeners[event] ?? []).push(listener); },
        off: (event, listener) => { listeners[event] = (listeners[event] ?? []).filter((item) => item !== listener); },
      },
      leaderboards: { type: "not_available", setScore: async () => undefined, getEntries: async () => [] },
      payments: { isSupported: false, getCatalog: async () => [], getPurchases: async () => [], purchase: async () => ({ id: "" }), consumePurchase: async () => undefined },
    },
  });
  const platform = new (await load("playgama", "PlaygamaPlatform"))();
  platform.bind(() => undefined);
  assert.deepEqual(await run(platform, "platform", "initialize"), { appId: "playgama", deviceType: "tablet", language: "tr", muted: false, mute: true });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "notShown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded"), { result: "rewarded" });
  assert.deepEqual(listeners.rewarded_state_changed, []);
  await run(platform, "gameplay", "ready");
  assert.deepEqual(messages, ["game_ready"]);
  assert.deepEqual(await run(platform, "leaderboards", "initialize"), { load: false, supported: false });
  assert.deepEqual(await run(platform, "payments", "initialize"), { products: [], purchases: [], supported: false });
  await assert.rejects(run(platform, "leaderboards", "setScore", { id: "a", score: 1 }));
  await assert.rejects(run(platform, "payments", "purchase", { id: "a" }));
});

test("playgama: reuses the initialization the page started", async () => {
  let initialized = 0;
  page({
    ELORASDK_PAGE: { playgamaReady: Promise.resolve() },
    bridge: {
      initialize: async () => { initialized++; },
      platform: { id: "playgama", language: "en", isAudioEnabled: false, sendMessage: async () => undefined, on: () => undefined },
      device: { type: "desktop" },
      player: { isAuthorized: false, id: null, name: null, photos: [], authorize: async () => undefined },
      storage: { get: async () => null, set: async () => undefined },
      advertisement: { isInterstitialSupported: false, isRewardedSupported: false, isBannerSupported: false, on: () => undefined, off: () => undefined },
      leaderboards: { type: "not_available" },
      payments: { isSupported: false },
    },
  });
  const platform = new (await load("playgama", "PlaygamaPlatform"))();
  platform.bind(() => undefined);
  assert.equal((await run(platform, "platform", "initialize")).muted, true);
  assert.equal(initialized, 0);
});

test("bridge: a module package can add its own actions", async () => {
  const result = await build({
    stdin: { contents: `export { Bridge } from "./src/core/bridge";`, resolveDir: root, loader: "ts" },
    bundle: true,
    format: "esm",
    write: false,
    logLevel: "silent",
  });
  const { Bridge } = await import(`data:text/javascript;base64,${Buffer.from(result.outputFiles[0].text).toString("base64")}`);
  const order = [];
  globalThis.Module = {
    EloraSDKExtensions: {
      shop: {
        actions: {
          buy: async (payload) => { order.push("buy"); return { id: payload.id }; },
          cancel: async () => { const error = new Error("closed"); error.result = "cancelled"; throw error; },
        },
      },
    },
  };
  const bridge = new Bridge({ name: "test", modules: {}, bind: () => undefined, whenReady: async () => { order.push("ready"); } });

  bridge.call("shop", "buy", JSON.stringify({ id: "coins" }), 1);
  bridge.call("shop", "cancel", "", 2);
  bridge.call("shop", "missing", "", 3);
  await new Promise((resolve) => setTimeout(resolve, 20));

  assert.deepEqual(order.slice(0, 2), ["ready", "ready"]);
  assert.ok(order.includes("buy"));
  assert.deepEqual(bridge.queued.map((message) => [message.requestId, message.code]).sort(), [[1, 0], [2, 4], [3, 6]]);
  assert.equal(bridge.queued.find((message) => message.requestId === 1).payload, JSON.stringify({ id: "coins" }));
  delete globalThis.Module;
});

test("yandex: saves of published games stay under their key", async () => {
  const stored = { jtlsdk: "{\"coins\":5}" };
  const asked = [];
  page({
    ELORASDK_PAGE: {
      ysdk: {
        on: () => undefined,
        getPlayer: async () => ({
          getData: async (keys) => { asked.push(...keys); return stored; },
          setData: async (data) => Object.assign(stored, data),
        }),
      },
    },
  });
  const Platform = await load("yandex", "YandexPlatform");
  const platform = new Platform();

  assert.deepEqual(await run(platform, "data", "load"), { result: "loaded", data: "{\"coins\":5}" });
  await run(platform, "data", "save", { data: "{\"coins\":6}" });
  assert.deepEqual(asked, ["jtlsdk"]);
  assert.deepEqual(stored, { jtlsdk: "{\"coins\":6}" });
});

function telegram(cloud, options = {}) {
  const calls = [];
  const handlers = {};
  const app = {
    initData: options.outside ? "" : "user=1",
    initDataUnsafe: options.outside ? {} : { user: { id: 77, first_name: "Иван", last_name: "Петров", username: "ivan", language_code: "ru", photo_url: "https://example.test/p.jpg" } },
    platform: options.client ?? "tdesktop",
    ready: () => calls.push("ready"),
    expand: () => calls.push("expand"),
    disableVerticalSwipes: () => calls.push("swipes"),
    isVersionAtLeast: (version) => Number(version) <= Number(options.version ?? "9.0"),
    onEvent: (name, handler) => { handlers[name] = handler; },
    CloudStorage: {
      setItem: (key, value, done) => {
        if (cloud.broken) {
          done("NETWORK");
          return;
        }

        cloud.items.set(key, value);
        cloud.writes.push(key);
        done(null, true);
      },
      getItem: (key, done) => (cloud.broken ? done("NETWORK") : done(null, cloud.items.get(key) ?? "")),
      getItems: (keys, done) => (cloud.broken ? done("NETWORK") : done(null, Object.fromEntries(keys.map((key) => [key, cloud.items.get(key) ?? ""])))),
    },
  };

  return { app, calls, handlers };
}

function cloudOf() {
  return { items: new Map(), writes: [], broken: false };
}

test("telegram: player, language and lifecycle", async () => {
  const cloud = cloudOf();
  const { app, calls, handlers } = telegram(cloud, { client: "ios" });
  const events = [];
  page({ Telegram: { WebApp: app } });
  const platform = new (await load("telegram", "TelegramPlatform"))();
  platform.bind((code) => events.push(code));

  const info = await run(platform, "platform", "initialize", {});
  assert.equal(info.language, "ru");
  assert.equal(info.deviceType, "mobile");
  assert.deepEqual(calls, ["ready", "expand", "swipes"]);
  assert.deepEqual(await run(platform, "player", "profile"), { authorized: true, id: "77", name: "Иван Петров", avatar: "https://example.test/p.jpg" });
  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: false, rewarded: false, banner: false, mute: false });
  assert.deepEqual(await run(platform, "leaderboards", "initialize"), { load: false, supported: false });
  handlers.deactivated();
  handlers.activated();
  assert.deepEqual(events, [1, 2]);
});

test("telegram: long saves are split across cloud records and read back on another device", async () => {
  const cloud = cloudOf();
  const Platform = await load("telegram", "TelegramPlatform");
  const data = JSON.stringify({ name: "Игрок 100%", notes: "ю".repeat(3000), level: 7 });

  page({ Telegram: { WebApp: telegram(cloud).app } });
  const first = new Platform();
  assert.deepEqual(await run(first, "data", "load"), { result: "empty", data: "" });
  await run(first, "data", "save", { data });
  assert.equal(cloud.items.get("elorasdk").split(".").slice(0, 2).join("."), "1.a");
  assert.equal(cloud.writes.at(-1), "elorasdk");
  assert.ok(cloud.writes.length > 3);

  for (const [key, value] of cloud.items) {
    assert.ok(value.length <= 4096, key);
    assert.ok(/^[\x20-\x7e]*$/.test(value), key);
  }

  await run(first, "data", "save", { data: data + " " });
  assert.equal(cloud.items.get("elorasdk").split(".").slice(0, 2).join("."), "1.b");
  assert.equal(cloud.items.get("elorasdk").split(".")[4], "2");

  const { storage } = page({ Telegram: { WebApp: telegram(cloud).app } });
  const second = new Platform();
  assert.deepEqual(await run(second, "data", "load"), { result: "loaded", data: data + " " });
  assert.equal(storage.get("elorasdk.77"), data + " ");
  assert.equal(storage.get("elorasdk.77.revision"), "2");
});

test("telegram: a save that did not reach the cloud stays on the device", async () => {
  const cloud = cloudOf();
  const Platform = await load("telegram", "TelegramPlatform");
  const { storage } = page({ Telegram: { WebApp: telegram(cloud).app } });
  const platform = new Platform();

  await run(platform, "data", "save", { data: "one" });
  cloud.broken = true;
  await assert.rejects(run(platform, "data", "save", { data: "two" }), /CloudStorage/);
  assert.equal(storage.get("elorasdk.77"), "two");

  const again = new Platform();
  assert.deepEqual(await run(again, "data", "load"), { result: "loaded", data: "two" });
  cloud.broken = false;
  await run(again, "data", "save", { data: "three" });
  assert.equal(cloud.items.get("elorasdk").split(".")[4], "3");

  page({ Telegram: { WebApp: telegram(cloud).app } });
  assert.deepEqual(await run(new Platform(), "data", "load"), { result: "loaded", data: "three" });
});

test("telegram: a cloud that does not answer is retried before falling back to the device", async () => {
  const cloud = cloudOf();
  cloud.items.set("elorasdk", "1.a.1.3.5");
  cloud.items.set("elorasdk_a_0", "old");
  cloud.broken = true;
  const Platform = await load("telegram", "TelegramPlatform");
  page({ Telegram: { WebApp: telegram(cloud).app } });
  const platform = new Platform();

  await assert.rejects(run(platform, "data", "load"), /CloudStorage/);
  await assert.rejects(run(platform, "data", "load"), /CloudStorage/);
  assert.deepEqual(await run(platform, "data", "load"), { result: "empty", data: "" });
  cloud.broken = false;
  await run(platform, "data", "save", { data: "fresh" });
  assert.equal(cloud.items.get("elorasdk"), "1.a.1.3.5");
});

test("telegram: outside the app saves stay in the browser", async () => {
  const cloud = cloudOf();
  const { app, calls } = telegram(cloud, { outside: true, version: "6.0" });
  const { storage } = page({ Telegram: { WebApp: app } });
  const platform = new (await load("telegram", "TelegramPlatform"))();

  assert.equal((await run(platform, "platform", "initialize", { rewardedBlockId: "123", interstitialBlockId: "int-456" })).language, "en-US");
  assert.deepEqual(calls, ["ready", "expand"]);
  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: false, rewarded: false, banner: false, mute: false });
  assert.deepEqual(await run(platform, "player", "profile"), { authorized: false, id: "", name: "", avatar: "" });
  await run(platform, "data", "save", { data: "local" });
  assert.equal(storage.get("elorasdk"), "local");
  assert.equal(cloud.items.size, 0);
  assert.deepEqual(await run(platform, "data", "load"), { result: "loaded", data: "local" });
});

test("telegram: too large a save is refused", async () => {
  const cloud = cloudOf();
  page({ Telegram: { WebApp: telegram(cloud).app } });
  const platform = new (await load("telegram", "TelegramPlatform"))();

  await assert.rejects(run(platform, "data", "save", { data: "x".repeat(4000 * 64 + 1) }), /limit is 64/);
  assert.equal(cloud.items.size, 0);
});

test("telegram: AdsGram blocks decide what is supported and how a show ended", async () => {
  const cloud = cloudOf();
  const blocks = [];
  let next = () => Promise.resolve({ done: true });
  page({
    Telegram: { WebApp: telegram(cloud).app },
    Adsgram: {
      init: ({ blockId }) => {
        const listeners = {};
        blocks.push({ blockId, listeners });
        return { addEventListener: (name, handler) => { listeners[name] = handler; }, show: () => next(listeners) };
      },
    },
  });
  const platform = new (await load("telegram", "TelegramPlatform"))();
  await run(platform, "platform", "initialize", { rewardedBlockId: "123", interstitialBlockId: "int-456" });

  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: true, rewarded: true, banner: false, mute: false });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  next = () => Promise.reject({ error: true });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "notShown" });

  next = (listeners) => { listeners.onStart(); listeners.onReward(); return Promise.resolve({ done: true }); };
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "rewarded" });
  next = (listeners) => { listeners.onStart(); return Promise.reject({ done: false }); };
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "closed" });
  next = () => Promise.reject({ error: true });
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "notShown" });

  assert.deepEqual(blocks.map((block) => block.blockId), ["int-456", "123"]);
  assert.ok(["onBannerNotFound", "onNonStopShow", "onTooLongSession"].every((name) => typeof blocks[0].listeners[name] === "function"));
});

test("telegram: the game still starts when the scripts do not load", async () => {
  const { scripts, storage } = page({});
  globalThis.document.querySelector = () => ({ hasAttribute: () => true });
  const platform = new (await load("telegram", "TelegramPlatform"))();
  await run(platform, "platform", "initialize", { rewardedBlockId: "123", interstitialBlockId: "" });

  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: false, rewarded: false, banner: false, mute: false });
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "notShown" });
  await run(platform, "data", "save", { data: "kept" });
  assert.equal(storage.get("elorasdk"), "kept");
  assert.equal(scripts.length, 0);

  page({ Telegram: { WebApp: telegram(cloudOf()).app } });
  globalThis.document.querySelector = () => ({ hasAttribute: () => true });
  const inside = new (await load("telegram", "TelegramPlatform"))();
  await run(inside, "platform", "initialize", { rewardedBlockId: "123", interstitialBlockId: "" });
  assert.deepEqual(await run(inside, "ads", "initialize"), { interstitial: false, rewarded: true, banner: false, mute: false });
  assert.deepEqual(await run(inside, "ads", "showRewarded", { rewardId: "coins" }), { result: "notShown" });
});

function tmads(log, state) {
  const callbacks = {};

  return {
    init: (key) => log.push(`tmads init ${key}`),
    addCallback: (name, handler) => { callbacks[name] = handler; },
    show: (position) => { log.push(`tmads banner ${position}`); queueMicrotask(() => callbacks[state.banner ? "onAdLoadSuccess" : "onAdLoadFail"]()); },
    hide: () => log.push("tmads hide"),
    checkInterstitialAd: () => { log.push("tmads check interstitial"); return state.fill ? Promise.resolve() : Promise.reject(); },
    showInterstitialAd: () => { log.push("tmads interstitial"); return Promise.resolve(); },
    checkRewardedAd: () => { log.push("tmads check rewarded"); return state.fill ? Promise.resolve() : Promise.reject(); },
    showRewardedAd: () => { log.push("tmads rewarded"); return state.watched ? Promise.resolve() : Promise.reject(); },
  };
}

function adsgram(log, state) {
  return {
    init: ({ blockId }) => {
      const listeners = {};
      return {
        addEventListener: (name, handler) => { listeners[name] = handler; },
        show: () => {
          log.push(`adsgram ${blockId}`);

          if (state.fill === false) {
            return Promise.reject({ error: true });
          }

          listeners.onStart();

          if (state.watched) {
            listeners.onReward();
            return Promise.resolve({ done: true });
          }

          return Promise.reject({ done: false });
        },
      };
    },
  };
}

test("telegram: TMAds alone gives interstitial, rewarded and a banner", async () => {
  const log = [];
  const state = { fill: true, watched: true, banner: true };
  page({ Telegram: { WebApp: telegram(cloudOf()).app }, TMAds: tmads(log, state) });
  const platform = new (await load("telegram", "TelegramPlatform"))();
  await run(platform, "platform", "initialize", { tmadsAppKey: "key" });

  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: true, rewarded: true, banner: true, mute: false });
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "rewarded" });
  state.watched = false;
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "closed" });
  state.fill = false;
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "notShown" });
  assert.deepEqual(await run(platform, "ads", "showBanner"), { visible: true });
  await run(platform, "ads", "hideBanner");
  state.banner = false;
  assert.deepEqual(await run(platform, "ads", "showBanner"), { visible: false });
  assert.equal(log.filter((entry) => entry === "tmads init key").length, 1);
  assert.deepEqual(log.slice(-4), ["tmads banner bottom", "tmads hide", "tmads banner bottom", "tmads hide"]);
});

test("telegram: the second network is asked only when the first has no ad", async () => {
  const log = [];
  const first = { fill: false, watched: true };
  const second = { fill: true, watched: true, banner: true };
  const settings = { rewardedBlockId: "123", interstitialBlockId: "int-456", tmadsAppKey: "key" };
  const Platform = await load("telegram", "TelegramPlatform");

  page({ Telegram: { WebApp: telegram(cloudOf()).app }, Adsgram: adsgram(log, first), TMAds: tmads(log, second) });
  const platform = new Platform();
  await run(platform, "platform", "initialize", settings);
  log.length = 0;

  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "rewarded" });
  assert.deepEqual(log, ["adsgram 123", "tmads check rewarded", "tmads rewarded"]);
  log.length = 0;
  assert.deepEqual(await run(platform, "ads", "showInterstitial"), { result: "shown" });
  assert.deepEqual(log, ["adsgram int-456", "tmads check interstitial", "tmads interstitial"]);

  first.fill = true;
  first.watched = false;
  log.length = 0;
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "closed" });
  assert.deepEqual(log, ["adsgram 123"]);
  second.fill = false;
  first.fill = false;
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "notShown" });

  page({ Telegram: { WebApp: telegram(cloudOf()).app }, Adsgram: adsgram(log, first), TMAds: tmads(log, second) });
  const reversed = new Platform();
  await run(reversed, "platform", "initialize", { ...settings, tmadsFirst: true });
  first.fill = true;
  first.watched = true;
  log.length = 0;
  assert.deepEqual(await run(reversed, "ads", "showRewarded", { rewardId: "coins" }), { result: "rewarded" });
  assert.deepEqual(log, ["tmads check rewarded", "adsgram 123"]);
});

function shell(welcome, options = {}) {
  const requests = [];
  let listener;
  const parent = {
    postMessage(message, target) {
      requests.push({ ...message, target });
      const answer = message.method === "init" ? { result: welcome } : options.refuse ? { error: options.refuse } : { result: options.answers?.[message.method] ?? {} };
      queueMicrotask(() => listener({ source: parent, origin: "https://shell.test", data: { elora: 1, id: message.id, ...answer } }));
    },
  };
  page({ parent, addEventListener: (name, handler) => { if (name === "message") { listener = handler; } } });
  return { requests, parent, say: (data, source = parent) => listener({ source, origin: "https://shell.test", data }) };
}

test("elora games: player, language and saves come from the storefront", async () => {
  const { requests } = shell({ player: { id: "p1", name: "Аня", avatar: "a.jpg" }, language: "ru", data: "{\"level\":3}" }, { answers: { purchases: { purchases: [] } } });
  const platform = new (await load("eloragames", "EloraGamesPlatform"))();
  platform.bind(() => undefined);

  assert.equal((await run(platform, "platform", "initialize")).language, "ru");
  assert.deepEqual(await run(platform, "player", "profile"), { authorized: true, id: "p1", name: "Аня", avatar: "a.jpg" });
  assert.deepEqual(await run(platform, "data", "load"), { result: "loaded", data: "{\"level\":3}" });
  assert.deepEqual(await run(platform, "data", "save", { data: "{\"level\":4}" }), { saved: true });
  await run(platform, "gameplay", "ready");
  assert.equal((await run(platform, "payments", "initialize")).supported, false);
  assert.equal((await run(platform, "leaderboards", "initialize")).supported, false);
  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: false, rewarded: false, banner: false, mute: false });
  assert.deepEqual(requests.map(({ method, data, target }) => [method, data, target]), [["init", { coins: true }, "*"], ["save", "{\"level\":4}", "https://shell.test"], ["ready", undefined, "https://shell.test"], ["purchases", undefined, "https://shell.test"]]);
});

test("elora games: ads, purchases and the rating go through the storefront", async () => {
  const purchase = { productId: "Money", token: "t1" };
  const answers = { ad: { result: "rewarded" }, purchase, purchases: { purchases: [purchase] }, rating: { entries: [{ rank: 1, score: 12, name: "Макс", photo: "m.jpg", me: false }, { rank: 2, score: 9, name: "Аня", photo: "", me: true }] } };
  const welcome = { player: { id: "p1", name: "Аня", avatar: "" }, language: "ru", data: "", products: [{ id: "Money", stars: 30 }, { id: "Pack", stars: 50, coins: 500, price: 500, currency: "COINS", formatted: "500 пиксов" }], purchases: [], features: { rewarded: true, interstitial: false, payments: true, leaderboards: true } };
  const Platform = await load("eloragames", "EloraGamesPlatform");
  const { requests } = shell(welcome, { answers });
  const platform = new Platform();

  assert.deepEqual(await run(platform, "ads", "initialize"), { interstitial: false, rewarded: true, banner: false, mute: false });
  assert.deepEqual(await run(platform, "ads", "showRewarded", { rewardId: "coins" }), { result: "rewarded" });
  assert.deepEqual(await run(platform, "payments", "initialize"), { products: [{ id: "Money", price: 30, currency: "XTR", formatted: "30 Stars" }, { id: "Pack", price: 500, currency: "COINS", formatted: "500 пиксов" }], purchases: [purchase], supported: true });
  assert.deepEqual(await run(platform, "payments", "purchase", { id: "Money" }), purchase);
  assert.deepEqual(await run(platform, "payments", "consume", { token: "t1" }), { consumed: true });
  assert.deepEqual(await run(platform, "leaderboards", "initialize"), { load: true, supported: true });
  await run(platform, "leaderboards", "setScore", { id: "levels", score: 9 });
  assert.deepEqual(await run(platform, "leaderboards", "playerEntry", { id: "levels" }), { found: true, rank: 2, score: 9, name: "Аня", avatar: "", isCurrentPlayer: true });
  assert.deepEqual(requests.slice(1).map(({ method, data }) => [method, data]), [["ad", { kind: "rewarded" }], ["purchases", undefined], ["purchase", { id: "Money" }], ["consume", { token: "t1" }], ["score", { board: "levels", score: 9 }], ["rating", { board: "levels" }]]);

  shell(welcome, { refuse: "cancelled" });
  await assert.rejects(run(new Platform(), "payments", "purchase", { id: "Money" }), (error) => error.code === 4);
});

test("elora games: pause, resume, closing and messages of strangers", async () => {
  const { say } = shell({ player: { id: "p1", name: "", avatar: "" }, language: "", data: "" });
  const platform = new (await load("eloragames", "EloraGamesPlatform"))();
  const events = [];
  platform.bind((code) => events.push(code));
  platform.watchHiding(() => events.push("hiding"));
  assert.equal((await run(platform, "platform", "initialize")).language, "en-US");
  assert.deepEqual(await run(platform, "data", "load"), { result: "empty", data: "" });

  say({ elora: 1, event: "pause" }, {});
  say(null);
  say({ event: "pause" });
  assert.deepEqual(events, []);
  say({ elora: 1, event: "pause" });
  say({ elora: 1, event: "resume" });
  say({ elora: 1, event: "closing" });
  assert.deepEqual(events, [1, 2, "hiding"]);
});

test("elora games: a refused save is an error, outside the storefront saves stay in the browser", async () => {
  const Platform = await load("eloragames", "EloraGamesPlatform");
  shell({ player: { id: "p1", name: "", avatar: "" }, language: "", data: "" }, { refuse: "invalidParameters" });
  await assert.rejects(run(new Platform(), "data", "save", { data: "{}" }), (error) => error.code === 2);

  const { storage } = page({});
  globalThis.parent = globalThis;
  const alone = new Platform();
  assert.equal((await run(alone, "player", "profile")).authorized, false);
  await run(alone, "data", "save", { data: "{\"a\":1}" });
  assert.equal(storage.get("elorasdk"), "{\"a\":1}");
  delete globalThis.parent;
});
