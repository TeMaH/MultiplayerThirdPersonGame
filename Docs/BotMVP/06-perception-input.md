# Часть 6 из 9. Восприятие и виртуальный ввод: `BotPerception`, `BotInput`

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** Поиск видимых соперников, препятствий и застревания; перевод команды бота в события ввода шаблона.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add Idle, Strafe and Wander bot behaviours"
```
Если коммита «Add Idle, Strafe and Wander bot behaviours» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 5» и закончи.

**Прочитай из репозитория** (созданы в прошлых частях, нужны их точные имена):
- `Assets/_Game/Scripts/Runtime/Bots/BotContext.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotMath.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs` (только свойства)

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/BotPerception.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/BotInput.cs(.meta)`

**Нужен человек:** нет.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Add bot perception and virtual input"` (порядок — раздел «Завершение части» в `00-common.md`).

---

## Факты о шаблоне для этой части

### 2.2. Стрельба и прицел (Shooter)

Это главные ограничения. Не меняй поведение шаблона, чтобы их обойти.

1. `WeaponController.HandleFirePressed` (`Assets/Shooter/Scripts/Runtime/Components/WeaponController.cs`,
   строки 274–290) **отклоняет выстрел, если игрок не в режиме прицеливания** (`!m_IsAiming`), и срабатывает
   **только в момент нажатия**. Если нажать огонь до включения прицела, выстрела не будет, пока кнопку не
   отпустить и не нажать снова.
2. Прицел — это **переключатель** на событии `OnSecondaryActionPressed`
   (`ShooterAddon.HandleAimToggled`, `Assets/Shooter/Scripts/Runtime/Framework/ShooterAddon.cs`, строки 198–227).
   Каждое поднятие события меняет состояние на противоположное. Во время перезарядки переключение игнорируется.
3. Текущее состояние прицела читается через `AimController.IsAiming` (`public bool`, компонент на префабе игрока).
4. То же событие `OnSecondaryActionPressed` подключено как `onInteractPressed` у аддона взаимодействий.
   Это известный побочный эффект шаблона, **не исправляй его**.
5. Пока кнопка огня удерживается, направление стрельбы обновляется каждый кадр (`ModularWeapon`, строка 134).
   Удерживать огонь во время поворота можно.
6. Нажатие огня при пустом магазине само запускает перезарядку (`ModularWeapon.Fire`, строки 205–211).
   Отдельно нажимать Reload не нужно.
7. Прицельная точка — луч из центра экрана `Camera.main` (`AimController`, строка 404).
   **Бот целится, поворачивая камеру через Look.**

### 2.3. Движение и камера

1. `CoreMovement.directionMode` по умолчанию `CameraRelative`: Move — это `Vector2`, где `y` — вперёд
   относительно камеры, `x` — вправо.
2. `CoreCameraController.SetLookInput(Vector2 lookInput)` (строки 147–155) **прибавляет** к углам камеры
   `lookInput.x * sensitivity` по горизонтали и `-lookInput.y * sensitivity` по вертикали при каждом вызове.
   Положительный `x` поворачивает вправо, положительный `y` — вверх. Чувствительность зависит от режима
   камеры (в режиме прицела `ShooterAddon.aimSensitivity = 0.5`). Поэтому бот целится замкнутым контуром:
   каждый кадр считает угловую ошибку и посылает часть её.
3. Камера применяет углы в `LateUpdate`, поэтому эффект Look виден в следующем кадре.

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

### 2.6. Сборки

| Сборка | asmdef | Ссылки |
|--------|--------|--------|
| `Game` | `Assets/_Game/Scripts/Runtime/Game.asmdef` | Core, Shooter, Platformer, Netcode, Collections, Input System, Cinemachine, TextMeshPro. **Менять не нужно** |
| `Game.Tests.EditMode` | `Assets/_Game/Tests/EditMode/Game.Tests.EditMode.asmdef` | `Game` (`dca75e200c8aa5586fd5056de7e8f073`), Core (`ef87a43ecdba048edb51f3a3e5f7c971`), Netcode (`1491147abca9d7d4bb7105af628b223e`). **Менять не нужно** |

Следствие: тестовая сборка **не видит Shooter**. Типы, которые используют тесты (`BotLaunchOptions`, `BotMath`,
`BotContext`, `BotCommand`, `BotSettings`, поведения), не должны упоминать типы Shooter в публичных сигнатурах.
Типы Shooter (`AimController`, `WeaponController`) использует **только** `BotRunner` (задача 2.6).


---

## Файлы и GUID

| # | Путь | GUID для `.meta` | Задача |
|---|------|------------------|--------|
| 23 | `Assets/_Game/Scripts/Runtime/Bots/BotPerception.cs` | `93e6acf0a23c4b4a8fed61dfd1598a89` | 2.4 |
| 24 | `Assets/_Game/Scripts/Runtime/Bots/BotInput.cs` | `876b5a2f031041848f8c3e76514f2a4c` | 2.5 |

---

## Задачи

### Задача 2.4. `BotPerception`

**Файл:** `BotPerception.cs` (GUID #23). `public sealed class BotPerception`, `Game.Bots`.
`using Blocks.Gameplay.Core; using UnityEngine;`. **Не используй типы Shooter.**

**Поля:**
```csharp
private readonly System.Collections.Generic.List<CorePlayerState> m_Players = new System.Collections.Generic.List<CorePlayerState>();
private readonly RaycastHit[] m_Hits = new RaycastHit[16];
private float m_NextScanTime;
private Vector3 m_LastStuckCheckPosition;
private float m_NextStuckCheckTime = -1f;
```

**Метод:**
```csharp
public void Fill(BotContext context, CorePlayerState self, Vector3 lastMoveDirection, BotSettings settings)
```
`context.Time`, `SelfPosition`, `CameraPosition`, `CameraForward` к этому моменту уже заполнил `BotRunner`.

Шаги:
1. **Список игроков.** Если `context.Time >= m_NextScanTime`:
   `m_NextScanTime = context.Time + settings.TargetScanInterval;`
   `m_Players.Clear(); m_Players.AddRange(Object.FindObjectsByType<CorePlayerState>());`
   Если перегрузка без параметров не компилируется, используй
   `Object.FindObjectsByType<CorePlayerState>(FindObjectsSortMode.None)`.
2. **Цели.** `context.Targets.Clear();` для каждого `p` в `m_Players`:
   - пропусти, если `p == null`, `p == self`, `!p.IsSpawned` или `!p.IsActive`;
   - `Vector3 aimPoint = p.transform.position + Vector3.up * settings.AimPointHeight;`
   - `Vector3 eye = self.transform.position + Vector3.up * settings.EyeHeight;`
   - добавь `new BotTarget { ClientId = p.OwnerClientId, Name = p.PlayerName, AimPoint = aimPoint, Distance = Vector3.Distance(eye, aimPoint), IsVisible = HasLineOfSight(eye, aimPoint, self, p) }`.
3. **Препятствие.** `Vector3 flatMove = BotMath.Flatten(lastMoveDirection);`
   если `flatMove.sqrMagnitude > 0.01f`:
   `Vector3 origin = self.transform.position + Vector3.up * 0.5f;`
   `context.ObstacleAhead = FirstHitOwner(origin, flatMove.normalized, settings.ObstacleCheckDistance, self, out _) ;`
   иначе `context.ObstacleAhead = false`.
4. **Застревание.** `context.IsStuck = false;`
   если `m_NextStuckCheckTime < 0f` → `m_NextStuckCheckTime = context.Time + settings.StuckCheckInterval; m_LastStuckCheckPosition = self.transform.position;`
   иначе если `context.Time >= m_NextStuckCheckTime`:
   `float moved = BotMath.Flatten(self.transform.position - m_LastStuckCheckPosition).magnitude;`
   `context.IsStuck = flatMove.sqrMagnitude > 0.01f && moved < settings.StuckMinDistance;`
   `m_LastStuckCheckPosition = self.transform.position; m_NextStuckCheckTime = context.Time + settings.StuckCheckInterval;`
5. Публичный метод `public void Reset()`: `m_NextScanTime = 0f; m_NextStuckCheckTime = -1f; m_Players.Clear();`

**Приватные методы:**
- `private bool HasLineOfSight(Vector3 from, Vector3 to, CorePlayerState self, CorePlayerState target)`:
  `Vector3 delta = to - from;` если `delta.sqrMagnitude < 1e-4f` → `true`.
  Если `!FirstHitOwner(from, delta.normalized, delta.magnitude, self, out CorePlayerState owner)` → `true` (ничего не мешает).
  Иначе вернуть `owner == target` (первое, во что попал луч, — сама цель).
- `private bool FirstHitOwner(Vector3 origin, Vector3 direction, float distance, CorePlayerState self, out CorePlayerState owner)`:
  1. `int count = Physics.RaycastNonAlloc(origin, direction, m_Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);`
  2. Отсортируй первые `count` элементов по `distance`: `System.Array.Sort(m_Hits, 0, count, k_DistanceComparer);`
     где `private static readonly System.Collections.Generic.IComparer<RaycastHit> k_DistanceComparer = System.Collections.Generic.Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));`
  3. Для каждого из первых `count`: `var hitOwner = m_Hits[i].collider.GetComponentInParent<CorePlayerState>();`
     если `hitOwner == self` → пропусти (это свой персонаж); иначе `owner = hitOwner; return true;`
  4. `owner = null; return false;`

  Возврат `true` значит «луч во что-то попал (не в себя)», `owner` — игрок, которому принадлежит этот коллайдер,
  или `null` для стены. В шаге 3 метода `Fill` `out _` отбрасывает владельца: для препятствия важен только факт попадания.

**Готово, когда:** компилируется. Отдельных тестов нет (нужна физика сцены), проверка в игре — в части 7.

### Задача 2.5. `BotInput`

**Файл:** `BotInput.cs` (GUID #24). `public sealed class BotInput`, `Game.Bots`, `using UnityEngine;`.
**Не используй типы Shooter** (состояние прицела приходит в `BotContext.IsAiming`).

**Жёсткое требование и причина.** В процессе бота продолжает работать настоящий `CoreInputHandler`. При смене
состояния меню он выключает карту ввода, и та поднимает события отмены в те же каналы: Move = ноль, Sprint = false,
PrimaryActionReleased. Мышь и клавиатура в окне бота тоже пишут в эти каналы. Поэтому:
- **Move и Sprint поднимаются каждый кадр**, а не только при изменении. Не оптимизируй это.
- **Огонь нажимается заново в начале каждой очереди** (это обеспечивает `DuelBehaviour`: между очередями `WantFire = false`).

**Поля:**
```csharp
private readonly BotSettings m_Settings;
private bool m_FireHeld;
private bool m_SprintHeld;
private float m_JumpReleaseTime = -1f;
private float m_NextAimToggleTime;
public Vector3 LastMoveDirection { get; private set; }
```

**Конструктор:** `public BotInput(BotSettings settings)`.

**`public void Apply(BotCommand command, BotContext context)`** по шагам:
1. **Move:** `Vector2 move = BotMath.WorldToMoveInput(command.MoveDirection, context.CameraForward);`
   `m_Settings.OnMoveInput.Raise(move);` (каждый кадр). `LastMoveDirection = BotMath.Flatten(command.MoveDirection);`
2. **Sprint:** `m_Settings.OnSprintStateChanged.Raise(command.Sprint); m_SprintHeld = command.Sprint;` (каждый кадр).
3. **Jump:** если `m_JumpReleaseTime >= 0f && context.Time >= m_JumpReleaseTime` → `m_Settings.OnJumpReleased.Raise(); m_JumpReleaseTime = -1f;`
   затем если `command.Jump && m_JumpReleaseTime < 0f` → `m_Settings.OnJumpPressed.Raise(); m_JumpReleaseTime = context.Time + m_Settings.JumpHoldTime;`
4. **Look:** если `command.HasLookDirection`:
   ```csharp
   float yaw = BotMath.YawError(context.CameraForward, command.LookDirection);
   float pitch = BotMath.PitchError(context.CameraForward, command.LookDirection);
   Vector2 delta = BotMath.LookDelta(yaw, pitch, m_Settings.LookGain, m_Settings.MaxTurnSpeed * context.DeltaTime, m_Settings.LookDeadZone);
   if (m_Settings.InvertLookX) delta.x = -delta.x;
   if (m_Settings.InvertLookY) delta.y = -delta.y;
   if (delta != Vector2.zero) m_Settings.OnLookInput.Raise(delta);
   ```
5. **Aim:** если `context.CanShoot && command.WantAim != context.IsAiming && context.Time >= m_NextAimToggleTime` →
   `m_Settings.OnSecondaryActionPressed.Raise(); m_NextAimToggleTime = context.Time + m_Settings.AimToggleCooldown;`
   (Событие — переключатель, поэтому поднимаем его, только когда желаемое и фактическое состояние расходятся.
   Пауза нужна, потому что `IsAiming` обновляется не мгновенно.)
6. **Fire:** `bool hold = command.WantFire && context.CanShoot && context.IsAiming;`
   если `hold && !m_FireHeld` → `m_Settings.OnPrimaryActionPressed.Raise(); m_FireHeld = true;`
   иначе если `!hold && m_FireHeld` → `m_Settings.OnPrimaryActionReleased.Raise(); m_FireHeld = false;`

**`public void ReleaseAll()`** — отпустить всё (смерть, меню, отключение). Вызывается каждый кадр, пока игрок
мёртв или открыто меню, поэтому Move = ноль тоже поднимается каждый кадр:
- `m_Settings.OnMoveInput.Raise(Vector2.zero); LastMoveDirection = Vector3.zero;`
- если `m_SprintHeld` → `m_Settings.OnSprintStateChanged.Raise(false); m_SprintHeld = false;`
- если `m_FireHeld` → `m_Settings.OnPrimaryActionReleased.Raise(); m_FireHeld = false;`
- если `m_JumpReleaseTime >= 0f` → `m_Settings.OnJumpReleased.Raise(); m_JumpReleaseTime = -1f;`

**Готово, когда:** компилируется.

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add bot perception and virtual input`.
Следующая часть: `Docs/BotMVP/07-runner-loop.md`.
