import { test } from "node:test";
import assert from "node:assert/strict";
import { build } from "esbuild";
import { fileURLToPath } from "node:url";
import path from "node:path";

const root = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const Stale = ["PokiSDK", "CrazyGames", "gdsdk", "GD_OPTIONS", "LaggedAPI", "y8", "$msstart", "funmax", "adsbygoogle", "FBInstant", "bridge", "onScript", "ELORASDK_PAGE"];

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
