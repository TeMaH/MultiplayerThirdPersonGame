# Часть 2 из 9. Настройки бота: `BotSettings` и ассет

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** ScriptableObject с каналами ввода и параметрами, и ассет в `Resources`. Код и YAML даны целиком.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add bot launch options"
```
Если коммита «Add bot launch options» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 1» и закончи.

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs(.meta)`
- `Assets/_Game/Resources.meta`
- `Assets/_Game/Resources/BotSettings.asset(.meta)`

**Нужен человек:** нет.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Add bot settings asset"` (порядок — раздел «Завершение части» в `00-common.md`).

---

## Факты о шаблоне для этой части

### 2.1. Каналы ввода (ScriptableObject-события)

Все типы событий лежат в пространстве имён `Blocks.Gameplay.Core`.
API: `GameEvent.Raise()`, `GameEvent<T>.Raise(T value)`. `Vector2Event : GameEvent<Vector2>`,
`BoolEvent : GameEvent<bool>`. `GameEvent<T>` **не** наследует `GameEvent`.

| Поле в `BotSettings` | Тип | Ассет | GUID ассета | Кто слушает |
|---|---|---|---|---|
| `onMoveInput` | `Vector2Event` | `Assets/Core/GameEvents/Input/OnMoveInput.asset` | `a9096ef1199d14af0bd27800ad2e3ebf` | `CorePlayerManager` → `CoreMovement.SetMoveInput` |
| `onLookInput` | `Vector2Event` | `Assets/Core/GameEvents/Input/OnLookInput.asset` | `8af931367978e4bc9bae53b88856ff5b` | `CoreCameraController.SetLookInput` |
| `onJumpPressed` | `GameEvent` | `Assets/Core/GameEvents/Input/OnJumpPerformed.asset` | `84375de8d548d4a43a42608cffd89549` | `CorePlayerManager` |
| `onJumpReleased` | `GameEvent` | `Assets/Core/GameEvents/Input/OnJumpCanceled.asset` | `4c295680fb10f4080ae6688f6a96a009` | `CorePlayerManager` |
| `onSprintStateChanged` | `BoolEvent` | `Assets/Core/GameEvents/Input/OnSprintStateChanged.asset` | `c3ec94fe2e7dd47aaadddb5e98e7c375` | `CorePlayerManager` |
| `onPrimaryActionPressed` | `GameEvent` | `Assets/Core/GameEvents/Input/OnPrimaryActionPressed.asset` | `f48adbe17161042ef8cf65a5a455594a` | `WeaponController.HandleFirePressed` |
| `onPrimaryActionReleased` | `GameEvent` | `Assets/Core/GameEvents/Input/OnPrimaryActionReleased.asset` | `a670f0da4a4d64cea91ff13081e68da8` | `WeaponController.HandleFireReleased` |
| `onSecondaryActionPressed` | `GameEvent` | `Assets/Core/GameEvents/Input/OnSecondaryActionPressed.asset` | `7980b19c34cba49e0ab89edafbc46cce` | `ShooterAddon.HandleAimToggled` (переключает прицел) |
| `onReloadPressed` | `GameEvent` | `Assets/Core/GameEvents/Input/OnReloadPressed.asset` | `3e0323886fd3a48e69c7c781f9c35b41` | `WeaponController.HandleReloadPressed` |

Эти GUID совпадают со ссылками в `Assets/Shooter/Prefabs/[BB] ShooterPlayer.prefab`
(компоненты `CoreInputHandler`, `ShooterInputHandler`, `ShooterAddon`).


---

## Файлы и GUID

| # | Путь | GUID для `.meta` | Задача |
|---|------|------------------|--------|
| 4 | `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs` | `00b026ea36334df9bcf5c38bdd2f8c3c` | 1.4 |
| 5 | `Assets/_Game/Resources/` (папка) | `8d56a0492561459ca87caf3325d03b71` | 1.5 |
| 6 | `Assets/_Game/Resources/BotSettings.asset` | `6a5efba5df5e480b9d4c5ca7079aa76b` | 1.5 |

---

## Задачи

### Задача 1.4. `BotSettings`

**Файл:** `BotSettings.cs` (GUID #4).

Имена полей должны в точности совпадать с ассетом из задачи 1.5. Не переименовывай.

**Код (целиком):**
```csharp
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Input channels and tuning for the bot. The asset lives at Assets/_Game/Resources/BotSettings.asset
    /// and is loaded with <see cref="Resources.Load{T}(string)"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "BotSettings", menuName = "Game/Bots/Bot Settings")]
    public class BotSettings : ScriptableObject
    {
        #region Constants

        /// <summary>Path of the asset inside a Resources folder.</summary>
        public const string ResourcePath = "BotSettings";

        #endregion

        #region Fields & Properties

        [Header("Input Events (same assets as CoreInputHandler / ShooterInputHandler)")]
        [SerializeField] private Vector2Event onMoveInput;
        [SerializeField] private Vector2Event onLookInput;
        [SerializeField] private GameEvent onJumpPressed;
        [SerializeField] private GameEvent onJumpReleased;
        [SerializeField] private BoolEvent onSprintStateChanged;
        [SerializeField] private GameEvent onPrimaryActionPressed;
        [SerializeField] private GameEvent onPrimaryActionReleased;
        [Tooltip("Toggles aiming (ShooterAddon listens to it as onAimToggled).")]
        [SerializeField] private GameEvent onSecondaryActionPressed;
        [SerializeField] private GameEvent onReloadPressed;

        [Header("General")]
        [SerializeField] private BotProfile defaultProfile = BotProfile.Duel;
        [Tooltip("0 = new seed every run.")]
        [SerializeField] private int randomSeed;
        [SerializeField] private bool showOverlay = true;

        [Header("Connection")]
        [SerializeField] private float connectRetryInterval = 3f;
        [SerializeField] private float connectTimeout = 10f;

        [Header("Look")]
        [Tooltip("Max look input per second (degrees at sensitivity 1).")]
        [SerializeField] private float maxTurnSpeed = 360f;
        [Tooltip("Part of the angle error sent per frame.")]
        [SerializeField] private float lookGain = 0.35f;
        [Tooltip("Errors below this angle (degrees) are ignored.")]
        [SerializeField] private float lookDeadZone = 0.5f;
        [SerializeField] private bool invertLookX;
        [SerializeField] private bool invertLookY;

        [Header("Perception")]
        [SerializeField] private float targetScanInterval = 0.25f;
        [Tooltip("Height of the aim point above the target's feet.")]
        [SerializeField] private float aimPointHeight = 1.2f;
        [Tooltip("Height of the bot's eyes above its feet, for line of sight checks.")]
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float obstacleCheckDistance = 1.5f;
        [SerializeField] private float stuckCheckInterval = 1f;
        [SerializeField] private float stuckMinDistance = 0.3f;

        [Header("Movement")]
        [SerializeField] private float strafeIntervalMin = 1f;
        [SerializeField] private float strafeIntervalMax = 2f;
        [SerializeField] private float jumpChancePerSecond = 0.15f;
        [SerializeField] private float jumpHoldTime = 0.2f;
        [SerializeField] private float wanderTurnIntervalMin = 2f;
        [SerializeField] private float wanderTurnIntervalMax = 4f;

        [Header("Combat")]
        [SerializeField] private float reactionTime = 0.25f;
        [SerializeField] private float maxEngageDistance = 40f;
        [SerializeField] private float preferredDistanceMin = 6f;
        [SerializeField] private float preferredDistanceMax = 15f;
        [SerializeField] private float loseTargetTime = 2f;
        [SerializeField] private float aimErrorDegrees = 1.5f;
        [SerializeField] private float aimErrorResampleInterval = 0.5f;
        [SerializeField] private float fireAngleThreshold = 3f;
        [Tooltip("Time aiming must be on before the first shot.")]
        [SerializeField] private float aimSettleTime = 0.2f;
        [SerializeField] private float aimToggleCooldown = 0.4f;
        [SerializeField] private float burstDuration = 0.6f;
        [SerializeField] private float burstPause = 0.35f;

        public Vector2Event OnMoveInput => onMoveInput;
        public Vector2Event OnLookInput => onLookInput;
        public GameEvent OnJumpPressed => onJumpPressed;
        public GameEvent OnJumpReleased => onJumpReleased;
        public BoolEvent OnSprintStateChanged => onSprintStateChanged;
        public GameEvent OnPrimaryActionPressed => onPrimaryActionPressed;
        public GameEvent OnPrimaryActionReleased => onPrimaryActionReleased;
        public GameEvent OnSecondaryActionPressed => onSecondaryActionPressed;
        public GameEvent OnReloadPressed => onReloadPressed;

        public BotProfile DefaultProfile => defaultProfile;
        public int RandomSeed => randomSeed;
        public bool ShowOverlay => showOverlay;

        public float ConnectRetryInterval => connectRetryInterval;
        public float ConnectTimeout => connectTimeout;

        public float MaxTurnSpeed => maxTurnSpeed;
        public float LookGain => lookGain;
        public float LookDeadZone => lookDeadZone;
        public bool InvertLookX => invertLookX;
        public bool InvertLookY => invertLookY;

        public float TargetScanInterval => targetScanInterval;
        public float AimPointHeight => aimPointHeight;
        public float EyeHeight => eyeHeight;
        public float ObstacleCheckDistance => obstacleCheckDistance;
        public float StuckCheckInterval => stuckCheckInterval;
        public float StuckMinDistance => stuckMinDistance;

        public float StrafeIntervalMin => strafeIntervalMin;
        public float StrafeIntervalMax => strafeIntervalMax;
        public float JumpChancePerSecond => jumpChancePerSecond;
        public float JumpHoldTime => jumpHoldTime;
        public float WanderTurnIntervalMin => wanderTurnIntervalMin;
        public float WanderTurnIntervalMax => wanderTurnIntervalMax;

        public float ReactionTime => reactionTime;
        public float MaxEngageDistance => maxEngageDistance;
        public float PreferredDistanceMin => preferredDistanceMin;
        public float PreferredDistanceMax => preferredDistanceMax;
        public float LoseTargetTime => loseTargetTime;
        public float AimErrorDegrees => aimErrorDegrees;
        public float AimErrorResampleInterval => aimErrorResampleInterval;
        public float FireAngleThreshold => fireAngleThreshold;
        public float AimSettleTime => aimSettleTime;
        public float AimToggleCooldown => aimToggleCooldown;
        public float BurstDuration => burstDuration;
        public float BurstPause => burstPause;

        #endregion
    }
}
```

**Готово, когда:** `Game.csproj` компилируется (раздел 0.3).

### Задача 1.5. Ассет `BotSettings.asset`

Делай **только после того, как `BotSettings.cs` скомпилировался.**

**Шаги:**
1. Прочитай GUID из `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs.meta` (строка `guid:`). Ниже он обозначен
   `<BOTSETTINGS_CS_GUID>`. Ожидается `00b026ea36334df9bcf5c38bdd2f8c3c`, но верь файлу.
2. Создай `Assets/_Game/Resources.meta` (шаблон папки, GUID #5), затем папку `Assets/_Game/Resources/`.
3. Создай `Assets/_Game/Resources/BotSettings.asset.meta` (шаблон ScriptableObject, GUID #6).
4. Создай `Assets/_Game/Resources/BotSettings.asset` с содержимым ниже (подставь GUID скрипта):

```yaml
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: <BOTSETTINGS_CS_GUID>, type: 3}
  m_Name: BotSettings
  m_EditorClassIdentifier: 
  onMoveInput: {fileID: 11400000, guid: a9096ef1199d14af0bd27800ad2e3ebf, type: 2}
  onLookInput: {fileID: 11400000, guid: 8af931367978e4bc9bae53b88856ff5b, type: 2}
  onJumpPressed: {fileID: 11400000, guid: 84375de8d548d4a43a42608cffd89549, type: 2}
  onJumpReleased: {fileID: 11400000, guid: 4c295680fb10f4080ae6688f6a96a009, type: 2}
  onSprintStateChanged: {fileID: 11400000, guid: c3ec94fe2e7dd47aaadddb5e98e7c375, type: 2}
  onPrimaryActionPressed: {fileID: 11400000, guid: f48adbe17161042ef8cf65a5a455594a, type: 2}
  onPrimaryActionReleased: {fileID: 11400000, guid: a670f0da4a4d64cea91ff13081e68da8, type: 2}
  onSecondaryActionPressed: {fileID: 11400000, guid: 7980b19c34cba49e0ab89edafbc46cce, type: 2}
  onReloadPressed: {fileID: 11400000, guid: 3e0323886fd3a48e69c7c781f9c35b41, type: 2}
  defaultProfile: 3
  randomSeed: 0
  showOverlay: 1
  connectRetryInterval: 3
  connectTimeout: 10
  maxTurnSpeed: 360
  lookGain: 0.35
  lookDeadZone: 0.5
  invertLookX: 0
  invertLookY: 0
  targetScanInterval: 0.25
  aimPointHeight: 1.2
  eyeHeight: 1.6
  obstacleCheckDistance: 1.5
  stuckCheckInterval: 1
  stuckMinDistance: 0.3
  strafeIntervalMin: 1
  strafeIntervalMax: 2
  jumpChancePerSecond: 0.15
  jumpHoldTime: 0.2
  wanderTurnIntervalMin: 2
  wanderTurnIntervalMax: 4
  reactionTime: 0.25
  maxEngageDistance: 40
  preferredDistanceMin: 6
  preferredDistanceMax: 15
  loseTargetTime: 2
  aimErrorDegrees: 1.5
  aimErrorResampleInterval: 0.5
  fireAngleThreshold: 3
  aimSettleTime: 0.2
  aimToggleCooldown: 0.4
  burstDuration: 0.6
  burstPause: 0.35
```

5. Проверь, что все 9 GUID событий существуют:
   ```bash
   for g in a9096ef1199d14af0bd27800ad2e3ebf 8af931367978e4bc9bae53b88856ff5b 84375de8d548d4a43a42608cffd89549 4c295680fb10f4080ae6688f6a96a009 c3ec94fe2e7dd47aaadddb5e98e7c375 f48adbe17161042ef8cf65a5a455594a a670f0da4a4d64cea91ff13081e68da8 7980b19c34cba49e0ab89edafbc46cce 3e0323886fd3a48e69c7c781f9c35b41; do
     grep -rl "guid: $g" Assets/Core/GameEvents --include=*.meta >/dev/null || echo "MISSING $g"; done
   ```
   Ожидаемый вывод: пусто.

**Готово, когда:** файлы на месте; если сервер редактора доступен, после `script recompile` в консоли нет ошибок
импорта ассета. Окончательно ассет проверяется в части 3: без него бот пишет в лог `BotSettings not found`.

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add bot settings asset`.
Следующая часть: `Docs/BotMVP/03-bootstrap-connection.md`.
