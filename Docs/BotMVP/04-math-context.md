# Часть 4 из 9. Математика и данные кадра: `BotMath`, `BotCommand`, `BotContext`

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** Чистые функции перевода направлений во ввод (с тестами) и структуры данных для поведений. Код дан целиком.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add bot bootstrap and auto connection"
```
Если коммита «Add bot bootstrap and auto connection» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 3» и закончи.

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots/BotMath.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/BotContext.cs(.meta)`
- `Assets/_Game/Tests/EditMode/Bots/BotMathTests.cs(.meta)`

**Нужен человек:** нет.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Add bot math, command and context"` (порядок — раздел «Завершение части» в `00-common.md`).

---

## Факты о шаблоне для этой части

### 2.3. Движение и камера

1. `CoreMovement.directionMode` по умолчанию `CameraRelative`: Move — это `Vector2`, где `y` — вперёд
   относительно камеры, `x` — вправо.
2. `CoreCameraController.SetLookInput(Vector2 lookInput)` (строки 147–155) **прибавляет** к углам камеры
   `lookInput.x * sensitivity` по горизонтали и `-lookInput.y * sensitivity` по вертикали при каждом вызове.
   Положительный `x` поворачивает вправо, положительный `y` — вверх. Чувствительность зависит от режима
   камеры (в режиме прицела `ShooterAddon.aimSensitivity = 0.5`). Поэтому бот целится замкнутым контуром:
   каждый кадр считает угловую ошибку и посылает часть её.
3. Камера применяет углы в `LateUpdate`, поэтому эффект Look виден в следующем кадре.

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
| 12 | `Assets/_Game/Scripts/Runtime/Bots/BotMath.cs` | `885a9d0588ad4d4a9cd276bbc086e968` | 2.1 |
| 13 | `Assets/_Game/Tests/EditMode/Bots/BotMathTests.cs` | `34c818a4866241cdac26f575426738e1` | 2.1 |
| 14 | `Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs` | `6511fd8ff53c4430be23eeb4fb16e999` | 2.2 |
| 15 | `Assets/_Game/Scripts/Runtime/Bots/BotContext.cs` | `8c902f77774348bca19dea2211cf8db4` | 2.2 |

---

## Задачи

### Задача 2.1. `BotMath` и тесты

**Файлы:** `BotMath.cs` (GUID #12), `BotMathTests.cs` (GUID #13).

**Код (целиком):**
```csharp
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Pure math that turns world directions into the input the template expects.
    /// </summary>
    public static class BotMath
    {
        #region Constants

        private const float k_Epsilon = 1e-6f;

        #endregion

        #region Public Methods

        /// <summary>
        /// Converts a world direction into camera-relative move input: y is forward, x is right.
        /// The vertical part of both vectors is ignored. Returns zero for a zero direction.
        /// </summary>
        public static Vector2 WorldToMoveInput(Vector3 worldDirection, Vector3 cameraForward)
        {
            Vector3 direction = Flatten(worldDirection);
            Vector3 forward = Flatten(cameraForward);
            if (direction.sqrMagnitude < k_Epsilon || forward.sqrMagnitude < k_Epsilon)
            {
                return Vector2.zero;
            }

            direction.Normalize();
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return Vector2.ClampMagnitude(new Vector2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward)), 1f);
        }

        /// <summary>
        /// Horizontal angle in degrees from <paramref name="from"/> to <paramref name="to"/>.
        /// Positive means <paramref name="to"/> is to the right (clockwise seen from above).
        /// </summary>
        public static float YawError(Vector3 from, Vector3 to)
        {
            Vector3 a = Flatten(from);
            Vector3 b = Flatten(to);
            if (a.sqrMagnitude < k_Epsilon || b.sqrMagnitude < k_Epsilon)
            {
                return 0f;
            }

            return Vector3.SignedAngle(a, b, Vector3.up);
        }

        /// <summary>
        /// Vertical angle in degrees from <paramref name="from"/> to <paramref name="to"/>.
        /// Positive means <paramref name="to"/> points higher.
        /// </summary>
        public static float PitchError(Vector3 from, Vector3 to)
        {
            return Elevation(to) - Elevation(from);
        }

        /// <summary>
        /// Look input that turns the camera towards the target: x turns right, y turns up.
        /// Each axis is a part (<paramref name="gain"/>) of its error, clamped to <paramref name="maxStep"/>,
        /// and zero inside <paramref name="deadZone"/>.
        /// </summary>
        public static Vector2 LookDelta(float yawError, float pitchError, float gain, float maxStep, float deadZone)
        {
            return new Vector2(Step(yawError, gain, maxStep, deadZone), Step(pitchError, gain, maxStep, deadZone));
        }

        /// <summary>Returns the vector with its vertical part removed.</summary>
        public static Vector3 Flatten(Vector3 vector) => new Vector3(vector.x, 0f, vector.z);

        /// <summary>Returns the flat vector pointing to the right of a flat forward vector.</summary>
        public static Vector3 RightOf(Vector3 forward) => Vector3.Cross(Vector3.up, Flatten(forward)).normalized;

        #endregion

        #region Private Methods

        private static float Elevation(Vector3 vector)
        {
            if (vector.sqrMagnitude < k_Epsilon)
            {
                return 0f;
            }

            return Mathf.Asin(Mathf.Clamp(vector.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        private static float Step(float error, float gain, float maxStep, float deadZone)
        {
            if (Mathf.Abs(error) < deadZone)
            {
                return 0f;
            }

            return Mathf.Clamp(error * gain, -maxStep, maxStep);
        }

        #endregion
    }
}
```

**Тесты** (`public class BotMathTests`, `Game.Tests`; сравнение векторов покомпонентно с `.Within(1e-4f)`):

| Вызов | Ожидание |
|-------|----------|
| `WorldToMoveInput(Vector3.forward, Vector3.forward)` | `(0, 1)` |
| `WorldToMoveInput(Vector3.right, Vector3.forward)` | `(1, 0)` |
| `WorldToMoveInput(Vector3.back, Vector3.forward)` | `(0, -1)` |
| `WorldToMoveInput(Vector3.forward, Vector3.right)` | `(-1, 0)` |
| `WorldToMoveInput(new Vector3(0, 5, 1), Vector3.forward)` | `(0, 1)` |
| `WorldToMoveInput(Vector3.zero, Vector3.forward)` | `(0, 0)` |
| `WorldToMoveInput(Vector3.forward, Vector3.up)` | `(0, 0)` |
| `YawError(Vector3.forward, Vector3.right)` | `90` |
| `YawError(Vector3.forward, Vector3.left)` | `-90` |
| `YawError(Vector3.forward, new Vector3(1, 1, 0))` | `90` |
| `PitchError(Vector3.forward, new Vector3(0, 1, 1))` | `45` |
| `PitchError(Vector3.forward, new Vector3(0, -1, 1))` | `-45` |
| `LookDelta(10, -4, 0.5f, 100, 0.5f)` | `(5, -2)` |
| `LookDelta(90, 0, 0.5f, 6, 0.5f)` | `(6, 0)` |
| `LookDelta(-90, 0, 0.5f, 6, 0.5f)` | `(-6, 0)` |
| `LookDelta(0.3f, 0.3f, 0.5f, 100, 0.5f)` | `(0, 0)` |
| `RightOf(Vector3.forward)` | `(1, 0, 0)` |

**Готово, когда:** тесты зелёные.

### Задача 2.2. `BotCommand` и `BotContext`

**Файлы:** `BotCommand.cs` (GUID #14), `BotContext.cs` (GUID #15).

**`BotCommand.cs` (целиком):**
```csharp
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// What the bot wants to do this frame. <see cref="BotInput"/> turns it into input events.
    /// </summary>
    public struct BotCommand
    {
        /// <summary>World direction to move in. Zero means stand still.</summary>
        public Vector3 MoveDirection;

        /// <summary>Hold sprint.</summary>
        public bool Sprint;

        /// <summary>Start a jump this frame.</summary>
        public bool Jump;

        /// <summary>True if <see cref="LookDirection"/> should be used.</summary>
        public bool HasLookDirection;

        /// <summary>World direction the camera should face.</summary>
        public Vector3 LookDirection;

        /// <summary>Aiming should be on.</summary>
        public bool WantAim;

        /// <summary>The fire button should be held.</summary>
        public bool WantFire;

        /// <summary>Returns a command that makes the camera face <paramref name="direction"/>.</summary>
        public static BotCommand LookAt(Vector3 direction)
        {
            return new BotCommand { HasLookDirection = direction.sqrMagnitude > 1e-6f, LookDirection = direction };
        }
    }
}
```

**`BotContext.cs` (целиком):**
```csharp
using System.Collections.Generic;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// A seen opponent, as this client sees it (interpolated network state).
    /// </summary>
    public struct BotTarget
    {
        public ulong ClientId;
        public string Name;
        /// <summary>World point to aim at (chest height).</summary>
        public Vector3 AimPoint;
        public float Distance;
        public bool IsVisible;
    }

    /// <summary>
    /// Everything a behaviour may read in one frame. Filled by BotRunner and BotPerception,
    /// built by hand in tests. Contains no Unity objects, so behaviours stay testable.
    /// </summary>
    public sealed class BotContext
    {
        public float Time;
        public float DeltaTime;
        public Vector3 SelfPosition;
        public Vector3 CameraPosition;
        public Vector3 CameraForward = Vector3.forward;
        /// <summary>The player has an aim controller and a weapon controller (Shooter).</summary>
        public bool CanShoot;
        /// <summary>Aiming is on right now.</summary>
        public bool IsAiming;
        /// <summary>Something blocks the way in the direction the bot moved last frame.</summary>
        public bool ObstacleAhead;
        /// <summary>The bot tried to move but barely moved since the last stuck check.</summary>
        public bool IsStuck;
        public System.Random Random = new System.Random(0);
        public readonly List<BotTarget> Targets = new List<BotTarget>();

        /// <summary>Finds the nearest target with line of sight.</summary>
        public bool TryGetNearestVisibleTarget(out BotTarget target)
        {
            target = default;
            bool found = false;
            foreach (BotTarget candidate in Targets)
            {
                if (!candidate.IsVisible) continue;
                if (!found || candidate.Distance < target.Distance)
                {
                    target = candidate;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Finds a target by client id, visible or not.</summary>
        public bool TryGetTarget(ulong clientId, out BotTarget target)
        {
            foreach (BotTarget candidate in Targets)
            {
                if (candidate.ClientId == clientId)
                {
                    target = candidate;
                    return true;
                }
            }

            target = default;
            return false;
        }

        /// <summary>Random float in [min, max).</summary>
        public float Range(float min, float max) => min + (float)Random.NextDouble() * (max - min);
    }
}
```

**Готово, когда:** компилируется.

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add bot math, command and context`.
Следующая часть: `Docs/BotMVP/05-simple-behaviours.md`.
