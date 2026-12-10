(function () {
  "use strict";

  var body = document.body;
  var data = body.dataset;
  var canvas = document.getElementById("unity-canvas");
  var inputBlock = document.getElementById("elorasdk-input-block");
  var loader = document.getElementById("elorasdk-loader");
  var progressBar = document.getElementById("elorasdk-progress");
  var progressFill = document.getElementById("elorasdk-progress-fill");
  var isMobile = /Mobi|Android|iPhone|iPad|iPod/i.test(navigator.userAgent);
  var page = window.ELORASDK_PAGE || (window.ELORASDK_PAGE = {});

  page.platform = data.platform;

  function resolvePixelRatio(setting) {
    var native = window.devicePixelRatio || 1;

    if (!setting || setting === "auto") {
      return native;
    }

    if (setting.indexOf("max:") === 0) {
      return Math.min(native, parseFloat(setting.substring(4)) || native);
    }

    return parseFloat(setting) || native;
  }

  function parseAspect(value) {
    if (!value || value === "free") {
      return 0;
    }

    var parts = String(value).split(/[\/:x×]/i);

    if (parts.length === 1) {
      var single = parseFloat(parts[0]);
      return single > 0 ? single : 0;
    }

    var width = parseFloat(parts[0]);
    var height = parseFloat(parts[1]);
    return width > 0 && height > 0 ? width / height : 0;
  }

  function fillsViewport(aspect, width, height) {
    if (aspect <= 0) {
      return true;
    }

    if (aspect < 1) {
      return width <= height;
    }

    if (aspect > 1) {
      return width >= height;
    }

    return width === height;
  }

  function fitCanvas() {
    var aspect = isMobile && data.aspectMobile === "free" ? 0 : parseAspect(data.aspect);
    var width = window.innerWidth;
    var height = window.innerHeight;

    if (fillsViewport(aspect, width, height)) {
      canvas.style.width = "100%";
      canvas.style.height = "100%";
      return;
    }

    if (width / height > aspect) {
      width = Math.round(height * aspect);
    } else {
      height = Math.round(width / aspect);
    }

    canvas.style.width = width + "px";
    canvas.style.height = height + "px";
  }

  function showBanner(message, type) {
    if (type === "error") {
      console.error(message);
    } else {
      console.warn(message);
    }
  }

  function sendFirstFrameReady() {
    if (page.firstFrameReadySent || typeof ytgame === "undefined" || !ytgame.game || !ytgame.game.firstFrameReady) {
      return;
    }

    try {
      ytgame.game.firstFrameReady();
      page.firstFrameReadySent = true;
    } catch (error) {
      page.firstFrameReadySent = false;
    }
  }

  function preloadPlatform() {
    if (data.platform === "yandex" && typeof YaGames !== "undefined") {
      page.ysdk = YaGames.init();
    }

    if (data.platform === "youtube") {
      sendFirstFrameReady();
    }

    if (data.platform === "facebook" && typeof FBInstant !== "undefined") {
      page.facebookReady = FBInstant.initializeAsync();
    }

    if (data.platform === "playgama" && typeof bridge !== "undefined") {
      page.playgamaReady = bridge.initialize();
      return page.playgamaReady.then(function () {
        bridge.setGameLoadingProgress(0);
      }).catch(function (error) {
        console.error(error);
      });
    }

    return Promise.resolve();
  }

  page.blockInput = function (blocked) {
    if (inputBlock === null) {
      return;
    }

    inputBlock.classList.toggle("elorasdk-input-block--on", blocked);

    if (blocked && typeof canvas.blur === "function") {
      canvas.blur();
    }
  };

  function setProgress(value) {
    var percent = Math.round(Math.max(0, Math.min(1, value)) * 100);
    progressBar.style.setProperty("--elorasdk-progress-value", percent);
    progressFill.style.width = percent + "%";

    if (page.facebookReady) {
      page.facebookReady.then(function () {
        FBInstant.setLoadingProgress(Math.min(99, percent));
      });
    }

    if (page.playgamaReady) {
      page.playgamaReady.then(function () {
        bridge.setGameLoadingProgress(Math.min(99, percent));
      }).catch(function () {});
    }
  }

  function hideLoader() {
    loader.classList.add("elorasdk-loader--hidden");
    window.setTimeout(function () {
      loader.style.display = "none";
    }, 300);
  }

  var configuration = {
    dataUrl: data.data,
    frameworkUrl: data.framework,
    codeUrl: data.code,
    memoryUrl: data.memory,
    symbolsUrl: data.symbols,
    streamingAssetsUrl: "StreamingAssets",
    companyName: data.company,
    productName: data.product,
    productVersion: data.version,
    devicePixelRatio: resolvePixelRatio(isMobile ? data.pixelRatioMobile : data.pixelRatioDesktop),
    showBanner: showBanner
  };

  window.addEventListener("resize", fitCanvas);
  window.addEventListener("orientationchange", fitCanvas);
  fitCanvas();
  setProgress(0);
  preloadPlatform().then(function () {
    var script = document.createElement("script");
    script.src = data.loader;
    script.onload = function () {
      createUnityInstance(canvas, configuration, setProgress).then(function (instance) {
        page.unityInstance = instance;
        hideLoader();
      }).catch(function (message) {
        console.error(message);
      });
    };
    document.body.appendChild(script);
  });
})();
