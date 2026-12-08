# Часть 1 из 9. Режим бота: `BotProfile` и `BotLaunchOptions`

**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.

**Цель:** Перечисление профилей и разбор тегов MPPM и аргументов командной строки, с тестами. Код дан целиком.

**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:
```bash
git branch --show-current
git status --short
git log --oneline -30 | grep "Add MVP plan for the local test bot"
```
Если коммита «Add MVP plan for the local test bot» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть 0» и закончи.

**Можно менять только:**
- `Assets/_Game/Scripts/Runtime/Bots.meta`
- `Assets/_Game/Scripts/Runtime/Bots/BotProfile.cs(.meta)`
- `Assets/_Game/Scripts/Runtime/Bots/BotLaunchOptions.cs(.meta)`
- `Assets/_Game/Tests/EditMode/Bots.meta`
- `Assets/_Game/Tests/EditMode/Bots/BotLaunchOptionsTests.cs(.meta)`

**Нужен человек:** нет.

**Коммит в конце:** `git add Assets/_Game` и `git commit -m "Add bot launch options"` (порядок — раздел «Завершение части» в `00-common.md`).

---

## Факты о шаблоне для этой части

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
| 1 | `Assets/_Game/Scripts/Runtime/Bots/` (папка) | `613cd86862db4e37b9c223b3fa0df018` | 1.2 |
| 2 | `Assets/_Game/Scripts/Runtime/Bots/BotProfile.cs` | `1e20d37129ea4fa7b5ecba316ef28401` | 1.2 |
| 3 | `Assets/_Game/Scripts/Runtime/Bots/BotLaunchOptions.cs` | `5a678f83e3d74a9691f2fb386b2f554d` | 1.3 |
| 10 | `Assets/_Game/Tests/EditMode/Bots/` (папка) | `1588ce611fd54855b0c5d0fdb5be0507` | 1.3 |
| 11 | `Assets/_Game/Tests/EditMode/Bots/BotLaunchOptionsTests.cs` | `689756c12cb84c7b95c47dd9d735121c` | 1.3 |

---

## Задачи

### Задача 1.1. Подготовка

**Шаги:**
1. `git branch --show-current` → должно быть `feature/bot-mvp`. Если нет: `git checkout feature/bot-mvp`.
2. `git status --short` → должно быть пусто (кроме `Docs/BotMVP.md`, если он ещё не закоммичен).
3. `unity --no-banner pipeline editors` → запиши, открыт ли редактор (`isRunning`) и доступен ли сервер
   (`serverReachable`). От этого зависит способ проверок из раздела 0.3.

**Готово, когда:** ветка верная, рабочее дерево чистое.

### Задача 1.2. `BotProfile`

**Файлы:** папка `Bots/` (GUID #1), `BotProfile.cs` (GUID #2). Сначала `.meta` папки, затем папка, затем
`.meta` скрипта, затем скрипт.

**Код (целиком):**
```csharp
namespace Game.Bots
{
    /// <summary>
    /// Behaviour a bot plays with. The numeric values are stored in BotSettings.asset: do not reorder.
    /// </summary>
    public enum BotProfile
    {
        /// <summary>Stands still and faces the nearest visible opponent.</summary>
        Idle = 0,

        /// <summary>Strafes left and right, jumps now and then, faces the nearest visible opponent.</summary>
        Strafe = 1,

        /// <summary>Runs around the level, avoids obstacles and jumps when stuck.</summary>
        Wander = 2,

        /// <summary>Searches for an opponent, aims, keeps distance and fires in bursts.</summary>
        Duel = 3
    }
}
```

**Готово, когда:** файл и оба `.meta` на месте.

### Задача 1.3. `BotLaunchOptions` и его тесты

**Файлы:** `BotLaunchOptions.cs` (GUID #3), папка тестов `Assets/_Game/Tests/EditMode/Bots/` (GUID #10),
`BotLaunchOptionsTests.cs` (GUID #11).

**Правила разбора:**
- Теги MPPM важнее командной строки.
- Теги делятся по `;`, `,`, пробелу, `\t`, `\r`, `\n`. Сравнение без учёта регистра. Побеждает первый подходящий тег:
  - `AutoHost` → процесс сам запускает хост, бота нет;
  - `Bot` → бот, профиль `Duel`;
  - `Bot_<Профиль>` → бот с этим профилем. Неизвестный профиль → `Duel` и `HasUnknownProfile = true`.
- Командная строка: `-bot` → бот `Duel`; `-botProfile=<Профиль>` или `-botProfile <Профиль>` → бот с профилем
  (бот включается и без `-bot`); `-autoHost` → автохост. Если есть и бот, и автохост — побеждает бот.
- Номер вместо имени профиля (`Bot_7`) считается неизвестным профилем, если такого значения нет в `BotProfile`.

**Код (целиком):**
```csharp
using System;
using System.Collections.Generic;

namespace Game.Bots
{
    /// <summary>
    /// Decides whether this process runs a bot, starts a host on its own, or does nothing.
    /// Reads the Multiplayer Play Mode tag of the current player first, then the command line.
    /// </summary>
    public readonly struct BotLaunchOptions
    {
        #region Constants

        public const string BotTag = "Bot";
        public const string BotTagPrefix = "Bot_";
        public const string AutoHostTag = "AutoHost";
        public const string BotArg = "-bot";
        public const string BotProfileArg = "-botProfile";
        public const string AutoHostArg = "-autoHost";

        public const string SourceNone = "none";
        public const string SourceTag = "mppm-tag";
        public const string SourceCommandLine = "command-line";

        private static readonly char[] k_TagSeparators = { ';', ',', ' ', '\t', '\r', '\n' };

        #endregion

        #region Fields & Properties

        /// <summary>True if this process should run a bot.</summary>
        public bool IsBot { get; }

        /// <summary>True if this process should start a host on its own (and run no bot).</summary>
        public bool IsAutoHost { get; }

        /// <summary>The bot profile. Duel when not given or unknown.</summary>
        public BotProfile Profile { get; }

        /// <summary>True if a profile name was given but did not match any <see cref="BotProfile"/>.</summary>
        public bool HasUnknownProfile { get; }

        /// <summary>Where the options came from: none, mppm-tag or command-line.</summary>
        public string Source { get; }

        /// <summary>Options for a normal player: no bot, no auto host.</summary>
        public static BotLaunchOptions None => new BotLaunchOptions(false, false, BotProfile.Duel, false, SourceNone);

        #endregion

        #region Constructors

        public BotLaunchOptions(bool isBot, bool isAutoHost, BotProfile profile, bool hasUnknownProfile, string source)
        {
            IsBot = isBot;
            IsAutoHost = isAutoHost;
            Profile = profile;
            HasUnknownProfile = hasUnknownProfile;
            Source = source;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Reads the options of the running process: the MPPM tag (Editor only) and the command line.
        /// </summary>
        public static BotLaunchOptions FromEnvironment()
        {
            string tags = string.Empty;
#if UNITY_EDITOR
            // The return type of ReadOnlyTags is not pinned down: NormalizeTags has overloads for both shapes.
            tags = NormalizeTags(Unity.Multiplayer.PlayMode.CurrentPlayer.ReadOnlyTags());
#endif
            return Parse(tags, Environment.GetCommandLineArgs());
        }

        /// <summary>Turns a single tag string into the tag list format used by <see cref="Parse"/>.</summary>
        public static string NormalizeTags(string tags) => tags ?? string.Empty;

        /// <summary>Turns a tag collection into the tag list format used by <see cref="Parse"/>.</summary>
        public static string NormalizeTags(IEnumerable<string> tags) => tags == null ? string.Empty : string.Join(";", tags);

        /// <summary>
        /// Parses MPPM tags and command line arguments. Tags win over the command line.
        /// </summary>
        /// <param name="tags">Tags separated by ';', ',' or whitespace. May be null.</param>
        /// <param name="args">Command line arguments. May be null.</param>
        public static BotLaunchOptions Parse(string tags, string[] args)
        {
            if (!string.IsNullOrEmpty(tags))
            {
                foreach (string tag in tags.Split(k_TagSeparators, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (tag.Equals(AutoHostTag, StringComparison.OrdinalIgnoreCase))
                    {
                        return new BotLaunchOptions(false, true, BotProfile.Duel, false, SourceTag);
                    }

                    if (tag.Equals(BotTag, StringComparison.OrdinalIgnoreCase))
                    {
                        return new BotLaunchOptions(true, false, BotProfile.Duel, false, SourceTag);
                    }

                    if (tag.StartsWith(BotTagPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        bool known = TryParseProfile(tag.Substring(BotTagPrefix.Length), out BotProfile profile);
                        return new BotLaunchOptions(true, false, profile, !known, SourceTag);
                    }
                }
            }

            if (args == null)
            {
                return None;
            }

            bool isBot = false;
            bool isAutoHost = false;
            bool hasUnknownProfile = false;
            BotProfile argProfile = BotProfile.Duel;
            string profilePrefix = BotProfileArg + "=";

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg)) continue;

                if (arg.Equals(BotArg, StringComparison.OrdinalIgnoreCase))
                {
                    isBot = true;
                }
                else if (arg.Equals(AutoHostArg, StringComparison.OrdinalIgnoreCase))
                {
                    isAutoHost = true;
                }
                else if (arg.StartsWith(profilePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    isBot = true;
                    hasUnknownProfile = !TryParseProfile(arg.Substring(profilePrefix.Length), out argProfile);
                }
                else if (arg.Equals(BotProfileArg, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    isBot = true;
                    hasUnknownProfile = !TryParseProfile(args[i + 1], out argProfile);
                    i++;
                }
            }

            if (isBot)
            {
                return new BotLaunchOptions(true, false, argProfile, hasUnknownProfile, SourceCommandLine);
            }

            if (isAutoHost)
            {
                return new BotLaunchOptions(false, true, BotProfile.Duel, false, SourceCommandLine);
            }

            return None;
        }

        #endregion

        #region Private Methods

        private static bool TryParseProfile(string value, out BotProfile profile)
        {
            if (!string.IsNullOrWhiteSpace(value) &&
                Enum.TryParse(value.Trim(), true, out profile) &&
                Enum.IsDefined(typeof(BotProfile), profile))
            {
                return true;
            }

            profile = BotProfile.Duel;
            return false;
        }

        #endregion
    }
}
```

**Тесты** (`BotLaunchOptionsTests.cs`, класс `public class BotLaunchOptionsTests`, пространство имён
`Game.Tests`, `using Game.Bots; using NUnit.Framework;`). Каждая строка — отдельный `[Test]`
или `[TestCase]`:

| Вызов | Ожидание |
|-------|----------|
| `Parse("", null)` | `IsBot == false`, `IsAutoHost == false`, `Source == "none"` |
| `Parse(null, new string[0])` | `IsBot == false`, `IsAutoHost == false` |
| `Parse("Bot", null)` | `IsBot`, `Profile == Duel`, `HasUnknownProfile == false`, `Source == "mppm-tag"` |
| `Parse("bot_strafe", null)` | `IsBot`, `Profile == Strafe` |
| `Parse("Bot_Idle", null)` | `Profile == Idle` |
| `Parse("Bot_Banana", null)` | `IsBot`, `Profile == Duel`, `HasUnknownProfile == true` |
| `Parse("Bot_7", null)` | `IsBot`, `Profile == Duel`, `HasUnknownProfile == true` |
| `Parse("AutoHost", null)` | `IsAutoHost`, `IsBot == false` |
| `Parse("Red;Bot_Wander", null)` | `Profile == Wander` |
| `Parse("Robot", null)` | `IsBot == false` |
| `Parse("", new[] { "Unity.exe", "-bot" })` | `IsBot`, `Profile == Duel`, `Source == "command-line"` |
| `Parse("", new[] { "Unity.exe", "-botProfile=Strafe" })` | `IsBot`, `Profile == Strafe` |
| `Parse("", new[] { "Unity.exe", "-botProfile", "Wander" })` | `IsBot`, `Profile == Wander` |
| `Parse("", new[] { "Unity.exe", "-autoHost" })` | `IsAutoHost`, `IsBot == false` |
| `Parse("", new[] { "Unity.exe", "-autoHost", "-bot" })` | `IsBot`, `IsAutoHost == false` |
| `Parse("Bot_Idle", new[] { "Unity.exe", "-botProfile=Strafe" })` | `Profile == Idle` (теги важнее) |
| `NormalizeTags((string)null)` | `""` |
| `NormalizeTags(new[] { "A", "B" })` | `"A;B"` |

**Готово, когда:** обе сборки компилируются (раздел 0.3, шаги 1–3), тесты `BotLaunchOptionsTests` зелёные.

**Если не получается:**
- Ошибка `CS0234: The type or namespace name 'PlayMode' does not exist`: проверь, что написано
  `Unity.Multiplayer.PlayMode` (большая `M`). Если всё равно ошибка, найди тип командой
  `grep -o 'T:Unity\.Multiplayer[^"]*CurrentPlayer' "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Data/Managed/UnityEngine/UnityEngine.MultiplayerModule.xml"`
  и используй пространство имён из вывода.
- Любая другая ошибка в строке с `ReadOnlyTags()` (например, `CS1503`, «нельзя преобразовать тип»): значит,
  метод возвращает не строку и не коллекцию строк. **⛔ STOP** — пришли человеку полный текст ошибки и не
  придумывай обход.

---

## Завершение

Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `Add bot launch options`.
Следующая часть: `Docs/BotMVP/02-settings.md`.
