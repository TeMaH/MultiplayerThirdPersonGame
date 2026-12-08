# Часть 8 из 9. Профиль `Duel` и проверка в игре

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** Бот находит соперника, включает прицел, держит дистанцию и стреляет очередями. С тестами.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Run bot behaviours from BotRunner"
```
Если коммита «Run bot behaviours from BotRunner» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 7» и закончи.

**Прочитай из репозитория** (созданы в прошлых частях, нужны их точные имена):
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/WanderBehaviour.cs`
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/StrafeBehaviour.cs`
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/BotBehaviourFactory.cs`
- `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs` (образец SetUp/TearDown)
- `Assets/_Game/Scripts/Runtime/Bots/BotContext.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotMath.cs`

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/DuelBehaviour.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/BotBehaviourFactory.cs`
- `Assets/_Game/Tests/EditMode/Bots/DuelBehaviourTests.cs(.meta)`
- `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs` (только если тест фабрики нужно расширить)
- `Assets/_Game/Resources/BotSettings.asset` (только aimErrorDegrees, lookGain, invertLookX/Y, aimToggleCooldown по итогам проверки)

**Нужен человек:** да: проверка Duel в игре.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Add Duel bot profile"` (порядок — раздел «Завершение части» в `00-common.md`).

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
| 25 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/DuelBehaviour.cs` | `1366370506574f04bfb62104c5bd2751` | 3.1 |
| 26 | `Assets/_Game/Tests/EditMode/Bots/DuelBehaviourTests.cs` | `921fc455fa874ef19f80dbf415a7036f` | 3.1 |

---

## Задачи

### Задача 3.1. `DuelBehaviour` и тесты

**Файлы:** `DuelBehaviour.cs` (GUID #25), `DuelBehaviourTests.cs` (GUID #26); правка `BotBehaviourFactory.cs`.

**Перечитай раздел 2.2.** Огонь работает только в режиме прицела и только по нажатию. Прицел — переключатель.

**Типы в файле:** перед классом, на верхнем уровне пространства имён `Game.Bots`, объяви
`public enum DuelState { Search, Engage }` (не вложенным в класс). Затем
`public sealed class DuelBehaviour : IBotBehaviour` с членами:
```csharp
public DuelState State { get; private set; } = DuelState.Search;
public string Name => "Duel";
public string DebugState { get; private set; } = "Search";

private readonly WanderBehaviour m_Search = new WanderBehaviour();
private ulong m_TargetId;
private float m_CandidateSince = -1f;
private float m_LastSeenTime;
private Vector2 m_AimOffset;
private float m_NextAimOffsetTime;
private float m_StrafeSign = 1f;
private float m_NextStrafeSwitchTime = -1f;
private bool m_WasAiming;
private float m_AimOnSince;
private float m_BurstEndTime = -1f;
private float m_PauseEndTime = -1f;
```

**`Reset`:** `State = Search`, `DebugState = "Search"`, `m_Search.Reset()`, все поля времени → начальные значения выше,
`m_WasAiming = false`.

**`Tick(context, settings)` по шагам:**
1. **Учёт прицела** (в любом состоянии):
   если `context.IsAiming && !m_WasAiming` → `m_AimOnSince = context.Time;`
   `m_WasAiming = context.IsAiming;`
2. Если `State == Search`:
   1. Если `context.TryGetNearestVisibleTarget(out t) && t.Distance <= settings.MaxEngageDistance`:
      - если `m_CandidateSince < 0f` → `m_CandidateSince = context.Time;`
      - если `context.Time - m_CandidateSince >= settings.ReactionTime` → `State = Engage; m_TargetId = t.ClientId; m_LastSeenTime = context.Time; m_CandidateSince = -1f;`
        (здесь и далее `Engage` и `Search` — это `DuelState.Engage` и `DuelState.Search`)
        **и сразу переходи к шагу 3 в этом же вызове `Tick`** (не возвращай команду поиска).
   2. Иначе `m_CandidateSince = -1f;`
   3. Если всё ещё `Search`: `return SearchCommand(context, settings);`
3. `State == Engage`:
   1. Если `!context.TryGetTarget(m_TargetId, out t)` (цель вышла или погибла) → `EnterSearch(); return SearchCommand(context, settings);`
   2. Если `t.IsVisible` → `m_LastSeenTime = context.Time;`
   3. Если `context.Time - m_LastSeenTime > settings.LoseTargetTime` → `EnterSearch(); return SearchCommand(context, settings);`
   4. **Разброс прицела:** если `context.Time >= m_NextAimOffsetTime` →
      `m_AimOffset = new Vector2(context.Range(-settings.AimErrorDegrees, settings.AimErrorDegrees), context.Range(-settings.AimErrorDegrees, settings.AimErrorDegrees));`
      `m_NextAimOffsetTime = context.Time + settings.AimErrorResampleInterval;`
   5. **Направление взгляда:**
      ```csharp
      Vector3 toTarget = t.AimPoint - context.CameraPosition;
      Vector3 right = BotMath.RightOf(toTarget);
      Vector3 look = Quaternion.AngleAxis(m_AimOffset.x, Vector3.up) * (Quaternion.AngleAxis(-m_AimOffset.y, right) * toTarget);
      ```
   6. **Движение:** смена стороны стрейфа — как в `StrafeBehaviour` (поля `m_StrafeSign`, `m_NextStrafeSwitchTime`,
      интервал `StrafeIntervalMin..Max`).
      ```csharp
      Vector3 flatToTarget = BotMath.Flatten(toTarget).normalized;
      Vector3 move = BotMath.RightOf(flatToTarget) * m_StrafeSign;
      if (t.Distance > settings.PreferredDistanceMax) move += flatToTarget;
      else if (t.Distance < settings.PreferredDistanceMin) move -= flatToTarget;
      move = move.normalized;
      ```
   7. **Огонь:**
      ```csharp
      float aimError = Vector3.Angle(context.CameraForward, toTarget);
      bool canFire = t.IsVisible && context.IsAiming
          && context.Time - m_AimOnSince >= settings.AimSettleTime
          && aimError <= settings.FireAngleThreshold;
      if (canFire && context.Time >= m_PauseEndTime)
      {
          m_BurstEndTime = context.Time + settings.BurstDuration;
          m_PauseEndTime = m_BurstEndTime + settings.BurstPause;
      }
      bool wantFire = canFire && context.Time < m_BurstEndTime;
      ```
      Ошибка прицела считается до **истинной** точки цели, а не до точки с разбросом. Так бот стреляет, когда
      камера близко к цели, а разброс даёт промахи.
   8. `DebugState = $"Engage {t.Name} {t.Distance:F1}m err {aimError:F1}°";`
   9. Вернуть:
      `new BotCommand { MoveDirection = move, HasLookDirection = true, LookDirection = look, WantAim = true, WantFire = wantFire }`.
4. `private void EnterSearch()`: `State = DuelState.Search; m_CandidateSince = -1f; m_BurstEndTime = -1f; m_PauseEndTime = -1f; m_Search.Reset();`
5. `private BotCommand SearchCommand(BotContext context, BotSettings settings)`:
   ```csharp
   BotCommand command = m_Search.Tick(context, settings);
   command.WantAim = false;
   command.WantFire = false;
   DebugState = "Search: " + m_Search.DebugState;
   return command;
   ```

`using UnityEngine;` нужен для `Vector2`, `Vector3`, `Quaternion`.

**Фабрика:** в `BotBehaviourFactory.Create` замени ветку `default` на
`case BotProfile.Duel: default: return new DuelBehaviour();` (две метки у одной ветки) и удали комментарий про задачу 3.1.

**Тесты** `DuelBehaviourTests` (`Game.Tests`), `[SetUp]`/`[TearDown]` с `BotSettings` как в `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs`.
Общая подготовка: `context = new BotContext { DeltaTime = 0.02f, CameraPosition = new Vector3(0, 1.2f, 0), CameraForward = Vector3.forward, CanShoot = true, Random = new System.Random(1) }`.
Цель по умолчанию: `new BotTarget { ClientId = 7, Name = "Host", AimPoint = new Vector3(0, 1.2f, 10), Distance = 10, IsVisible = true }`.
Один объект `context` и один `DuelBehaviour` на тест; перед каждым тиком меняй `context.Time`, `IsAiming`, `CameraForward`,
список `Targets`.

| Тест | Шаги | Ожидание |
|------|------|----------|
| `NoTargets_SearchesWithoutAiming` | `Tick(t=0)` без целей | `State == Search`, `WantAim == false`, `WantFire == false` |
| `VisibleTarget_EngagesAfterReactionTime` | цель видна; `Tick(t=0)`; `Tick(t=0.3)` | после первого `State == Search`; после второго `State == Engage`, `WantAim == true` |
| `Engaged_AimedAndSettled_Fires` | цель; `IsAiming=false`, `Tick(0)`; `IsAiming=true`, `Tick(0.3)`; `Tick(0.6)` | на третьем тике `WantFire == true` |
| `Engaged_NotAiming_DoesNotFire` | как выше, но `IsAiming=false` всегда | на третьем тике `WantFire == false`, `WantAim == true` |
| `Engaged_AimOff30Degrees_DoesNotFire` | как `Engaged_AimedAndSettled_Fires`, но перед третьим тиком `CameraForward = Quaternion.Euler(0, 30, 0) * Vector3.forward` | `WantFire == false` |
| `Engaged_BurstThenPause` | как `Engaged_AimedAndSettled_Fires`; затем `Tick(1.3)`; затем `Tick(1.6)` | на `t=0.6` огонь; на `t=1.3` `WantFire == false` (пауза до 1.55); на `t=1.6` `WantFire == true` |
| `TargetHidden_LosesItAfterLoseTime` | Engage к `t=0.3`; затем цель `IsVisible=false`; `Tick(1.0)`; `Tick(2.5)` | на `t=1.0` `State == Engage`; на `t=2.5` `State == Search` |
| `TargetGone_ReturnsToSearch` | Engage к `t=0.3`; очисти `Targets`; `Tick(0.4)` | `State == Search`, `WantFire == false` |
| `Factory_CreatesDuel` | `BotBehaviourFactory.Create(BotProfile.Duel)` | объект типа `DuelBehaviour` |

Расчёт времени в тестах: `ReactionTime = 0.25`, `AimSettleTime = 0.2`, `BurstDuration = 0.6`, `BurstPause = 0.35`,
`LoseTargetTime = 2`. Если поменяешь значения по умолчанию в `BotSettings`, тесты сломаются — не меняй их.

**Готово, когда:** все тесты зелёные.

### Задача 3.2. Ручная проверка Duel

**⛔ STOP — шаг человека.** Напиши человеку:

> Проверка Duel. Сцена `[BB] Shooter`, Main Editor с тегом `AutoHost`, Player 2 с тегом `Bot_Duel` (или `Bot`). Play.
> 1. Встаньте в поле зрения бота на 10–20 м. Бот должен повернуться, включить прицел и стрелять очередями.
>    У вашего персонажа уменьшается здоровье, видны красные цифры урона.
> 2. Отойдите за укрытие. Через ~2 секунды бот прекращает стрельбу и снова бродит (`[BOT] Duel | Playing | Search: ...`).
> 3. Убейте бота. После респавна он снова ищет вас.
> 4. Убейтесь сами. Пока вы мертвы, бот не стреляет в вас и ищет цель.
> Напишите, что работает, а что нет.

Реакция на ответ:
- Бот целится, но не стреляет → см. «Если что-то не работает», строку «нет выстрелов».
- Бот стреляет мимо всегда → уменьши `aimErrorDegrees` до `0.5`, попроси повторить.
- Бот вертится и не наводится → проверь `invertLookX/Y` в `BotSettings.asset`, уменьши `lookGain` до `0.2`.

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add Duel bot profile`.
Следующая часть: `Docs/BotMVP/09-acceptance.md`.
