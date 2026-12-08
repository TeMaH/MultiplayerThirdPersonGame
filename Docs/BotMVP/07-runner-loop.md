# Часть 7 из 9. Игровой цикл бота в `BotRunner` и проверка в игре

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** `BotRunner` каждый кадр собирает контекст, вызывает поведение и подаёт ввод; жёлтый оверлей в окне бота.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add bot perception and virtual input"
```
Если коммита «Add bot perception and virtual input» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 6» и закончи.

**Прочитай из репозитория** (созданы в прошлых частях, нужны их точные имена):
- `Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs` (его ты меняешь)
- `Assets/_Game/Scripts/Runtime/Bots/BotInput.cs` (только публичные члены)
- `Assets/_Game/Scripts/Runtime/Bots/BotPerception.cs` (только публичные члены)
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/IBotBehaviour.cs`

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs`
- `Assets/_Game/Resources/BotSettings.asset` (только поля invertLookX, invertLookY, lookGain по итогам проверки)

**Нужен человек:** да: проверка Idle, Strafe, Wander в игре.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Run bot behaviours from BotRunner"` (порядок — раздел «Завершение части» в `00-common.md`).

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


---

## Задачи

### Задача 2.6. `BotRunner`: игровой цикл и оверлей

**Файл:** `BotRunner.cs` (создан в части 3, дополняешь его). Здесь, и только здесь, используются типы Shooter:
`using Blocks.Gameplay.Shooter;`.

**Новые поля:**
```csharp
private IBotBehaviour m_Behaviour;
private BotPerception m_Perception;
private BotInput m_Input;
private readonly BotContext m_Context = new BotContext();
private AimController m_AimController;
private WeaponController m_WeaponController;
private GUIStyle m_OverlayStyle;
```

**Изменения:**
1. В `Initialize` после сохранения параметров:
   ```csharp
   int seed = settings.RandomSeed != 0 ? settings.RandomSeed : System.Environment.TickCount;
   m_Context.Random = new System.Random(seed);
   m_Behaviour = BotBehaviourFactory.Create(options.Profile);
   m_Perception = new BotPerception();
   m_Input = new BotInput(settings);
   Debug.Log($"[Bot] Behaviour {m_Behaviour.Name}, seed {seed}.");
   ```
2. В `UpdateConnection`, в ветке, где `m_WasConnected` был `true`, а клиент уже не подключён (там пишется лог `[Bot] Disconnected. Will reconnect.`), добавь `m_Input.ReleaseAll();`.
3. В `UpdatePlayer`, в ветке `if (playerObject != m_PlayerObject)` (там пишется лог `[Bot] Player spawned`) добавь:
   ```csharp
   m_AimController = playerObject.GetComponentInChildren<AimController>();
   m_WeaponController = playerObject.GetComponentInChildren<WeaponController>();
   m_Behaviour.Reset();
   m_Perception.Reset();
   ```
4. В `UpdatePlayer`, в ветке `if (isActive != m_WasActive)`: при переходе в «активен» добавь `m_Behaviour.Reset();`, при переходе в
   «не активен» — `m_Input.ReleaseAll();`.
5. В конце `UpdatePlayer`, если игрок активен:
   1. Если `!GameManager.IsGameplayInputAllowed` → `m_Input.ReleaseAll(); m_Status = "Menu open"; return;`
   2. `Camera camera = Camera.main;` если `null` → `m_Status = "No camera"; return;`
   3. Заполни контекст:
      ```csharp
      m_Context.Time = Time.time;
      m_Context.DeltaTime = Time.deltaTime;
      m_Context.SelfPosition = m_PlayerState.transform.position;
      m_Context.CameraPosition = camera.transform.position;
      m_Context.CameraForward = camera.transform.forward;
      m_Context.CanShoot = m_AimController != null && m_WeaponController != null;
      m_Context.IsAiming = m_AimController != null && m_AimController.IsAiming;
      m_Perception.Fill(m_Context, m_PlayerState, m_Input.LastMoveDirection, m_Settings);
      ```
   4. `BotCommand command = m_Behaviour.Tick(m_Context, m_Settings);`
   5. `m_Input.Apply(command, m_Context);`
6. Оверлей:
   ```csharp
   private void OnGUI()
   {
       if (!m_IsInitialized || !m_Settings.ShowOverlay) return;
       if (m_OverlayStyle == null)
       {
           m_OverlayStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };
           m_OverlayStyle.normal.textColor = Color.yellow;
       }
       string behaviourState = m_Behaviour != null ? m_Behaviour.DebugState : "-";
       GUI.Label(new Rect(10f, 10f, 1200f, 24f), $"[BOT] {m_Options.Profile} | {m_Status} | {behaviourState} | aim {m_Context.IsAiming} | targets {m_Context.Targets.Count}", m_OverlayStyle);
   }
   ```
7. `OnDestroy`: перед обнулением `Instance` вызови `m_Input?.ReleaseAll();`.

**Готово, когда:** обе сборки компилируются, все тесты зелёные.

### Задача 2.7. Ручная проверка этапа 2

**⛔ STOP — шаг человека.** Напиши человеку:

> Проверка профилей Idle, Strafe, Wander. Сцена `[BB] Shooter`, у Main Editor тег `AutoHost`, Player 2 активен.
> 1. Тег Player 2 = `Bot_Idle`. Play. Подойдите своим персонажем к боту: камера бота должна поворачиваться к вам
>    (в окне Player 2 вверху жёлтая строка `[BOT] Idle | Playing | Watching ...`).
> 2. Тег `Bot_Strafe`. Play. Бот ходит влево-вправо и иногда прыгает. В окне хоста движение плавное, без рывков.
> 3. Тег `Bot_Wander`. Play. Бот бегает по уровню, отворачивает от стен, застряв — прыгает.
> 4. Убейте бота: через ~5 секунд он появляется снова и продолжает.
> Напишите, что работает, а что нет. Если камера бота отворачивается от вас вместо поворота к вам, напишите, по какой
> оси: влево-вправо или вверх-вниз.

Реакция на ответ:
- Камера отворачивается по горизонтали → в `Assets/_Game/Resources/BotSettings.asset` поставь `invertLookX: 1`.
  По вертикали → `invertLookY: 1`. Попроси повторить проверку 1.
- Камера «дрожит» около цели → уменьши `lookGain` до `0.2`. Попроси повторить.
- Остальное → раздел «Если что-то не работает».

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Run bot behaviours from BotRunner`.
Следующая часть: `Docs/BotMVP/08-duel.md`.
