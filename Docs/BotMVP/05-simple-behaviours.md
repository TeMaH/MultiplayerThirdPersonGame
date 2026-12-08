# Часть 5 из 9. Простые поведения: `Idle`, `Strafe`, `Wander` и фабрика

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** Три профиля поведения по пошаговым алгоритмам, фабрика профилей и тесты.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add bot math, command and context"
```
Если коммита «Add bot math, command and context» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 4» и закончи.

**Прочитай из репозитория** (созданы в прошлых частях, нужны их точные имена):
- `Assets/_Game/Scripts/Runtime/Bots/BotContext.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotMath.cs`
- `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs` (только свойства)

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours.meta`
- `Assets/_Game/Scripts/Runtime/Bots/Behaviours/*.cs(.meta)`
- `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs(.meta)`

**Нужен человек:** нет.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Add Idle, Strafe and Wander bot behaviours"` (порядок — раздел «Завершение части» в `00-common.md`).

---

## Факты о шаблоне для этой части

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
| 16 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/` (папка) | `9de5fb8c159f46528ff2da50659786df` | 2.3 |
| 17 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/IBotBehaviour.cs` | `bd1ffe5303254641af5cdc252e54abc6` | 2.3 |
| 18 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/IdleBehaviour.cs` | `4a2d3b6517924f30a0960307551d669a` | 2.3 |
| 19 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/StrafeBehaviour.cs` | `cabb1a726c27479aa4b3d467a006df5b` | 2.3 |
| 20 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/WanderBehaviour.cs` | `ecb6a720b36544fe9522cbb19aa49ed8` | 2.3 |
| 21 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/BotBehaviourFactory.cs` | `9d60c5e4912542a3ab20def3d779074d` | 2.3, 3.1 |
| 22 | `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs` | `ab8b5ec2f4e54d7fa7c2e787875e0cac` | 2.3 |

---

## Задачи

### Задача 2.3. Поведения `Idle`, `Strafe`, `Wander`, фабрика и тесты

**Файлы:** папка `Behaviours/` (GUID #16), `IBotBehaviour.cs` (#17), `IdleBehaviour.cs` (#18), `StrafeBehaviour.cs` (#19),
`WanderBehaviour.cs` (#20), `BotBehaviourFactory.cs` (#21), тесты `BotBehaviourTests.cs` (#22).
Все в пространстве имён `Game.Bots`.

**`IBotBehaviour.cs` (целиком):**
```csharp
namespace Game.Bots
{
    /// <summary>
    /// One bot profile. Called once per frame while the bot's player is alive.
    /// </summary>
    public interface IBotBehaviour
    {
        /// <summary>Profile name for logs and the overlay.</summary>
        string Name { get; }

        /// <summary>Short state text for the overlay.</summary>
        string DebugState { get; }

        /// <summary>Forgets all state. Called on spawn and respawn.</summary>
        void Reset();

        /// <summary>Decides what to do this frame.</summary>
        BotCommand Tick(BotContext context, BotSettings settings);
    }
}
```

Общий помощник «смотреть на цель» (повтори в каждом поведении как приватный метод или вынеси в
`internal static class BehaviourUtils` в файле `IBotBehaviour.cs`, на твой выбор):
`direction = target.AimPoint - context.CameraPosition`.

**`IdleBehaviour`** — `public sealed class IdleBehaviour : IBotBehaviour`.
- `Name => "Idle"`.
- `Tick`: если `context.TryGetNearestVisibleTarget(out t)` → `DebugState = $"Watching {t.Name} {t.Distance:F1}m"`,
  вернуть `BotCommand.LookAt(t.AimPoint - context.CameraPosition)`. Иначе `DebugState = "Idle"`, вернуть `default`.
- `Reset`: `DebugState = "Idle"`.

**`StrafeBehaviour`** — `public sealed class StrafeBehaviour : IBotBehaviour`.
- Поля: `private float m_Sign = 1f; private float m_NextSwitchTime = -1f;`
- `Name => "Strafe"`.
- `Reset`: `m_Sign = 1f; m_NextSwitchTime = -1f;`
- `Tick` по шагам:
  1. Если `m_NextSwitchTime < 0f` → `m_NextSwitchTime = context.Time + context.Range(settings.StrafeIntervalMin, settings.StrafeIntervalMax);`
  2. Иначе если `context.Time >= m_NextSwitchTime` → `m_Sign = -m_Sign;` и новое `m_NextSwitchTime` как в шаге 1.
  3. `var command = default(BotCommand);`
     если есть ближайшая видимая цель → `command = BotCommand.LookAt(...)`.
  4. `command.MoveDirection = BotMath.RightOf(context.CameraForward) * m_Sign;`
  5. `command.Jump = context.Random.NextDouble() < settings.JumpChancePerSecond * context.DeltaTime;`
  6. `DebugState = m_Sign > 0f ? "Strafe right" : "Strafe left";` вернуть `command`.

**`WanderBehaviour`** — `public sealed class WanderBehaviour : IBotBehaviour`.
- Поля: `private Vector3 m_Heading; private float m_NextTurnTime = -1f;`
- `Name => "Wander"`.
- `Reset`: `m_Heading = Vector3.zero; m_NextTurnTime = -1f;`
- Приватный метод `Turn(BotContext context, float minDegrees, float maxDegrees)`:
  `float angle = context.Range(minDegrees, maxDegrees) * (context.Random.NextDouble() < 0.5 ? -1f : 1f);`
  `m_Heading = Quaternion.AngleAxis(angle, Vector3.up) * m_Heading;`
- `Tick` по шагам:
  1. Если `m_Heading == Vector3.zero` → `m_Heading = BotMath.Flatten(context.CameraForward).normalized;`
     если и он нулевой → `m_Heading = Vector3.forward;`
     `m_NextTurnTime = context.Time + context.Range(settings.WanderTurnIntervalMin, settings.WanderTurnIntervalMax);`
  2. `bool jump = false;`
  3. Если `context.IsStuck` → `jump = true; Turn(context, 90f, 180f); DebugState = "Stuck, jumping";`
  4. Иначе если `context.ObstacleAhead` → `Turn(context, 90f, 180f); DebugState = "Avoiding obstacle";`
  5. Иначе если `context.Time >= m_NextTurnTime` → `Turn(context, 30f, 120f); DebugState = "Wandering";`
  6. Иначе `DebugState = "Wandering"`.
  7. В шагах 3–5 после поворота обнови `m_NextTurnTime` как в шаге 1.
  8. Вернуть `new BotCommand { MoveDirection = m_Heading, Jump = jump, HasLookDirection = true, LookDirection = m_Heading }`.

**`BotBehaviourFactory.cs`:**
```csharp
namespace Game.Bots
{
    /// <summary>Creates the behaviour for a profile.</summary>
    public static class BotBehaviourFactory
    {
        public static IBotBehaviour Create(BotProfile profile)
        {
            switch (profile)
            {
                case BotProfile.Idle: return new IdleBehaviour();
                case BotProfile.Strafe: return new StrafeBehaviour();
                case BotProfile.Wander: return new WanderBehaviour();
                default: return new WanderBehaviour(); // Duel is added in task 3.1
            }
        }
    }
}
```

**Тесты** `BotBehaviourTests` (`Game.Tests`). В `[SetUp]` создай
`m_Settings = ScriptableObject.CreateInstance<BotSettings>();`, в `[TearDown]`
`Object.DestroyImmediate(m_Settings);`. Значения настроек — по умолчанию из полей класса.
Контекст в тестах: `new BotContext { Time = t, DeltaTime = 0.02f, CameraForward = Vector3.forward, Random = new System.Random(1) }`.
Используй **один и тот же** объект `BotContext` между тиками одного теста, меняя только `Time` и флаги.

| Тест | Шаги | Ожидание |
|------|------|----------|
| `Factory_CreatesBehaviourWithProfileName` | `[TestCase]` для `Idle`, `Strafe`, `Wander` | `Create(p).Name == p.ToString()` |
| `Idle_NoTargets_DoesNothing` | `Tick` без целей | `MoveDirection == Vector3.zero`, `HasLookDirection == false`, `WantFire == false` |
| `Idle_VisibleTarget_LooksAtIt` | `CameraPosition = (0,1.2,0)`, цель `AimPoint = (5,1.2,0)`, `IsVisible = true`, `Distance = 5` | `HasLookDirection`, `LookDirection.normalized ≈ (1,0,0)` |
| `Strafe_MovesSideways` | `Tick` при `Time = 0` | `abs(Dot(MoveDirection, Vector3.forward)) < 1e-3`, `MoveDirection.magnitude ≈ 1` |
| `Strafe_SwitchesSideAfterInterval` | `Tick` при `Time = 0`, запомни `s0 = Sign(MoveDirection.x)`; `Tick` при `Time = 2.1` | `Sign(MoveDirection.x) == -s0` |
| `Wander_ObstacleAhead_TurnsAtLeast90Degrees` | `Tick` при `Time = 0` → `h0 = MoveDirection`; `ObstacleAhead = true`, `Tick` при `Time = 0.1` → `h1` | `Vector3.Dot(h0.normalized, h1.normalized) <= 0.01f` |
| `Wander_Stuck_Jumps` | `Tick` при `Time = 0`; `IsStuck = true`, `Tick` при `Time = 0.1` | `Jump == true` |

**Готово, когда:** тесты зелёные.

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add Idle, Strafe and Wander bot behaviours`.
Следующая часть: `Docs/BotMVP/06-perception-input.md`.
