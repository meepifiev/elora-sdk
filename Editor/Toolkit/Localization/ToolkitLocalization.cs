using System;
using System.Collections.Generic;
using UnityEditor;

namespace Elora.SDK.Editor.Toolkit.Localization
{
    public class ToolkitLocalization
    {
        private const char ListSeparator = '|';
        private const string MissingPrefix = "[";
        private const string MissingSuffix = "]";
        private const string LanguagePreference = "EloraSDK.Toolkit.Language";

        private readonly Dictionary<string, LocalizedText> _entries = new Dictionary<string, LocalizedText>();

        public ToolkitLocalization()
        {
            RegisterShell();
            RegisterLiveData();
            RegisterCommon();
            RegisterConfigurations();
            RegisterConfigurationDetails();
            RegisterTemplate();
            RegisterLanguages();
            RegisterPurchases();
            RegisterLeaderboardsAndFlags();
            RegisterSimulation();
            RegisterSaves();
            RegisterPackageManager();
            RegisterAnalyzer();
        }

        public ToolkitLanguage Language { get; set; } = ToolkitLanguage.English;

        public static ToolkitLanguage StoredLanguage
        {
            get => (ToolkitLanguage)EditorPrefs.GetInt(LanguagePreference, (int)ToolkitLanguage.English);
            set => EditorPrefs.SetInt(LanguagePreference, (int)value);
        }

        public int Count => _entries.Count;

        public bool Contains(string key)
        {
            return key != null && _entries.ContainsKey(key);
        }

        public string Get(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (_entries.TryGetValue(key, out LocalizedText entry) == false)
            {
                return MissingPrefix + key + MissingSuffix;
            }

            return Language == ToolkitLanguage.Russian ? entry.Russian : entry.English;
        }

        public IReadOnlyList<string> GetList(string key)
        {
            return Get(key).Split(ListSeparator);
        }

        private void Add(string key, string english, string russian)
        {
            _entries[key] = new LocalizedText(english, russian);
        }

        private void RegisterShell()
        {
            Add("navigation.configurations", "Configurations", "Конфигурации");
            Add("navigation.simulation", "Simulation", "Симуляция");
            Add("navigation.template", "Template", "Шаблон");
            Add("navigation.build", "Build", "Сборка");
            Add("navigation.packageManager", "Package Manager", "Менеджер пакетов");
            Add("navigation.analyzer", "Code Analyzer", "Анализатор кода");
            Add("analytics.title", "Analytics", "Аналитика");
            Add("analytics.counterHint", "If empty, goals are not sent.", "Если пусто, цели не отправляются.");
            Add("navigation.modules", "Modules", "Модули");
            Add("modules.title", "Modules", "Модули");
            Add("modules.descriptionFormat", "Settings for {0}", "Настройки для {0}");
            Add("module.provider", "Provider", "Провайдер");
            Add("module.analytics", "Analytics", "Аналитика");
            Add("configurations.columnPlatform", "Portal", "Площадка");
            Add("configurations.columnState", "State", "Состояние");
            Add("configurations.open", "Open", "Открыть");
            Add("details.openModules", "Go to modules", "Перейти к модулям");
            Add("details.modulesInactive", "Make this configuration active to set up its modules.", "Сделайте конфигурацию активной, чтобы настроить её модули.");
            Add("analytics.counter", "Yandex Metrica counter", "Счётчик Яндекс Метрики");
            Add("navigation.documentation", "Documentation", "Документация");
            Add("pause.whilePaused", "While paused", "Во время паузы");
            Add("pause.timeScale", "Stop Time.timeScale", "Останавливать Time.timeScale");
            Add("pause.audio", "Pause AudioListener", "Ставить на паузу AudioListener");
            Add("pause.rendering", "Stop rendering", "Останавливать рендеринг");
            Add("pause.input", "Block input", "Блокировать ввод");
            Add("pause.eventSystem", "Disable EventSystem", "Выключать EventSystem");
            Add("pause.cursor", "Show cursor", "Показывать курсор");
            Add("package.notInstalled", "Not installed", "Не установлен");
            Add("package.requiresFormat", "requires Elora SDK {0}", "нужен Elora SDK {0}");
            Add("package.modulesFailed", "Module list unavailable: {0}", "Список модулей недоступен: {0}");
            Add("package.remove", "Remove", "Удалить");
            Add("package.removeMessage", "Remove {0} from the project?", "Удалить {0} из проекта?");
            Add("package.installing", "Installing {0}…", "Установка {0}…");
            Add("package.removing", "Removing {0}…", "Удаление {0}…");
            Add("build.development", "Development build", "Development-сборка");
            Add("build.browse", "Browse", "Выбрать");
            Add("build.number", "Build number", "Номер сборки");
            Add("build.openFolder", "Open folder after build", "Открывать папку после сборки");
            Add("build.recentBuilds", "Recent Builds", "Последние сборки");
            Add("build.noBuilds", "No builds yet.", "Сборок пока нет.");
            Add("build.clearHistory", "Clear", "Очистить");
            Add("build.clearHistoryTitle", "Clear recent builds?", "Очистить последние сборки?");
            Add("build.clearHistoryHint", "Only the list is cleared. Build files stay on disk.", "Очищается только список. Файлы сборок остаются на диске.");
            Add("build.columnName", "NAME", "ИМЯ");
            Add("build.columnPlatform", "TARGET PLATFORM", "ПЛОЩАДКА");
            Add("build.columnSize", "SIZE", "РАЗМЕР");
            Add("build.columnStatus", "STATUS", "СТАТУС");
            Add("build.columnDate", "DATE", "ДАТА");
            Add("build.size", "{0} MB", "{0} МБ");
            Add("build.statusSuccess", "Success", "Успешно");
            Add("build.statusFailed", "Failed", "Ошибка");
            Add("build.today", "Today, {0}", "Сегодня, {0}");
            Add("build.yesterday", "Yesterday, {0}", "Вчера, {0}");
            Add("build.reveal", "Show in folder", "Показать в папке");
            Add("build.noTarget", "Create a configuration to build.", "Создай конфигурацию, чтобы собрать игру.");
            Add("build.createConfiguration", "Create configuration", "Создать конфигурацию");
            Add("build.tabs", "Build Settings|Player Settings", "Build Settings|Player Settings");
            Add("build.platformConfiguration", "Settings", "Настройки");
            Add("build.buildTarget", "Build Target", "Build Target");
            Add("build.compression", "Compression Format", "Compression Format");
            Add("build.outputSettings", "Output", "Результат сборки");
            Add("build.buildFolder", "Build folder", "Папка сборки");
            Add("build.openOutput", "Open Folder", "Открыть папку");
            Add("build.reset", "Reset", "Сбросить");
            Add("build.buildFileName", "Build file name", "Имя сборки");
            Add("build.outputs", "folder|zip", "folder|zip");
            Add("build.productSettings", "Product", "Продукт");
            Add("build.productName", "Product Name", "Product Name");
            Add("build.companyName", "Company Name", "Company Name");
            Add("build.version", "Version", "Version");
            Add("build.runtimeSettings", "Runtime", "Runtime");
            Add("build.stripping", "Managed Stripping", "Managed Stripping");
            Add("build.exceptions", "Enable Exceptions", "Enable Exceptions");
            Add("build.debugSymbols", "Debug Symbols", "Debug Symbols");
            Add("build.advanced", "Advanced", "Дополнительно");
            Add("build.buildProject", "Build Project", "Собрать проект");
            Add("build.preChecks", "Pre-build checks", "Проверки перед сборкой");
            Add("build.postChecks", "Post-build checks", "Проверки после сборки");
            Add("build.check.configuration", "Active configuration is set", "Активная конфигурация выбрана");
            Add("build.check.webgl", "WebGL module is installed", "Модуль WebGL установлен");
            Add("build.check.android", "Android module is installed", "Модуль Android установлен");
            Add("build.check.scenes", "Build Settings have an enabled scene", "В Build Settings есть включённая сцена");
            Add("build.check.settings", "SDK settings are created", "Настройки SDK созданы");
            Add("build.check.define", "Define {0} is applied", "Define {0} применён");
            Add("issue.noConfiguration", "No active configuration.", "Нет активной конфигурации.");
            Add("issue.youtubeCompression", "Compression Format must be Disabled for YouTube Playables.", "Для YouTube Playables Compression Format должен быть Disabled.");
            Add("issue.youtubeFocusPause", "Turn off the pause on focus loss for YouTube Playables: the game may resume only on the platform event.", "Для YouTube Playables выключите паузу при потере фокуса: игра продолжается только по событию площадки.");
            Add("issue.noPlatformProvider", "The configuration has no platform provider.", "В конфигурации не выбран провайдер площадки.");
            Add("issue.providerUnavailable", "{0} is not available on {1}.", "{0} недоступен на {1}.");
            Add("provider.field.minimumInterstitialIntervalSeconds", "Interstitial interval, s", "Интервал между interstitial, с");
            Add("provider.field.skipInterstitialAfterRewardedSeconds", "No interstitial after rewarded, s", "Без interstitial после rewarded, с");
            Add("provider.field.stickyBanner", "Sticky banner", "Sticky banner");
            Add("provider.field.appId", "App ID", "App ID");
            Add("provider.field.developerName", "Developer name", "Имя разработчика");
            Add("provider.field.gameId", "Game ID", "Game ID");
            Add("provider.field.serverUrl", "Server URL", "Server URL");
            Add("provider.field.projectId", "Project ID", "Project ID");
            Add("provider.field.sandbox", "Sandbox", "Sandbox");
            Add("provider.field.consoleApplicationId", "Console App ID", "Console App ID");
            Add("provider.field.deeplinkScheme", "Deeplink scheme", "Deeplink scheme");
            Add("provider.field.interstitialAdUnitId", "Interstitial ad unit ID", "ID блока interstitial");
            Add("provider.field.rewardedAdUnitId", "Rewarded ad unit ID", "ID блока rewarded");
            Add("provider.field.bannerAdUnitId", "Banner ad unit ID", "ID блока баннера");
            Add("provider.field.developerId", "Dev ID", "Dev ID");
            Add("provider.field.publisherId", "Publisher ID", "Publisher ID");
            Add("provider.field.adSenseId", "AdSense ID", "AdSense ID");
            Add("provider.field.testMode", "Test ads", "Тестовая реклама");
            Add("provider.field.interstitialPlacementId", "Interstitial placement ID", "Placement ID для interstitial");
            Add("provider.field.rewardedPlacementId", "Rewarded placement ID", "Placement ID для rewarded");
            Add("provider.field.bannerPlacementId", "Banner placement ID", "Placement ID для баннера");
            Add("provider.field.interstitialBlockId", "AdsGram interstitial Block ID", "AdsGram: Block ID для interstitial");
            Add("provider.field.rewardedBlockId", "AdsGram rewarded Block ID", "AdsGram: Block ID для rewarded");
            Add("provider.field.tmadsAppKey", "TMAds App Key", "TMAds App Key");
            Add("provider.field.tmadsFirst", "Ask TMAds first", "Сначала спрашивать TMAds");
            Add("issue.settingMissing", "Fill in {0} in the configuration.", "Заполните {0} в конфигурации.");
            Add("issue.playgamaInterval", "Playgama sets the interval between interstitial ads itself. Set the minimum interval to 0.", "Playgama сама задаёт интервал между interstitial. Поставьте минимальный интервал 0.");
            Add("overlay.language", "Language", "Язык");
            Add("overlay.device", "Device", "Устройство");
            Add("overlay.muted", "Platform audio muted", "Звук выключен площадкой");
            Add("overlay.dragHint", "Drag to move. Right-click to reset the position.", "Тяните, чтобы переставить. Правая кнопка возвращает в угол.");
            Add("overlay.reset", "Reset position", "Вернуть в угол");
            Add("dialog.simulation", "Simulation", "Симуляция");
            Add("dialog.interstitial", "Interstitial ad", "Реклама interstitial");
            Add("dialog.rewarded", "Rewarded ad", "Реклама rewarded");
            Add("dialog.purchase", "Purchase", "Покупка");
            Add("dialog.close", "Close", "Закрыть");
            Add("dialog.reward", "Give the reward", "Выдать награду");
            Add("dialog.closeWithoutReward", "Close without the reward", "Закрыть без награды");
            Add("dialog.purchaseDelivered", "Pay and deliver", "Оплатить и выдать");
            Add("dialog.purchaseUndelivered", "Pay without delivery", "Оплатить без выдачи");
            Add("dialog.purchaseUndeliveredHint", "The payment goes through, the product is not delivered. It comes back through RestorePurchases.", "Оплата проходит, товар не выдаётся. Он вернётся через RestorePurchases.");
            Add("dialog.cancel", "Cancel", "Отмена");
            Add("dialog.notShown", "No ad", "Нет рекламы");
            Add("dialog.failed", "Error", "Ошибка");
            Add("dialog.purchaseFailed", "Payment error", "Ошибка оплаты");
            Add("build.check.compression", "Compression is disabled", "Сжатие выключено");
            Add("build.check.fileSize", "Each file is under 30 MiB · largest {0} MiB", "Каждый файл меньше 30 МиБ · самый большой {0} МиБ");
            Add("build.check.fileCount", "At most 8000 files · {0}", "Не больше 8000 файлов · {0}");
            Add("build.check.scripts", "No external scripts in index.html", "В index.html нет внешних скриптов");
            Add("build.check.variables", "Template variables are substituted", "Переменные шаблона подставлены");
            Add("build.done", "Build {0} · {1} MB · {2}", "Сборка {0} · {1} МБ · {2}");
            Add("build.failed", "Build failed, the reason is above.", "Сборка не удалась, причина выше.");
            Add("template.title", "Template", "Шаблон");
            Add("template.installed", "Installed", "Установлен");
            Add("template.install", "Install template", "Установить шаблон");
            Add("template.reinstall", "Reinstall", "Переустановить");
            Add("template.installedTo", "Template installed to {0}.", "Шаблон установлен в {0}.");
            Add("template.logo", "Logo", "Логотип");
            Add("template.logoSource", "Source", "Источник");
            Add("template.fillStyle", "Fill style", "Заливка");
            Add("template.fillStyles", "Solid|Gradient", "Цвет|Градиент");
            Add("template.borderWidth", "Border", "Рамка");
            Add("template.borderColor", "Border color", "Цвет рамки");
            Add("template.padding", "Inner padding", "Внутренний отступ");
            Add("template.notInstalled", "Template is not installed", "Шаблон не установлен");
            Add("template.webOnly", "The loading screen template is used only in WebGL builds", "Шаблон экрана загрузки нужен только для WebGL-сборок");
            Add("template.remove", "Remove", "Удалить");
            Add("template.removeTitle", "Remove template", "Удалить шаблон");
            Add("template.removeMessage", "Delete the template from Assets/WebGLTemplates/EloraSDK? The project switches to the default Unity template.", "Удалить шаблон из Assets/WebGLTemplates/EloraSDK? Проект перейдёт на стандартный шаблон Unity.");
            Add("template.removed", "Template removed.", "Шаблон удалён.");
            Add("build.check.template", "WebGL template is installed", "WebGL-шаблон установлен");
            Add("template.logoModes", "Elora SDK|JTL STUDIO|Custom|None", "Elora SDK|JTL STUDIO|Свой|Без логотипа");
            Add("template.gradientShape", "Shape", "Форма");
            Add("template.gradientShapes", "Linear|Radial", "Линейный|Радиальный");
            Add("template.progressBar", "Progress bar", "Прогресс-бар");
            Add("template.progressStyle", "Style", "Вид");
            Add("template.progressStyles", "Bar|Striped|Ring", "Линия|Полосатая|Кольцо");
            Add("template.ringSize", "Diameter", "Диаметр");
            Add("template.ringThickness", "Thickness", "Толщина");
            Add("template.textColor", "Text color", "Цвет текста");
            Add("template.fill", "Fill", "Заполнение");
            Add("template.track", "Track", "Фон полосы");
            Add("template.progressWidth", "Width", "Ширина");
            Add("template.progressHeight", "Height", "Высота");
            Add("template.progressRadius", "Corner radius", "Скругление");
            Add("template.logoFile", "Image", "Картинка");
            Add("template.logoSize", "Width", "Ширина");
            Add("template.loadingScreen", "Loading screen", "Экран загрузки");
            Add("template.background", "Background", "Фон");
            Add("template.backgroundKinds", "Color|Gradient|Image", "Цвет|Градиент|Картинка");
            Add("template.backgroundColor", "Color", "Цвет");
            Add("template.gradientFrom", "From", "От");
            Add("template.gradientTo", "To", "До");
            Add("template.angle", "Angle", "Угол");
            Add("template.image", "Image", "Картинка");
            Add("template.progressPosition", "Progress position", "Позиция полосы");
            Add("template.positions", "Below logo|Bottom", "Под логотипом|Внизу");
            Add("template.loadingText", "Loading text", "Текст загрузки");
            Add("template.pageBackground", "Page background", "Фон страницы");
            Add("template.canvas", "Canvas", "Canvas");
            Add("template.fixedAspect", "Fixed aspect ratio", "Фиксированные пропорции");
            Add("template.aspectRatio", "Aspect ratio", "Пропорции");
            Add("template.freeOnMobile", "Free on mobile", "Свободно на мобильных");
            Add("template.aspectHint", "If the window has the other orientation, the game is centred with bars. Otherwise it fills the window.", "Если окно другой ориентации, игра встаёт по центру с полями. Иначе занимает окно целиком.");
            Add("template.pageAsLoader", "Page as loading screen", "Фон страницы как у загрузки");
            Add("template.pixelRatioDesktop", "Pixel ratio · desktop", "Pixel ratio · десктоп");
            Add("template.pixelRatioMobile", "Pixel ratio · mobile", "Pixel ratio · мобильные");
            Add("template.pixelRatioModes", "Auto|Fixed|Auto, limited", "Авто|Фиксированный|Авто с лимитом");
            Add("template.preview", "Preview", "Превью");
            Add("template.previewDevices", "Desktop|Mobile", "Десктоп|Мобильный");
            Add("template.progress", "Progress", "Прогресс");
        }

        private void RegisterLiveData()
        {
            Add("platform.yandexDescription", "Yandex Games: ads, purchases, cloud saves, leaderboards, flags and server time.", "Яндекс Игры: реклама, покупки, облачные сохранения, лидерборды, флаги и серверное время.");
            Add("platform.youtubeDescription", "YouTube Playables: ads, cloud saves and score. No purchases, no authorization.", "YouTube Playables: реклама, облачные сохранения и счёт. Без покупок и авторизации.");
            Add("platform.editorDescription", "Editor only: portal answers are simulated.", "Только в редакторе: ответы площадки имитируются.");
            Add("platform.crazygamesDescription", "CrazyGames: ads, banners, cloud saves, account and mute.", "CrazyGames: реклама, баннеры, облачные сохранения, аккаунт и звук площадки.");
            Add("platform.pokiDescription", "Poki: ads and game events. Saves stay in the browser.", "Poki: реклама и события игры. Сохранения остаются в браузере.");
            Add("platform.gamedistributionDescription", "GameDistribution: ads and banners. Saves stay in the browser.", "GameDistribution: реклама и баннеры. Сохранения остаются в браузере.");
            Add("platform.y8Description", "Y8: ads, banners, account, cloud saves and leaderboards.", "Y8: реклама, баннеры, аккаунт, облачные сохранения и лидерборды.");
            Add("platform.laggedDescription", "Lagged: ads, account and score. Saves stay in the browser.", "Lagged: реклама, аккаунт и счёт. Сохранения остаются в браузере.");
            Add("platform.msnDescription", "MSN: ads, banners, account, cloud saves, purchases and score.", "MSN: реклама, баннеры, аккаунт, облачные сохранения, покупки и счёт.");
            Add("platform.xiaomiDescription", "Xiaomi: ads through AdSense. Saves stay in the browser.", "Xiaomi: реклама через AdSense. Сохранения остаются в браузере.");
            Add("platform.facebookDescription", "Facebook Instant Games: ads, banners, cloud saves, purchases and tournament score.", "Facebook Instant Games: реклама, баннеры, облачные сохранения, покупки и счёт турнира.");
            Add("platform.playgamaDescription", "Playgama Bridge: one build for Playgama and its partner portals.", "Playgama Bridge: одна сборка для Playgama и её партнёрских площадок.");
            Add("platform.rustoreDescription", "RuStore: Android build. Saves stay on the device, ads and purchases come from modules.", "RuStore: сборка под Android. Сохранения остаются на устройстве, реклама и покупки подключаются модулями.");
            Add("platform.telegramDescription", "Telegram Mini Apps: account, cloud saves, ads through AdsGram and TMAds.", "Telegram Mini Apps: аккаунт, облачные сохранения, реклама через AdsGram и TMAds.");
            Add("platform.eloragamesDescription", "Elora Games: account, cloud saves, ads, leaderboards of friends and purchases with Telegram Stars. The game runs inside Elora Games in Telegram.", "Elora Games: аккаунт, облачные сохранения, реклама, рейтинг друзей и покупки за звёзды Telegram. Игра открывается внутри Elora Games в Telegram.");
            Add("module.platform", "Platform", "Площадка");
            Add("module.language", "Language", "Язык");
            Add("module.player", "Player", "Игрок");
            Add("module.flags", "Flags", "Флаги");
            Add("module.time", "Time", "Время");
            Add("module.gameEvents", "Game events", "Игровые события");
            Add("module.review", "Review", "Отзыв");
            Add("module.gameLabel", "Game label", "Ярлык игры");
            Add("module.links", "Links", "Ссылки");
            Add("topbar.noConfiguration", "No configuration", "Нет конфигурации");
            Add("topbar.packageUpdateFormat", "{0} · {1} available", "{0} · доступна {1}");
            Add("topbar.manageConfigurations", "Manage configurations", "Управлять конфигурациями");
            Add("configurations.emptyTitle", "No configurations yet", "Конфигураций пока нет");
            Add("configurations.created", "{0} configuration created.", "Конфигурация {0} создана.");
            Add("configurations.activated", "{0} is active.", "{0} активна.");
            Add("configurations.copied", "Copied {0}.", "Скопировано: {0}.");
            Add("details.noConfigurationTitle", "No configuration selected", "Конфигурация не выбрана");
            Add("details.backToList", "Back to configurations", "К списку конфигураций");
            Add("details.pause", "Pause", "Пауза");
            Add("details.pauseOnFocusLoss", "Pause on focus loss", "Пауза при потере фокуса");
            Add("details.delete", "Delete", "Удалить");
            Add("details.cancel", "Cancel", "Отмена");
            Add("details.deleteTitle", "Delete configuration?", "Удалить конфигурацию?");
            Add("details.deleteMessage", "{0} will be deleted from the project. This cannot be undone.", "Конфигурация {0} будет удалена из проекта. Это нельзя отменить.");
            Add("details.deleted", "{0} deleted.", "{0} удалена.");
            Add("common.constantsGenerated", "Constants written to {0}.", "Константы записаны в {0}.");
            Add("languages.selectedCountFormat", "{0} of {1} selected", "Выбрано {0} из {1}");
            Add("languages.lastLanguage", "At least one language must stay enabled.", "Хотя бы один язык должен остаться включённым.");
            Add("purchases.emptyTitle", "No products yet", "Товаров пока нет");
            Add("purchases.unsupportedWarning", "Purchases are not supported on the active configuration {0}.", "Покупки не поддерживаются в активной конфигурации {0}.");
            Add("purchases.added", "{0} added.", "{0} добавлен.");
            Add("leaderboards.empty", "No leaderboards yet.", "Лидербордов пока нет.");
            Add("flags.empty", "No flags yet.", "Флагов пока нет.");
            Add("simulation.saved", "Saved.", "Сохранено.");
            Add("simulation.loadFailure", "Simulate load failure", "Имитировать ошибку загрузки");
            Add("saves.sizeWithLimit", "{0} KB of {1} KB", "{0} КБ из {1} КБ");
            Add("saves.corrupted", "Save data is damaged: it is not JSON.", "Сейв повреждён: это не JSON.");
            Add("saves.invalidValue", "{0}: the value does not match its type.", "{0}: значение не подходит под тип.");
            Add("saves.valueSaved", "{0} saved.", "{0} сохранён.");
            Add("saves.keyDeleted", "{0} deleted.", "{0} удалён.");
            Add("saves.resetTitle", "Reset all save data?", "Сбросить весь сейв?");
            Add("saves.resetMessage", "All editor save keys will be deleted.", "Все ключи сейва редактора будут удалены.");
            Add("saves.resetDone", "Editor save data cleared.", "Сейв редактора очищен.");
            Add("saves.exported", "Saved to {0}.", "Сохранено в {0}.");
            Add("saves.imported", "Imported from {0}.", "Импортировано из {0}.");
            Add("saves.copyJson", "Copy JSON", "Скопировать JSON");
            Add("saves.copied", "Save JSON copied.", "JSON сейва скопирован.");
            Add("analyzer.foundCount", "{0} places found", "Найдено мест: {0}");
            Add("analyzer.scannedFormat", "Scanned {0} files in {1} s", "Проверено файлов: {0} за {1} с");
            Add("analyzer.nothingFound", "Nothing to replace.", "Заменять нечего.");
            Add("analyzer.manual", "Review manually", "Проверить вручную");
            Add("analyzer.scanDone", "{0} places found in {1}.", "Найдено мест: {0} в {1}.");
            Add("analyzer.replaced", "{0}:{1} replaced.", "{0}:{1} заменено.");
            Add("analyzer.replaceFailed", "{0}:{1} changed since the scan. Scan again.", "{0}:{1} изменился после сканирования. Просканируй заново.");
            Add("analyzer.replaceAllConfirm", "Replace {0} places in {1} files?", "Заменить {0} мест в {1} файлах?");
            Add("analyzer.replacedCount", "{0} places replaced.", "Заменено мест: {0}.");
            Add("package.checking", "checking GitHub…", "проверка GitHub…");
            Add("package.checkedAtFormat", "Checked at {0}", "Проверено в {0}");
            Add("package.installedFormat", "Installed {0}", "Установлено {0}");
            Add("package.availableFormat", "available {0}", "доступно {0}");
            Add("package.upToDate", "up to date", "актуально");
            Add("package.noReleases", "no releases published yet", "релизов пока нет");
            Add("package.repositoryMissing", "repository not found", "репозиторий не найден");
            Add("package.checkFailed", "check failed", "проверка не удалась");
            Add("package.updateToFormat", "Update to {0}", "Обновить до {0}");
            Add("package.updateTitle", "Update Elora SDK?", "Обновить Elora SDK?");
            Add("package.updateMessage", "Switch Elora SDK to {0}?", "Переключить Elora SDK на {0}?");
            Add("package.updating", "Updating to {0}…", "Обновление до {0}…");
            Add("package.webglTemplate", "WebGL Template", "WebGL-шаблон");
            Add("package.templateInstalled", "Installed in {0}", "Установлен в {0}");
            Add("package.templateMissing", "Not installed", "Не установлен");
            Add("package.noModules", "No modules published yet.", "Модули пока не опубликованы.");
        }

        private void RegisterCommon()
        {
            Add("badge.active", "Active", "Активна");
            Add("badge.inactive", "Inactive", "Неактивна");
            Add("badge.updateAvailable", "Update available", "Есть обновление");
            Add("badge.loaded", "Loaded", "Загружено");
            Add("badge.empty", "Empty", "Пусто");
            Add("unit.seconds", "s", "с");
            Add("unit.px", "px", "px");
            Add("unit.mb", "MB", "МБ");
            Add("unit.percent", "%", "%");
            Add("unit.deg", "deg", "град");
            Add("common.generateConstants", "Generate constants", "Сгенерировать константы");
            Add("module.ads", "Ads", "Реклама");
            Add("module.saves", "Saves", "Сохранения");
            Add("module.purchases", "Purchases", "Покупки");
            Add("module.leaderboards", "Leaderboards", "Лидерборды");
        }

        private void RegisterConfigurations()
        {
            Add("configurations.title", "Configurations", "Конфигурации");
            Add("configurations.newConfiguration", "New configuration", "Новая конфигурация");
            Add("configurations.defineSymbol", "Define symbol", "Define symbol");
            Add("configurations.makeActive", "Make active", "Сделать активной");
            Add("configurations.generalSettings", "General settings", "Общие настройки");
            Add("configurations.initializationTimeout", "Initialization timeout", "Таймаут инициализации");
            Add("configurations.autosaveDelay", "Autosave delay", "Задержка автосохранения");
            Add("configurations.loggingLevel", "Logging level", "Логирование");
            Add("configurations.loggingLevels", "Off|Errors only|Warnings and errors|Everything", "Выключено|Только ошибки|Предупреждения и ошибки|Всё");
        }

        private void RegisterConfigurationDetails()
        {
            Add("details.projectSettings", "Project settings", "Настройки проекта");
            Add("details.columnSetting", "SETTING", "НАСТРОЙКА");
            Add("details.columnValue", "VALUE", "ЗНАЧЕНИЕ");
            Add("details.columnApply", "APPLY", "ПРИМЕНЯТЬ");
            Add("details.modules", "Modules", "Модули");
        }

        private void RegisterTemplate()
        {
        }

        private void RegisterLanguages()
        {
            Add("languages.title", "Languages", "Языки");
            Add("languages.projectLanguages", "Languages in the project", "Языки в проекте");
            Add("languages.default", "Default language", "Язык по умолчанию");
            Add("languages.defaultHint", "Play Mode starts in it. It is also used when the player's language is not in the project.", "На нём стартует Play Mode. Он же включается, если языка игрока нет в проекте.");
            Add("languages.replacements", "Replacements", "Замены");
            Add("languages.addReplacement", "Add replacement", "Добавить замену");
            Add("language.English", "English", "Английский");
            Add("language.Russian", "Russian", "Русский");
            Add("language.Turkish", "Turkish", "Турецкий");
            Add("language.Spanish", "Spanish", "Испанский");
            Add("language.Portuguese", "Portuguese", "Португальский");
            Add("language.German", "German", "Немецкий");
            Add("language.French", "French", "Французский");
            Add("language.Italian", "Italian", "Итальянский");
            Add("language.Polish", "Polish", "Польский");
            Add("language.Ukrainian", "Ukrainian", "Украинский");
            Add("language.Belarusian", "Belarusian", "Белорусский");
            Add("language.Kazakh", "Kazakh", "Казахский");
            Add("language.Uzbek", "Uzbek", "Узбекский");
            Add("language.Azerbaijani", "Azerbaijani", "Азербайджанский");
            Add("language.Armenian", "Armenian", "Армянский");
            Add("language.Georgian", "Georgian", "Грузинский");
            Add("language.Romanian", "Romanian", "Румынский");
            Add("language.Arabic", "Arabic", "Арабский");
            Add("language.Hebrew", "Hebrew", "Иврит");
            Add("language.Hindi", "Hindi", "Хинди");
            Add("language.Indonesian", "Indonesian", "Индонезийский");
            Add("language.Japanese", "Japanese", "Японский");
            Add("language.Korean", "Korean", "Корейский");
            Add("language.ChineseSimplified", "Chinese (Simplified)", "Китайский (упрощённый)");
            Add("language.Vietnamese", "Vietnamese", "Вьетнамский");
            Add("language.Thai", "Thai", "Тайский");
        }

        private void RegisterPurchases()
        {
            Add("purchases.title", "Purchases", "Покупки");
            Add("purchases.addProduct", "Add product", "Добавить товар");
            Add("purchases.productId", "Product id", "Id товара");
            Add("purchases.type", "Type", "Тип");
            Add("purchases.types", "Non-consumable|Consumable", "Разовая|Расходуемая");
            Add("purchases.yandexId", "Yandex Games id", "Id в Yandex Games");
            Add("purchases.testPrice", "Test price", "Тестовая цена");
        }

        private void RegisterLeaderboardsAndFlags()
        {
            Add("leaderboards.title", "Leaderboards", "Лидерборды");
            Add("leaderboards.columnId", "Id", "Id");
            Add("leaderboards.columnYandex", "Yandex Games id", "Id в Yandex Games");
            Add("leaderboards.columnYoutube", "YouTube Playables", "YouTube Playables");
            Add("leaderboards.singleBoard", "single board", "единственная таблица");
            Add("leaderboards.add", "Add leaderboard", "Добавить лидерборд");
            Add("flags.title", "Flags", "Флаги");
            Add("flags.columnKey", "Key", "Ключ");
            Add("flags.columnType", "Type", "Тип");
            Add("flags.columnDefault", "Default value", "Значение по умолчанию");
            Add("flags.types", "bool|int|float|string", "bool|int|float|string");
            Add("flags.add", "Add flag", "Добавить флаг");
        }

        private void RegisterSimulation()
        {
            Add("simulation.title", "Simulation", "Симуляция");
            Add("simulation.overlay", "Overlay in Game view", "Оверлей во вкладке Game");
            Add("simulation.playMode", "Play Mode", "Play Mode");
            Add("simulation.device", "Device", "Устройство");
            Add("simulation.devices", "Desktop|Mobile", "Десктоп|Мобильное");
            Add("simulation.initializationDelay", "Initialization delay", "Задержка инициализации");
            Add("simulation.simulateInitializationFailure", "Simulate initialization failure", "Имитировать ошибку инициализации");
            Add("simulation.ads", "Ads", "Реклама");
            Add("simulation.behaviour", "Behaviour", "Поведение");
            Add("simulation.behaviours", "Ask every time|Use selected result", "Спрашивать каждый раз|Использовать выбранное");
            Add("simulation.leaderboards", "Leaderboards", "Лидерборды");
            Add("simulation.flags", "Flags", "Флаги");
            Add("simulation.noFlags", "Add flags in the Flags section to change them here.", "Добавь флаги в разделе «Флаги», и их можно будет менять здесь.");
            Add("simulation.entriesAbove", "Players above", "Игроков выше");
            Add("simulation.entriesBelow", "Players below", "Игроков ниже");
            Add("simulation.scoreStep", "Score step", "Шаг счёта");
            Add("simulation.interstitial", "Interstitial", "Interstitial");
            Add("simulation.interstitialResults", "Shown|Not shown|Failed", "Показана|Не показана|Ошибка");
            Add("simulation.rewarded", "Rewarded", "Rewarded");
            Add("simulation.rewardedResults", "Rewarded|Closed|Not shown|Failed", "Награда|Закрыта|Не показана|Ошибка");
            Add("simulation.adDuration", "Ad duration", "Длительность показа");
            Add("simulation.purchases", "Purchases", "Покупки");
            Add("simulation.result", "Result", "Результат");
            Add("simulation.purchaseResults", "Purchased|Cancelled|Failed", "Оплачена|Отменена|Ошибка");
            Add("simulation.player", "Player", "Игрок");
            Add("simulation.authorized", "Authorized", "Авторизован");
            Add("simulation.name", "Name", "Имя");
            Add("simulation.id", "Id", "Id");
            Add("simulation.saves", "Saves", "Сейвы");
            Add("simulation.emptySave", "Empty save on start", "Пустой сейв при старте");
        }

        private void RegisterSaves()
        {
            Add("saves.title", "Saves", "Сохранения");
            Add("saves.revision", "Revision {0}", "Ревизия {0}");
            Add("saves.size", "{0} KB", "{0} КБ");
            Add("saves.addKey", "Add key", "Добавить ключ");
            Add("saves.columnKey", "Key", "Ключ");
            Add("saves.columnType", "Type", "Тип");
            Add("saves.columnValue", "Value", "Значение");
            Add("saves.resetAll", "Reset all", "Сбросить всё");
            Add("saves.exportJson", "Export JSON", "Экспорт JSON");
            Add("saves.importJson", "Import JSON", "Импорт JSON");
            Add("saves.emptyTitle", "No save data yet", "Сохранений пока нет");
        }

        private void RegisterPackageManager()
        {
            Add("package.title", "Package Manager", "Менеджер пакетов");
            Add("package.update", "Update", "Обновить");
            Add("package.modules", "Modules", "Модули");
            Add("package.install", "Install", "Установить");
            Add("package.checkNow", "Check now", "Проверить сейчас");
        }

        private void RegisterAnalyzer()
        {
            Add("analyzer.title", "Code Analyzer", "Анализатор кода");
            Add("analyzer.folder", "Folder to scan", "Папка для сканирования");
            Add("analyzer.exclude", "Exclude", "Исключить");
            Add("analyzer.scan", "Scan", "Сканировать");
            Add("analyzer.open", "Open", "Открыть");
            Add("analyzer.replace", "Replace", "Заменить");
            Add("analyzer.replaceAll", "Replace all simple", "Заменить все простые");
            Add("analyzer.replaceAllNote", "Only unambiguous replacements, with confirmation.", "Только однозначные замены, с подтверждением.");
        }
    }
}
