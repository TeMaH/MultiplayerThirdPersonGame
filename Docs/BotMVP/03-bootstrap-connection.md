# Часть 3 из 9. Запуск и подключение: `BotBootstrap`, `AutoHostStarter`, `BotRunner`

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** Бот сам создаётся при теге `Bot*`, подключается к хосту и переподключается; тег `AutoHost` сам запускает хост.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add bot settings asset"
```
Если коммита «Add bot settings asset» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 2» и закончи.

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/BotBootstrap.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/AutoHostStarter.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs(.meta)`
- `ProjectSettings/VirtualProjectsConfig.json` (меняет человек через редактор)

**Нужен человек:** да: теги MPPM и первая проверка в игре.

**Коммит в конце:** `git add Assets/_Game ProjectSettings/VirtualProjectsConfig.json` и `git commit -m "Add bot bootstrap and auto connection"` (порядок — раздел «Завершение части» в `00-common.md`).

---

## Факты о шаблоне для этой части

### 2.4. Сеть и состояние игрока

| API | Где | Что даёт |
|-----|-----|----------|
| `GameNetworkManager.Instance` | `Blocks.Gameplay.Core` | Синглтон, наследник `NetworkManager` |
| `GameNetworkManager.StartClientConnection()` | | Запуск клиента. **Ничего не делает**, если `NetworkState.ConnectionState` не `None` и не `Failed` |
| `GameNetworkManager.StartHostConnection()` | | Запуск хоста, то же условие |
| `GameNetworkManager.Disconnect()` | | `Shutdown()` и состояние `None`. Работает из `Connecting` и `Connected` |
| `GameNetworkManager.NetworkState.ConnectionState` | | `GameNetworkManager.ConnectionStates`: `None`, `Connecting`, `Connected`, `Failed` |
| `NetworkManager.IsListening`, `IsConnectedClient`, `IsHost` | Netcode | Стандартные флаги |
| `NetworkManager.LocalClient.PlayerObject` | Netcode | `NetworkObject` своего игрока или `null` |
| `CorePlayerState` | `Blocks.Gameplay.Core` | `IsActive` (жив), `LifeState`, `PlayerName`, плюс `IsOwner`, `IsSpawned`, `OwnerClientId` от `NetworkBehaviour` |
| `GameManager.IsGameplayInputAllowed` | `Blocks.Gameplay.Core`, статическое | `true`, когда меню закрыто и идёт игра |

Состояние возвращается в `None` только через колбэк отключения локального клиента. Если оно застряло в
`Connecting`, нужно вызвать `Disconnect()` (задача 1.7).

В сцене `[BB] Shooter.unity` `GameManager` работает без Multiplayer Services (`isUsingMultiplayerServices: 0`
в префабе `Assets/Core/Prefabs/[BB] GameManager.prefab`). После подключения `GameManager` сам переводит меню
в `Playing`, респавн автоматический (`autoRespawn = true`, 5 с).

### 2.5. Теги Multiplayer Play Mode

- API: `Unity.Multiplayer.PlayMode.CurrentPlayer.ReadOnlyTags()` в модуле `UnityEngine.MultiplayerModule`
  (уже подключён к `Game.csproj`, ссылка в asmdef не нужна). Пространство имён пишется именно
  `Unity.Multiplayer.PlayMode` (с большой `M`). Старая документация пишет `Playmode` — это неверно для этой версии.
- Тип возвращаемого значения не проверен: это может быть `string` или коллекция строк. Код в задаче 1.3
  написан так, что компилируется в обоих случаях. Не меняй этот приём.
- Вызов оборачиваем в `#if UNITY_EDITOR`.
- Одному игроку назначается **один** тег, поэтому профиль кодируется в имени тега: `Bot_Strafe`.
- Теги создаёт человек в *Edit → Project Settings → Multiplayer → PlayMode → Player Tags*. Они сохраняются в
  `ProjectSettings/VirtualProjectsConfig.json` (сейчас там `"PlayerTags": []`). Назначаются тег игроку в окне
  *Window → Multiplayer → Multiplayer Play Mode*. Это хранится в `Library/` и в git не попадает.


---

## Файлы и GUID

| # | Путь | GUID для `.meta` | Задача |
|---|------|------------------|--------|
| 7 | `Assets/_Game/Scripts/Runtime/Bots/BotBootstrap.cs` | `608049874ca942b88de668a8cfea1a9e` | 1.6 |
| 8 | `Assets/_Game/Scripts/Runtime/Bots/AutoHostStarter.cs` | `c985bcae82a148d1a7c36422f0c81142` | 1.6 |
| 9 | `Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs` | `2704014cabe54e51bcdf7c5a25e09439` | 1.7, 2.6 |

---

## Задачи

### Задача 1.6. `BotBootstrap` и `AutoHostStarter`

**Файлы:** `BotBootstrap.cs` (GUID #7), `AutoHostStarter.cs` (GUID #8).

**`BotBootstrap`** — `public static class BotBootstrap`, пространство имён `Game.Bots`.

Один метод:
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
private static void Initialize()
```
Шаги внутри `Initialize`:
1. `var options = BotLaunchOptions.FromEnvironment();`
2. Если `!options.IsBot && !options.IsAutoHost` → `return` (обычный игрок: ничего не делаем и ничего не пишем в лог).
3. `string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;`
   Если `sceneName.Contains("MultiplayerSession")` → `Debug.LogWarning($"[Bot] Scene '{sceneName}' uses Multiplayer Services sessions; bots support direct connection scenes only. Bot disabled.");` и `return`.
4. Если `options.IsAutoHost`:
   - если `Object.FindAnyObjectByType<AutoHostStarter>() != null` → `return`;
   - создай `new GameObject("[Bot] AutoHost")`, вызови `Object.DontDestroyOnLoad(go)`, добавь `AutoHostStarter`;
   - `Debug.Log($"[Bot] AutoHost enabled (source: {options.Source})");` и `return`.
5. Если `BotRunner.Instance != null` → `return`.
6. `var settings = Resources.Load<BotSettings>(BotSettings.ResourcePath);`
   Если `null` → `Debug.LogError("[Bot] BotSettings not found at Assets/_Game/Resources/BotSettings.asset. Bot disabled.");` и `return`.
7. Если `options.HasUnknownProfile` → `Debug.LogWarning("[Bot] Unknown bot profile, using Duel.");`
8. Создай `new GameObject("[Bot] Runner")`, `Object.DontDestroyOnLoad(go)`,
   `go.AddComponent<BotRunner>().Initialize(options, settings);`
9. `Debug.Log($"[Bot] Enabled: profile {options.Profile} (source: {options.Source})");`

Почему `AfterSceneLoad`: к этому моменту в сцене уже есть `GameNetworkManager` и `GameManager`.

**`AutoHostStarter`** — `public class AutoHostStarter : MonoBehaviour`, пространство имён `Game.Bots`.
- Поле `private float m_NextAttemptTime;`
- `private void Update()`:
  1. `var nm = GameNetworkManager.Instance;` если `null` → `return`.
  2. Если `nm.IsListening` → `Debug.Log("[Bot] AutoHost: host is running.");`, `Destroy(gameObject);`, `return`.
  3. `var state = nm.NetworkState.ConnectionState;`
     если `state != GameNetworkManager.ConnectionStates.None && state != GameNetworkManager.ConnectionStates.Failed` → `return`.
  4. Если `Time.unscaledTime < m_NextAttemptTime` → `return`.
  5. `m_NextAttemptTime = Time.unscaledTime + 3f;` `Debug.Log("[Bot] AutoHost: starting host.");` `nm.StartHostConnection();`
- `using Blocks.Gameplay.Core; using UnityEngine;`

**Готово, когда:** компилируется вместе с заглушкой `BotRunner` из задачи 1.7 (делай 1.6 и 1.7 подряд, затем проверяй).

### Задача 1.7. `BotRunner`: подключение

**Файл:** `BotRunner.cs` (GUID #9). В этой задаче — только подключение и поиск своего игрока. Поведение
добавляется в задаче 2.6.

**Класс:** `public class BotRunner : MonoBehaviour`, пространство имён `Game.Bots`.
`using Blocks.Gameplay.Core; using Unity.Netcode; using UnityEngine;`

**Поля:**
```csharp
public static BotRunner Instance { get; private set; }

private BotLaunchOptions m_Options;
private BotSettings m_Settings;
private bool m_IsInitialized;
private float m_NextConnectTime;
private float m_ConnectStartedTime = -1f;
private bool m_WasConnected;
private NetworkObject m_PlayerObject;
private CorePlayerState m_PlayerState;
private bool m_WasActive;
private string m_Status = "Starting";
```

**Методы:**
1. Сброс статики:
   ```csharp
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   private static void ResetStatics() => Instance = null;
   ```
2. `public void Initialize(BotLaunchOptions options, BotSettings settings)`: сохрани параметры,
   `Instance = this;`, `m_IsInitialized = true;`.
3. `private void OnDestroy()`: если `Instance == this` → `Instance = null`.
4. `private void Update()`: если `!m_IsInitialized` → `return`; затем `UpdateConnection()`; если он вернул
   `false` → `return`; затем `UpdatePlayer()`.
5. `private bool UpdateConnection()` — возвращает `true`, когда клиент подключён:
   1. `var nm = GameNetworkManager.Instance;` если `null` → `m_Status = "Waiting for NetworkManager"`, `return false`.
   2. Если `nm.IsConnectedClient`:
      - если `!m_WasConnected` → `m_WasConnected = true; m_ConnectStartedTime = -1f; Debug.Log($"[Bot] Connected as client {nm.LocalClientId}.");`
      - `return true`.
   3. Если `m_WasConnected` (был подключён, теперь нет) → `m_WasConnected = false; m_PlayerObject = null; m_PlayerState = null; Debug.Log("[Bot] Disconnected. Will reconnect.");`
   4. `var state = nm.NetworkState.ConnectionState;`
   5. Если `state == GameNetworkManager.ConnectionStates.Connecting`:
      - если `m_ConnectStartedTime >= 0f && Time.unscaledTime - m_ConnectStartedTime > m_Settings.ConnectTimeout` →
        `Debug.LogWarning("[Bot] Connection timed out, retrying.");`, `nm.Disconnect();`, `m_ConnectStartedTime = -1f;`,
        `m_NextConnectTime = Time.unscaledTime + m_Settings.ConnectRetryInterval;`
      - `m_Status = "Connecting"`; `return false`.
   6. Если `nm.IsListening` (например, человек вручную запустил хост в окне бота) → `m_Status = "Network already running"`, `return false`.
   7. Если `Time.unscaledTime < m_NextConnectTime` → `m_Status = "Waiting to reconnect"`, `return false`.
   8. `m_NextConnectTime = Time.unscaledTime + m_Settings.ConnectRetryInterval;`
      `m_ConnectStartedTime = Time.unscaledTime;`
      `Debug.Log("[Bot] Connecting to host...");`
      `nm.StartClientConnection();`
      `m_Status = "Connecting"`; `return false`.

   Почему таймаут обязателен: `StartClientConnection()` ничего не делает, пока состояние `Connecting`, а в `None`
   оно возвращается только через колбэк отключения. Если колбэк не пришёл, без таймаута бот зависнет навсегда.
6. `private void UpdatePlayer()`:
   1. `var playerObject = NetworkManager.Singleton.LocalClient?.PlayerObject;`
      Если `null` → `m_Status = "Waiting for player spawn"`, `return`.
   2. Если `playerObject != m_PlayerObject`: `m_PlayerObject = playerObject;`
      `m_PlayerState = playerObject.GetComponent<CorePlayerState>();`
      `m_WasActive = false;`
      `Debug.Log($"[Bot] Player spawned: {playerObject.name}.");`
   3. `bool isActive = m_PlayerState != null && m_PlayerState.IsActive;`
      Если `isActive != m_WasActive`: лог `"[Bot] Player is active."` или `"[Bot] Player eliminated, waiting for respawn."`;
      `m_WasActive = isActive`.
   4. `m_Status = isActive ? "Playing" : "Dead"`.

**Готово, когда:** обе сборки компилируются (раздел 0.3).

### Задача 1.8. Теги MPPM и первая ручная проверка

**⛔ STOP — шаг человека.** Напиши человеку дословно:

> Нужна разовая настройка Multiplayer Play Mode:
> 1. Edit → Project Settings → Multiplayer → PlayMode → Player Tags: создайте теги `Bot`, `Bot_Idle`, `Bot_Strafe`,
>    `Bot_Wander`, `Bot_Duel`, `AutoHost` и нажмите Save.
> 2. Window → Multiplayer → Multiplayer Play Mode: отметьте Player 2 (Activate), назначьте ему тег `Bot_Idle`.
>    Основному редактору (Main Editor) назначьте тег `AutoHost`.
> 3. Откройте сцену `Assets/Shooter/TestScenes/[BB] Shooter.unity` и нажмите Play.
> 4. Ожидается: основной редактор сам запускает хост, через несколько секунд появляется второй персонаж и стоит
>    на месте. В консоли есть строки `[Bot] AutoHost enabled`, `[Bot] AutoHost: starting host.`, а в окне Player 2 —
>    `[Bot] Enabled: profile Idle`, `[Bot] Connecting to host...`, `[Bot] Connected as client ...`,
>    `[Bot] Player spawned: ...`, `[Bot] Player is active.`
> 5. Проверка переподключения: в окне основного редактора нажмите Esc и кнопку Disconnect, затем снова Start Host.
>    Бот должен переподключиться сам в течение ~15 секунд. Если кнопки Disconnect в меню нет, пропустите этот пункт
>    и напишите об этом.
> 6. Остановите Play и напишите, что получилось. Если чего-то нет, пришлите строки консоли с `[Bot]`.

После ответа человека проверь, что тег сохранился в файле:
```bash
cat ProjectSettings/VirtualProjectsConfig.json
```
Ожидается, что в `PlayerTags` есть все шесть тегов. Этот файл войдёт в коммит.

**Если человек пишет, что бот не подключается:** см. раздел «Если что-то не работает».

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add bot bootstrap and auto connection`.
Следующая часть: `Docs/BotMVP/04-math-context.md`.
