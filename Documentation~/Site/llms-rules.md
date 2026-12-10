## Правила для ИИ-ассистентов

- Все обращения к площадке делаются только через статический класс `EloraSDK`: Ads, Data, Payments, Leaderboards, Flags, Language, GameEvents, Pause, Time, Audio, Player, Platform, Device, Review, GameLabel, Links.
- SDK запускается один раз в первой сцене: `if (EloraSDK.IsCreated == false) EloraSDK.Create();`, дальше `EloraSDK.WhenReady(...)`. Когда игрок может играть, вызывается `EloraSDK.GameEvents.GameReady()`.
- До `EloraSDK.WhenReady` к модулям обращаться нельзя. Отписки от событий в `OnDisable` оборачиваются в `if (EloraSDK.IsCreated)`.
- Вместо `PlayerPrefs` используется `EloraSDK.Data`, вместо `Time.timeScale` используется `EloraSDK.Time.Scale`, вместо `AudioListener.volume` и `AudioListener.pause` используются `EloraSDK.Audio.Volume` и `EloraSDK.Audio.Paused`, вместо `Cursor` используется `EloraSDK.Device`.
- Результаты приходят в колбэках: `Action<AdResult>`, `Action<bool>`, у покупок `onSuccess` и `onError`. У SDK нет async/await. Вызов неподдерживаемой возможности не бросает исключений.
- Перед рекламой и оплатой игру и звук останавливать не нужно: SDK делает это сам.
- Награда за rewarded выдаётся только при `AdResult.Rewarded`.
- Покупка: `EloraSDK.Payments.Purchase(productId, onSuccess, onError)`. Товар выдаётся в `onSuccess` и сохраняется через `EloraSDK.Data`. Цена берётся из `GetProductData(productId).Formatted`.
- Невыданные покупки восстанавливаются один раз после `WhenReady`: `EloraSDK.Payments.RestorePurchases(restoreData => { foreach (string id in restoreData.PendingProducts) restoreData.RestoreProduct(id, () => GiveProduct(id)); });`. Аргумент может быть `null`.
- Часто меняющиеся значения пишутся как `EloraSDK.Data.SetInt(key, value, important: false)`.
- Своё меню паузы: `EloraSDK.Time.Scale = 0f`, `EloraSDK.Audio.Paused = true`, `EloraSDK.GameEvents.GameplayStopped()`. При закрытии значения возвращаются и вызывается `GameplayStarted()`.
- Возможности площадки проверяются через `IsSupported` модуля и `EloraSDK.Platform.Supports(Capability...)`, а не через define-символы и не по названию площадки.
- Идентификаторы товаров, таблиц рекордов и флагов берутся из сгенерированных классов `ProductIds`, `LeaderboardIds` и `FlagKeys`.
- Готовые примеры всех вызовов лежат в сэмпле пакета Examples: Unity Package Manager, Elora SDK, Samples, Examples.
