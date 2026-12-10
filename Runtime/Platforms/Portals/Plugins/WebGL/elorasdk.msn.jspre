(() => {
  var __defProp = Object.defineProperty;
  var __getOwnPropSymbols = Object.getOwnPropertySymbols;
  var __hasOwnProp = Object.prototype.hasOwnProperty;
  var __propIsEnum = Object.prototype.propertyIsEnumerable;
  var __defNormalProp = (obj, key, value) => key in obj ? __defProp(obj, key, { enumerable: true, configurable: true, writable: true, value }) : obj[key] = value;
  var __spreadValues = (a, b) => {
    for (var prop in b || (b = {}))
      if (__hasOwnProp.call(b, prop))
        __defNormalProp(a, prop, b[prop]);
    if (__getOwnPropSymbols)
      for (var prop of __getOwnPropSymbols(b)) {
        if (__propIsEnum.call(b, prop))
          __defNormalProp(a, prop, b[prop]);
      }
    return a;
  };

  // src/core/invoker.ts
  var CallbackInvoker = class {
    constructor() {
      this.pointer = 0;
    }
    get isRegistered() {
      return this.pointer !== 0;
    }
    register(pointer) {
      this.pointer = pointer;
    }
    invoke(requestId, code, payload) {
      const size = lengthBytesUTF8(payload) + 1;
      const buffer = _malloc(size);
      stringToUTF8(payload, buffer, size);
      try {
        const entry = this.resolve();
        entry(requestId, code, buffer);
      } finally {
        _free(buffer);
      }
    }
    resolve() {
      if (typeof getWasmTableEntry === "function") {
        const entry = getWasmTableEntry(this.pointer);
        if (entry !== void 0) {
          return entry;
        }
      }
      if (typeof wasmTable !== "undefined" && wasmTable !== void 0) {
        const entry = wasmTable.get(this.pointer);
        if (entry !== void 0) {
          return entry;
        }
      }
      const dynamic = Module["dynCall_viii"];
      if (typeof dynamic === "function") {
        const pointer2 = this.pointer;
        return (requestId, code, payloadPointer) => dynamic(pointer2, requestId, code, payloadPointer);
      }
      const pointer = this.pointer;
      return (requestId, code, payloadPointer) => dynCall("viii", pointer, [requestId, code, payloadPointer]);
    }
  };

  // src/core/types.ts
  var ResultCode = {
    Ok: 0,
    Unavailable: 1,
    InvalidParameters: 2,
    SizeLimit: 3,
    Cancelled: 4,
    Unknown: 5,
    UnknownAction: 6
  };
  var EventCode = {
    Pause: 1,
    Resume: 2,
    MuteChanged: 3,
    FocusChanged: 4,
    PageHiding: 5
  };
  var ResultNames = {
    unavailable: ResultCode.Unavailable,
    invalidParameters: ResultCode.InvalidParameters,
    cancelled: ResultCode.Cancelled
  };
  var BridgeError = class extends Error {
    constructor(code, message) {
      super(message);
      this.code = code;
    }
  };

  // src/core/bridge.ts
  var Bridge = class {
    constructor(platform) {
      this.available = true;
      this.invoker = new CallbackInvoker();
      this.queued = [];
      this.platform = platform;
    }
    register(pointer) {
      this.invoker.register(pointer);
      while (this.queued.length > 0) {
        const message = this.queued.shift();
        this.deliver(message.requestId, message.code, message.payload);
      }
    }
    call(moduleName, action, payloadText, requestId) {
      let result;
      try {
        const handler = this.actionHandler(moduleName, action);
        result = handler(this.parse(payloadText));
      } catch (error) {
        this.fail(requestId, error);
        return;
      }
      Promise.resolve(result).then((value) => this.emit(requestId, ResultCode.Ok, value)).catch((error) => this.fail(requestId, error));
    }
    query(moduleName, action, payloadText) {
      var _a;
      try {
        const adapter = this.platform.modules[moduleName];
        const handler = (_a = adapter == null ? void 0 : adapter.queries) == null ? void 0 : _a[action];
        if (handler === void 0) {
          throw new BridgeError(ResultCode.UnknownAction, `${moduleName}.${action}`);
        }
        return this.serialize({ code: ResultCode.Ok, value: handler(this.parse(payloadText)) });
      } catch (error) {
        const bridgeError = this.toBridgeError(error);
        return this.serialize({ code: bridgeError.code, message: bridgeError.message });
      }
    }
    event(code, payload) {
      this.emit(0, code, payload);
    }
    actionHandler(moduleName, action) {
      var _a;
      const adapter = this.platform.modules[moduleName];
      const handler = (_a = adapter == null ? void 0 : adapter.actions[action]) != null ? _a : this.extensionHandler(moduleName, action);
      if (handler === void 0) {
        throw new BridgeError(ResultCode.UnknownAction, `${moduleName}.${action}`);
      }
      return handler;
    }
    extensionHandler(moduleName, action) {
      var _a, _b;
      const extension = (_a = Module.EloraSDKExtensions) == null ? void 0 : _a[moduleName];
      const handler = (_b = extension == null ? void 0 : extension.actions) == null ? void 0 : _b[action];
      if (handler === void 0) {
        return void 0;
      }
      return (payload) => {
        var _a2, _b2;
        return Promise.resolve((_b2 = (_a2 = this.platform).whenReady) == null ? void 0 : _b2.call(_a2)).then(() => handler(payload));
      };
    }
    emit(requestId, code, value) {
      this.deliver(requestId, code, this.serialize(value === void 0 ? {} : value));
    }
    fail(requestId, error) {
      const bridgeError = this.toBridgeError(error);
      this.deliver(requestId, bridgeError.code, this.serialize({ message: bridgeError.message }));
    }
    deliver(requestId, code, payload) {
      if (this.invoker.isRegistered === false) {
        this.queued.push({ requestId, code, payload });
        return;
      }
      try {
        this.invoker.invoke(requestId, code, payload);
      } catch (error) {
        console.error("[Elora SDK] Failed to deliver a message to the game.", error);
      }
    }
    parse(payloadText) {
      if (payloadText === void 0 || payloadText === null || payloadText === "") {
        return {};
      }
      const parsed = JSON.parse(payloadText);
      if (parsed !== null && typeof parsed === "object" && Array.isArray(parsed) === false) {
        return parsed;
      }
      throw new BridgeError(ResultCode.InvalidParameters, "Payload must be a JSON object.");
    }
    serialize(value) {
      try {
        return JSON.stringify(value === void 0 ? {} : value);
      } catch (e) {
        return "{}";
      }
    }
    toBridgeError(error) {
      if (error instanceof BridgeError) {
        return error;
      }
      const message = error instanceof Error ? error.message : String(error);
      const named = error == null ? void 0 : error.result;
      const code = typeof named === "string" ? ResultNames[named] : void 0;
      return new BridgeError(code != null ? code : ResultCode.Unknown, message);
    }
  };
  function watchPageHiding(bridge, platform) {
    if (typeof document === "undefined" || typeof window === "undefined") {
      return;
    }
    const notify = () => bridge.event(EventCode.PageHiding, {});
    window.addEventListener("pagehide", notify);
    if (platform.watchHiding !== void 0) {
      platform.watchHiding(notify);
    }
  }
  function install(platform) {
    var _a;
    const bridge = new Bridge(platform);
    platform.bind((code, payload) => bridge.event(code, payload));
    watchPageHiding(bridge, platform);
    Module.EloraSDKBridges = (_a = Module.EloraSDKBridges) != null ? _a : {};
    Module.EloraSDKBridges[platform.name] = bridge;
    return bridge;
  }

  // src/core/continuePrompt.ts
  var OverlayId = "elorasdk-continue-prompt";
  var Messages = {
    en: "Click this area to continue.",
    ru: "\u0427\u0442\u043E\u0431\u044B \u043F\u0440\u043E\u0434\u043E\u043B\u0436\u0438\u0442\u044C, \u043D\u0430\u0436\u043C\u0438 \u043D\u0430 \u044D\u0442\u0443 \u043E\u0431\u043B\u0430\u0441\u0442\u044C.",
    tr: "Devam etmek i\xE7in bu alana t\u0131kla."
  };
  function showContinuePrompt(languageCode) {
    return new Promise((resolve) => {
      var _a;
      const existing = document.getElementById(OverlayId);
      if (existing !== null) {
        existing.remove();
      }
      const overlay = document.createElement("div");
      overlay.id = OverlayId;
      overlay.setAttribute("role", "button");
      overlay.tabIndex = 0;
      overlay.style.cssText = "position:fixed;inset:0;display:flex;align-items:center;justify-content:center;background:rgba(0,0,0,0.3);color:#F2F2F3;font:500 clamp(18px,3vw,32px) Inter,system-ui,sans-serif;text-align:center;cursor:pointer;z-index:2147483647;user-select:none;";
      overlay.textContent = (_a = Messages[languageCode]) != null ? _a : Messages.en;
      const close = () => {
        overlay.remove();
        window.focus();
        resolve();
      };
      overlay.addEventListener("click", close);
      overlay.addEventListener("keydown", (event) => {
        if (event.key === "Enter" || event.key === " ") {
          event.preventDefault();
          close();
        }
      });
      document.body.appendChild(overlay);
      overlay.focus();
    });
  }

  // src/core/portal.ts
  var Guest = { authorized: false, id: "", name: "", avatar: "" };
  var SaveKey = "elorasdk";
  var BannerId = "elorasdk-banner";
  var PortalPlatform = class {
    constructor() {
      this.settings = {};
      this.emitter = () => void 0;
      this.started = null;
      this.modules = {
        platform: {
          actions: {
            initialize: (payload) => this.initialize(payload),
            description: () => this.ready().then(() => this.describe()),
            continuePrompt: (payload) => showContinuePrompt(this.text(payload, "language", "en"))
          }
        },
        ads: {
          actions: {
            initialize: () => this.ready().then(() => this.features()),
            showInterstitial: () => this.ready().then(() => this.showInterstitial()).then((result) => ({ result })),
            showRewarded: (payload) => this.ready().then(() => this.showRewarded(this.text(payload, "rewardId"))).then((result) => ({ result })),
            showBanner: () => this.ready().then(() => this.showBanner()).then((visible) => ({ visible })),
            hideBanner: () => this.ready().then(() => this.hideBanner()).then(() => ({}))
          }
        },
        data: {
          actions: {
            load: () => this.ready().then(() => this.loadData()).then((data) => data.length > 0 ? { result: "loaded", data } : { result: "empty", data: "" }),
            save: (payload) => this.ready().then(() => this.saveData(this.text(payload, "data"))).then(() => ({ saved: true }))
          }
        },
        player: {
          actions: {
            profile: () => this.ready().then(() => this.player()),
            authorize: () => this.ready().then(() => this.authorize()).catch(() => void 0).then(() => this.player())
          }
        },
        leaderboards: {
          actions: {
            initialize: () => this.ready().then(() => ({ load: this.loadsEntries(), supported: this.hasLeaderboards() })),
            setScore: (payload) => this.ready().then(() => {
              var _a;
              return this.setScore(this.text(payload, "id"), Number((_a = payload.score) != null ? _a : 0));
            }).then(() => ({})),
            playerEntry: (payload) => this.entries(payload).then((entries) => this.currentEntry(entries)),
            load: (payload) => this.entries(payload).then((entries) => {
              var _a, _b;
              return { entries, currentRank: (_b = (_a = entries.find((entry) => entry.isCurrentPlayer)) == null ? void 0 : _a.rank) != null ? _b : 0 };
            })
          }
        },
        payments: {
          actions: {
            initialize: () => this.ready().then(() => Promise.all([this.products(), this.purchases()])).then(([products, purchases]) => ({ products, purchases, supported: this.hasPayments() })),
            purchase: (payload) => this.ready().then(() => this.purchase(this.text(payload, "id"))).catch((error) => {
              throw this.cancelled(error);
            }),
            consume: (payload) => this.ready().then(() => this.consume(this.text(payload, "token"))).then(() => ({ consumed: true })),
            refresh: () => this.ready().then(() => this.purchases()).then((purchases) => ({ purchases }))
          }
        },
        gameplay: {
          actions: {
            ready: () => this.ready().then(() => this.gameReady()).then(() => ({})),
            start: () => this.ready().then(() => this.gameplayStart()).then(() => ({})),
            stop: () => this.ready().then(() => this.gameplayStop()).then(() => ({}))
          }
        }
      };
    }
    whenReady() {
      return this.ready();
    }
    bind(emit) {
      this.emitter = emit;
    }
    features() {
      return { interstitial: true, rewarded: true, banner: false, mute: false };
    }
    showInterstitial() {
      return Promise.resolve("notShown");
    }
    showRewarded(_rewardId) {
      return Promise.resolve("notShown");
    }
    showBanner() {
      return Promise.resolve(false);
    }
    hideBanner() {
      this.removeBanner();
    }
    loadData() {
      return Promise.resolve(this.localData());
    }
    saveData(data) {
      window.localStorage.setItem(this.saveKey(), data);
      return Promise.resolve();
    }
    player() {
      return Guest;
    }
    authorize() {
      return Promise.resolve();
    }
    hasLeaderboards() {
      return true;
    }
    hasPayments() {
      return true;
    }
    loadsEntries() {
      return false;
    }
    setScore(_id, _score) {
      return Promise.reject(this.unavailable("Leaderboards"));
    }
    loadEntries(_id) {
      return Promise.resolve([]);
    }
    products() {
      return Promise.resolve([]);
    }
    purchases() {
      return Promise.resolve([]);
    }
    purchase(_id) {
      return Promise.reject(this.unavailable("Purchases"));
    }
    consume(_token) {
      return Promise.reject(this.unavailable("Purchases"));
    }
    gameReady() {
      return void 0;
    }
    gameplayStart() {
      return void 0;
    }
    gameplayStop() {
      return void 0;
    }
    appId() {
      return "";
    }
    language() {
      return typeof navigator !== "undefined" && typeof navigator.language === "string" ? navigator.language : "";
    }
    muted() {
      return false;
    }
    deviceType() {
      const userAgent = navigator.userAgent.toLowerCase();
      if (/ipad|tablet/.test(userAgent)) {
        return "tablet";
      }
      return /mobile|android|iphone/.test(userAgent) ? "mobile" : "desktop";
    }
    saveKey() {
      return SaveKey;
    }
    localData() {
      var _a;
      return (_a = window.localStorage.getItem(this.saveKey())) != null ? _a : "";
    }
    setting(key) {
      return this.text(this.settings, key);
    }
    required(key) {
      const value = this.setting(key);
      if (value.length === 0) {
        throw new BridgeError(ResultCode.InvalidParameters, `${this.name}: "${key}" is not set in the platform settings.`);
      }
      return value;
    }
    text(payload, key, fallback = "") {
      const value = payload[key];
      return typeof value === "string" ? value : fallback;
    }
    unavailable(what) {
      return new BridgeError(ResultCode.Unavailable, `${what} are not available on ${this.name}.`);
    }
    notifyPause(paused) {
      this.emitter(paused ? EventCode.Pause : EventCode.Resume, {});
    }
    notifyMute(muted) {
      this.emitter(EventCode.MuteChanged, { muted });
    }
    banner(width, height) {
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
    removeBanner() {
      var _a;
      (_a = document.getElementById(BannerId)) == null ? void 0 : _a.remove();
    }
    ready() {
      if (this.started === null) {
        this.started = this.start();
      }
      return this.started;
    }
    async initialize(payload) {
      this.settings = payload;
      await this.ready();
      return this.describe();
    }
    describe() {
      return {
        appId: this.appId(),
        deviceType: this.deviceType(),
        language: this.language(),
        muted: this.muted(),
        mute: this.features().mute
      };
    }
    entries(payload) {
      return this.ready().then(() => this.loadEntries(this.text(payload, "id")));
    }
    currentEntry(entries) {
      const current = entries.find((entry) => entry.isCurrentPlayer);
      return current === void 0 ? { found: false } : __spreadValues({ found: true }, current);
    }
    cancelled(error) {
      if (error instanceof BridgeError) {
        return error;
      }
      return new BridgeError(ResultCode.Cancelled, error instanceof Error ? error.message : String(error));
    }
  };

  // src/core/script.ts
  var pending = /* @__PURE__ */ new Map();
  var PollMilliseconds = 50;
  var GlobalTimeoutMilliseconds = 15e3;
  var FailedAttribute = "data-failed";
  function loadScript(url, attributes = {}) {
    const existing = pending.get(url);
    if (existing !== void 0) {
      return existing;
    }
    const promise = new Promise((resolve, reject) => {
      const script = document.createElement("script");
      script.src = url;
      script.async = true;
      Object.keys(attributes).forEach((name) => script.setAttribute(name, attributes[name]));
      script.onload = () => resolve();
      script.onerror = () => reject(new Error(`Failed to load ${url}`));
      document.head.appendChild(script);
    });
    pending.set(url, promise);
    return promise;
  }
  function loadGlobal(url, read) {
    const ready = read();
    if (ready !== void 0) {
      return Promise.resolve(ready);
    }
    const tag = document.querySelector(`script[src="${url}"]`);
    const loading = tag === null ? loadScript(url) : Promise.resolve();
    return loading.then(() => new Promise((resolve, reject) => {
      const started = Date.now();
      const poll = () => {
        const value = read();
        if (value !== void 0) {
          resolve(value);
          return;
        }
        if (tag !== null && tag.hasAttribute(FailedAttribute) || Date.now() - started > GlobalTimeoutMilliseconds) {
          reject(new Error(`Failed to load ${url}`));
          return;
        }
        window.setTimeout(poll, PollMilliseconds);
      };
      poll();
    }));
  }

  // src/platforms/msn.ts
  var SdkUrl = "https://assets.msn.com/staticsb/statics/latest/msstart-games-sdk/msstart-v1.0.0-rc.23.min.js";
  var BannerPlacement = "bottom:320x50";
  var MsnPlatform = class extends PortalPlatform {
    constructor() {
      super(...arguments);
      this.name = "msn";
      this.user = Guest;
      this.gameId = "";
    }
    async start() {
      this.gameId = this.required("gameId");
      this.sdk = await loadGlobal(SdkUrl, () => window.$msstart);
      this.applyUser(await this.sdk.getSignedInUserAsync().catch(() => null));
    }
    features() {
      return { interstitial: true, rewarded: true, banner: true, mute: false };
    }
    showInterstitial() {
      return this.show(false).then((ad) => ad.showAdsCompletedAsync.then(() => "shown", () => "shown"), () => "notShown");
    }
    showRewarded() {
      return this.show(true).then((ad) => ad.showAdsCompletedAsync.then(() => "rewarded", () => "closed"), () => "notShown");
    }
    showBanner() {
      return this.sdk.showDisplayAdsAsync([BannerPlacement]).then(() => true, () => false);
    }
    hideBanner() {
      return this.sdk.hideDisplayAdsAsync().catch(() => void 0);
    }
    loadData() {
      if (this.user.authorized === false) {
        return super.loadData();
      }
      return this.sdk.cloudSave.getDataAsync({ gameId: this.gameId }).then((data) => {
        const value = data == null ? void 0 : data[this.saveKey()];
        return typeof value === "string" && value.length > 0 ? value : this.localData();
      });
    }
    saveData(data) {
      return this.user.authorized ? this.sdk.cloudSave.saveDataAsync({ data: { [this.saveKey()]: data }, gameId: this.gameId }) : super.saveData(data);
    }
    player() {
      return this.user;
    }
    authorize() {
      return this.user.authorized ? Promise.resolve() : this.sdk.signInAsync().then((data) => this.applyUser(data));
    }
    setScore(_id, score) {
      return this.sdk.submitGameResultsAsync(score);
    }
    products() {
      return this.sdk.iap.getAllAddOnsAsync({ productId: this.gameId }).then((addOns) => (Array.isArray(addOns) ? addOns : []).map((addOn) => {
        var _a, _b, _c;
        const price = (_a = addOn.price) != null ? _a : {};
        const amount = Number((_b = price.listPrice) != null ? _b : 0);
        const currency = typeof price.currencyCode === "string" ? price.currencyCode : "";
        return { id: String((_c = addOn.productId) != null ? _c : ""), price: amount, currency, formatted: `${amount} ${currency}`.trim() };
      }), () => []);
    }
    purchases() {
      return this.sdk.iap.getAllPurchasesAsync({ productId: this.gameId }).then((result) => {
        var _a;
        return ((_a = result.receipts) != null ? _a : []).map((receipt) => {
          var _a2;
          return this.owned(String((_a2 = receipt.productId) != null ? _a2 : ""));
        });
      }, () => []);
    }
    async purchase(id) {
      var _a;
      await this.authorize();
      const result = await this.sdk.iap.purchaseAsync({ productId: id });
      if (result.code === "IAP_PURCHASE_FAILURE") {
        throw new Error((_a = result.description) != null ? _a : result.code);
      }
      return this.owned(id);
    }
    async consume(token) {
      var _a;
      const result = await this.sdk.iap.consumeAsync({ productId: token });
      if (result.code === "IAP_CONSUME_FAILURE") {
        throw new Error((_a = result.description) != null ? _a : result.code);
      }
      return result;
    }
    appId() {
      return this.gameId;
    }
    show(rewarded) {
      return this.sdk.loadAdsAsync({ isRewardedAd: rewarded, canBackfill: false }).then((ad) => this.sdk.showAdsAsync(ad.instanceId));
    }
    owned(productId) {
      return { productId, token: productId };
    }
    applyUser(data) {
      var _a, _b;
      if (data === null) {
        return;
      }
      const profile = (_a = data.playerInformation) != null ? _a : data;
      const id = (_b = profile.playerId) != null ? _b : profile.publisherPlayerId;
      this.user = { authorized: true, id: typeof id === "string" ? id : "", name: typeof profile.playerDisplayName === "string" ? profile.playerDisplayName : "", avatar: typeof profile.userAvatarUrl === "string" ? profile.userAvatarUrl : "" };
    }
  };

  // <stdin>
  install(new MsnPlatform());
})();
