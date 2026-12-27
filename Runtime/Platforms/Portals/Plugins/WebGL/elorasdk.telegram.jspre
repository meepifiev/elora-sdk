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

  // src/platforms/telegram.ts
  var TelegramUrl = "https://telegram.org/js/telegram-web-app.js";
  var AdsgramUrl = "https://sad.adsgram.ai/js/sad.min.js";
  var TmadsUrl = "https://cdn.tmads.xyz/tmadsSdk.js";
  var AdLoadTimeoutMilliseconds = 8e3;
  var CloudVersion = "6.9";
  var SwipesVersion = "7.7";
  var CloudTimeoutMilliseconds = 1e4;
  var ChunkCharacters = 4e3;
  var MaximumChunks = 64;
  var ReadBatch = 16;
  var WriteBatch = 4;
  var LoadAttempts = 3;
  var HeadFormat = "1";
  var Slots = ["a", "b"];
  var SilencedEvents = ["onBannerNotFound", "onNonStopShow", "onTooLongSession"];
  var MobileClients = ["android", "android_x", "ios"];
  var TelegramPlatform = class extends PortalPlatform {
    constructor() {
      super(...arguments);
      this.name = "telegram";
      this.adsgram = Promise.resolve(void 0);
      this.tmads = Promise.resolve(void 0);
      this.adverts = {};
      this.bannerWatched = false;
      this.inside = false;
      this.revision = 0;
      this.slot = Slots[1];
      this.synced = false;
      this.failedLoads = 0;
    }
    async start() {
      const page = window;
      this.app = await loadGlobal(TelegramUrl, () => {
        var _a;
        return (_a = page.Telegram) == null ? void 0 : _a.WebApp;
      }).catch(() => void 0);
      if (this.app !== void 0) {
        this.prepare(this.app);
      }
      if (this.inside === false) {
        return;
      }
      const appKey = this.setting("tmadsAppKey");
      if (this.setting("rewardedBlockId").length > 0 || this.setting("interstitialBlockId").length > 0) {
        this.adsgram = loadGlobal(AdsgramUrl, () => page.Adsgram).catch(() => void 0);
      }
      if (appKey.length > 0) {
        this.tmads = loadGlobal(TmadsUrl, () => page.TMAds).then((sdk) => {
          sdk.init(appKey);
          return sdk;
        }).catch(() => void 0);
      }
    }
    features() {
      const tmads = this.inside && this.setting("tmadsAppKey").length > 0;
      return {
        interstitial: tmads || this.inside && this.setting("interstitialBlockId").length > 0,
        rewarded: tmads || this.inside && this.setting("rewardedBlockId").length > 0,
        banner: tmads,
        mute: false
      };
    }
    showInterstitial() {
      return this.mediate(() => this.adsgramInterstitial(), () => this.tmadsInterstitial());
    }
    showRewarded() {
      return this.mediate(() => this.adsgramRewarded(), () => this.tmadsRewarded());
    }
    async showBanner() {
      const sdk = await this.tmads;
      if (sdk === void 0) {
        return false;
      }
      try {
        if (this.bannerWatched === false) {
          this.bannerWatched = true;
          sdk.addCallback("onAdLoadSuccess", () => {
            var _a;
            return (_a = this.bannerLoaded) == null ? void 0 : _a.call(this, true);
          });
          sdk.addCallback("onAdLoadFail", () => {
            var _a;
            return (_a = this.bannerLoaded) == null ? void 0 : _a.call(this, false);
          });
        }
        const loaded = new Promise((resolve) => {
          this.bannerLoaded = resolve;
          window.setTimeout(() => resolve(false), AdLoadTimeoutMilliseconds);
        });
        sdk.show("bottom");
        const visible = await loaded;
        this.bannerLoaded = void 0;
        if (visible === false) {
          sdk.hide();
        }
        return visible;
      } catch (e) {
        return false;
      }
    }
    async hideBanner() {
      const sdk = await this.tmads;
      try {
        sdk == null ? void 0 : sdk.hide();
      } catch (e) {
        return;
      }
    }
    async loadData() {
      const local = this.localData();
      const localRevision = this.localRevision();
      this.revision = Math.max(this.revision, localRevision);
      if (this.storage === void 0) {
        return local;
      }
      try {
        const head = await this.readHead();
        this.synced = true;
        this.failedLoads = 0;
        if (head === void 0) {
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
        this.storage = void 0;
        return "";
      }
    }
    async saveData(data) {
      const packed = pack(data);
      const chunks = split(packed);
      if (chunks.length > MaximumChunks) {
        throw new BridgeError(ResultCode.SizeLimit, `Telegram: the save takes ${chunks.length} cloud records, the limit is ${MaximumChunks}.`);
      }
      this.revision++;
      this.writeLocal(data, this.revision);
      if (this.storage === void 0) {
        return void 0;
      }
      if (this.synced === false) {
        const head = await this.readHead();
        this.synced = true;
        if (head !== void 0) {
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
      return void 0;
    }
    player() {
      var _a, _b;
      const user = this.user();
      if (user === void 0) {
        return Guest;
      }
      const fullName = [user.first_name, user.last_name].filter((part) => typeof part === "string" && part.length > 0).join(" ");
      return { authorized: true, id: String(user.id), name: fullName.length > 0 ? fullName : (_a = user.username) != null ? _a : "", avatar: (_b = user.photo_url) != null ? _b : "" };
    }
    hasLeaderboards() {
      return false;
    }
    hasPayments() {
      return false;
    }
    language() {
      var _a;
      const code = (_a = this.user()) == null ? void 0 : _a.language_code;
      return typeof code === "string" && code.length > 0 ? code : super.language();
    }
    deviceType() {
      var _a, _b;
      const detected = super.deviceType();
      return detected === "desktop" && MobileClients.includes((_b = (_a = this.app) == null ? void 0 : _a.platform) != null ? _b : "") ? "mobile" : detected;
    }
    saveKey() {
      const user = this.user();
      return user === void 0 ? super.saveKey() : `${super.saveKey()}.${user.id}`;
    }
    prepare(app) {
      app.ready();
      app.expand();
      if (app.isVersionAtLeast(SwipesVersion) && app.disableVerticalSwipes !== void 0) {
        app.disableVerticalSwipes();
      }
      app.onEvent("deactivated", () => this.notifyPause(true));
      app.onEvent("activated", () => this.notifyPause(false));
      this.inside = typeof app.initData === "string" && app.initData.length > 0;
      if (this.inside && app.isVersionAtLeast(CloudVersion)) {
        this.storage = app.CloudStorage;
      }
    }
    user() {
      var _a, _b;
      const user = (_b = (_a = this.app) == null ? void 0 : _a.initDataUnsafe) == null ? void 0 : _b.user;
      return user !== void 0 && user !== null && typeof user.id === "number" ? user : void 0;
    }
    async mediate(adsgram, tmads) {
      const order = this.settings.tmadsFirst === true ? [tmads, adsgram] : [adsgram, tmads];
      for (const show of order) {
        const outcome = await show().catch(() => "notShown");
        if (outcome !== "notShown") {
          return outcome;
        }
      }
      return "notShown";
    }
    async adsgramInterstitial() {
      const advert = await this.advert(this.setting("interstitialBlockId"));
      if (advert === void 0) {
        return "notShown";
      }
      advert.opened = false;
      return advert.controller.show().then(() => "shown", () => advert.opened ? "shown" : "notShown");
    }
    async adsgramRewarded() {
      const advert = await this.advert(this.setting("rewardedBlockId"));
      if (advert === void 0) {
        return "notShown";
      }
      advert.opened = false;
      advert.rewarded = false;
      return advert.controller.show().then(
        (result) => advert.rewarded || (result == null ? void 0 : result.done) === true ? "rewarded" : advert.opened ? "closed" : "notShown",
        () => advert.rewarded ? "rewarded" : advert.opened ? "closed" : "notShown"
      );
    }
    async tmadsInterstitial() {
      const sdk = await this.tmads;
      if (sdk === void 0 || await this.loaded(sdk.checkInterstitialAd()) === false) {
        return "notShown";
      }
      return sdk.showInterstitialAd().then(() => "shown", () => "notShown");
    }
    async tmadsRewarded() {
      const sdk = await this.tmads;
      if (sdk === void 0 || await this.loaded(sdk.checkRewardedAd()) === false) {
        return "notShown";
      }
      return sdk.showRewardedAd().then(() => "rewarded", () => "closed");
    }
    loaded(check) {
      return Promise.race([
        check.then(() => true, () => false),
        new Promise((resolve) => window.setTimeout(() => resolve(false), AdLoadTimeoutMilliseconds))
      ]);
    }
    async advert(blockId) {
      const adsgram = await this.adsgram;
      if (adsgram === void 0 || blockId.length === 0) {
        return void 0;
      }
      const existing = this.adverts[blockId];
      if (existing !== void 0) {
        return existing;
      }
      try {
        const advert = { controller: adsgram.init({ blockId }), opened: false, rewarded: false };
        advert.controller.addEventListener("onStart", () => {
          advert.opened = true;
        });
        advert.controller.addEventListener("onReward", () => {
          advert.rewarded = true;
        });
        SilencedEvents.forEach((name) => advert.controller.addEventListener(name, () => void 0));
        this.adverts[blockId] = advert;
        return advert;
      } catch (e) {
        return void 0;
      }
    }
    cloudKey() {
      return super.saveKey();
    }
    chunkKey(slot, index) {
      return `${this.cloudKey()}_${slot}_${index}`;
    }
    localRevision() {
      var _a;
      const revision = Number((_a = window.localStorage.getItem(`${this.saveKey()}.revision`)) != null ? _a : "0");
      return Number.isInteger(revision) && revision > 0 ? revision : 0;
    }
    writeLocal(data, revision) {
      try {
        window.localStorage.setItem(this.saveKey(), data);
        window.localStorage.setItem(`${this.saveKey()}.revision`, String(revision));
      } catch (e) {
        return;
      }
    }
    async readHead() {
      const text = await this.cloud((storage, done) => storage.getItem(this.cloudKey(), done));
      const parts = typeof text === "string" ? text.split(".") : [];
      if (parts.length !== 5 || parts[0] !== HeadFormat || Slots.includes(parts[1]) === false) {
        return void 0;
      }
      const head = { slot: parts[1], count: Number(parts[2]), length: Number(parts[3]), revision: Number(parts[4]) };
      const valid = [head.count, head.length, head.revision].every((value) => Number.isInteger(value) && value >= 0) && head.count > 0 && head.count <= MaximumChunks;
      return valid ? head : void 0;
    }
    async readChunks(head) {
      const keys = Array.from({ length: head.count }, (_, index) => this.chunkKey(head.slot, index));
      let packed = "";
      for (let index = 0; index < keys.length; index += ReadBatch) {
        const batch = keys.slice(index, index + ReadBatch);
        const values = await this.cloud((storage, done) => storage.getItems(batch, done));
        packed += batch.map((key) => {
          var _a;
          return (_a = values == null ? void 0 : values[key]) != null ? _a : "";
        }).join("");
      }
      if (packed.length !== head.length) {
        throw new Error("Telegram: the cloud save is incomplete.");
      }
      return unpack(packed);
    }
    write(key, value) {
      return this.cloud((storage, done) => storage.setItem(key, value, done));
    }
    cloud(call) {
      const storage = this.storage;
      if (storage === void 0) {
        return Promise.reject(new Error("Telegram: CloudStorage is not available."));
      }
      return new Promise((resolve, reject) => {
        const timer = window.setTimeout(() => reject(new Error("Telegram: CloudStorage did not answer.")), CloudTimeoutMilliseconds);
        try {
          call(storage, (error, value) => {
            window.clearTimeout(timer);
            if (error !== null && error !== void 0) {
              reject(new Error(`Telegram: CloudStorage failed: ${String(error)}`));
              return;
            }
            resolve(value);
          });
        } catch (error) {
          window.clearTimeout(timer);
          reject(error);
        }
      });
    }
  };
  function pack(text) {
    return text.replace(/[^\x20-\x7e]|%/g, (character) => character === "%" ? "%25" : `%u${character.charCodeAt(0).toString(16).padStart(4, "0")}`);
  }
  function unpack(packed) {
    return packed.replace(/%u([0-9a-f]{4})|%25/g, (_, code) => code === void 0 ? "%" : String.fromCharCode(parseInt(code, 16)));
  }
  function split(packed) {
    const chunks = [];
    for (let index = 0; index < packed.length; index += ChunkCharacters) {
      chunks.push(packed.slice(index, index + ChunkCharacters));
    }
    return chunks.length > 0 ? chunks : [""];
  }

  // <stdin>
  install(new TelegramPlatform());
})();
