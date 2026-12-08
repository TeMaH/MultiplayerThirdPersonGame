"""Split Docs/BotMVP.md into self-contained parts in Docs/BotMVP/. Usage from repo root: python Docs/BotMVP/build_parts.py ."""
import os
import re
import sys

ROOT = sys.argv[1]
SRC = os.path.join(ROOT, "Docs", "BotMVP.md")
OUT = os.path.join(ROOT, "Docs", "BotMVP")
os.makedirs(OUT, exist_ok=True)

lines = open(SRC, encoding="utf-8").read().split("\n")

# --- sections keyed by heading text -------------------------------------------------
heads = [(i, l) for i, l in enumerate(lines) if l.startswith("## ") or l.startswith("### ")]


def section(prefix):
    """Text of the section whose heading starts with prefix, up to the next heading of same or higher level."""
    for idx, (i, l) in enumerate(heads):
        if l.startswith(prefix):
            level = l.split(" ")[0]
            end = len(lines)
            for j, l2 in heads[idx + 1:]:
                if len(l2.split(" ")[0]) <= len(level):
                    end = j
                    break
            text = "\n".join(lines[i:end]).rstrip()
            # drop trailing horizontal rule
            text = re.sub(r"\n+---\s*$", "", text)
            return text.rstrip() + "\n"
    raise SystemExit("section not found: " + prefix)


def patch(text, pairs):
    for old, new in pairs:
        if old not in text:
            raise SystemExit("patch target not found: " + old[:80])
        text = text.replace(old, new)
    return text


def demote(text):
    """Turn '### X' into '#### X' and '## X' into '### X' so slices nest under part headings."""
    out = []
    for l in text.split("\n"):
        if l.startswith("### "):
            out.append("#" + l)
        elif l.startswith("## "):
            out.append("#" + l)
        else:
            out.append(l)
    return "\n".join(out)


# --- GUID table rows -----------------------------------------------------------------
guid_section = section("## 3. Файлы и GUID").split("\n")
table_head = [l for l in guid_section if l.startswith("| #") or l.startswith("|---")]
rows = {}
for l in guid_section:
    m = re.match(r"\| (\d+) \|", l)
    if m:
        rows[int(m.group(1))] = l


def guid_table(numbers):
    return "\n".join(table_head + [rows[n] for n in numbers]) + "\n"


# --- common file ---------------------------------------------------------------------
rules = section("### 0.1.")
rules = patch(rules, [
    ("через редактор (задача 1.8).", "через редактор (часть 3)."),
    ("8. Коммит делай в конце каждого этапа, сообщение дано в задаче.",
     "8. Коммит делай в конце каждой части, сообщение дано в файле части."),
])
meta = section("### 0.2.")
meta = patch(meta, [
    ("GUID бери из таблицы в разделе 3.", "GUID бери из таблицы «Файлы и GUID» в файле части."),
    ("3. Для `BotSettings.asset` (задача 1.5)", "3. Для `BotSettings.asset` (часть 2)"),
    ("5. В конце каждого этапа выполни", "5. В конце каждой части выполни"),
])
checks = section("### 0.3.")
checks = patch(checks, [("# только если в этапе были тесты", "# только если в части есть тесты")])
what = section("## 1. Что строим")
trouble = section("## Если что-то не работает")
trouble = patch(trouble, [("(задача 1.5, шаг 5)", "(часть 2, задача 1.5, шаг 5)")])

finish = """## Завершение части (одинаково для всех частей)

1. Проверка `.meta` из раздела 0.2 → пустой вывод.
2. Компиляция по разделу 0.3: `grep -c` по `.csproj`, затем `dotnet build` обеих сборок → без ошибок.
3. Если в части есть тесты или код, который они покрывают: все тесты `Game.Tests.EditMode` зелёные
   (включая тесты прошлых частей).
4. `git status --short` → изменены только файлы из списка «Можно менять» в файле части. Если есть что-то ещё,
   не добавляй это в коммит и спроси человека.
5. `git add` ровно тех путей, что указаны в файле части, затем `git commit -m "<сообщение из файла части>"`.
   Не пушь.
6. Напиши человеку короткий отчёт по-русски:
   - что сделано (файлы);
   - результат сборки и тестов (сколько тестов прошло);
   - хеш коммита (`git log --oneline -1`);
   - что не получилось или осталось под вопросом;
   - какую часть запускать следующей.
"""

common = "\n".join([
    "# Бот MVP: общие правила для всех частей",
    "",
    "Этот файл читается в начале каждой части вместе с файлом самой части. Остальные файлы плана",
    "(`Docs/BotMVP.md`, другие части) **не читай**: всё нужное для части уже есть в этих двух файлах",
    "и в коде репозитория.",
    "",
    "## 0. Правила для исполнителя",
    "",
    rules, meta, checks,
    demote(what).replace("### 1. Что строим", "## 1. Что строим"),
    trouble,
    finish,
])
# fix heading levels inside common: keep 0.x as ###, top sections as ##
common = common.replace("#### 1.", "### 1.")
open(os.path.join(OUT, "00-common.md"), "w", encoding="utf-8").write(common)

# --- facts ---------------------------------------------------------------------------
facts = {k: section("### " + k) for k in ["2.1.", "2.2.", "2.3.", "2.4.", "2.5.", "2.6."]}


def facts_block(keys):
    if not keys:
        return ""
    return "## Факты о шаблоне для этой части\n\n" + "\n".join(facts[k] for k in keys) + "\n"


def tasks(prefixes, pairs=()):
    text = "\n".join(section("### Задача " + p) for p in prefixes)
    return patch(text, pairs)


# --- parts ---------------------------------------------------------------------------
PARTS = [
    dict(n=1, slug="launch-options", title="Режим бота: `BotProfile` и `BotLaunchOptions`",
         prev="Add MVP plan for the local test bot", model="Haiku или Sonnet", human="нет",
         goal="Перечисление профилей и разбор тегов MPPM и аргументов командной строки, с тестами. Код дан целиком.",
         allowed=["Assets/_Game/Scripts/Runtime/Bots.meta", "Assets/_Game/Scripts/Runtime/Bots/BotProfile.cs(.meta)",
                  "Assets/_Game/Scripts/Runtime/Bots/BotLaunchOptions.cs(.meta)", "Assets/_Game/Tests/EditMode/Bots.meta",
                  "Assets/_Game/Tests/EditMode/Bots/BotLaunchOptionsTests.cs(.meta)"],
         add="Assets/_Game", commit="Add bot launch options",
         facts=["2.5.", "2.6."], guids=[1, 2, 3, 10, 11], tasks=["1.1.", "1.2.", "1.3."]),
    dict(n=2, slug="settings", title="Настройки бота: `BotSettings` и ассет",
         prev="Add bot launch options", model="Haiku или Sonnet", human="нет",
         goal="ScriptableObject с каналами ввода и параметрами, и ассет в `Resources`. Код и YAML даны целиком.",
         allowed=["Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs(.meta)", "Assets/_Game/Resources.meta",
                  "Assets/_Game/Resources/BotSettings.asset(.meta)"],
         add="Assets/_Game", commit="Add bot settings asset",
         facts=["2.1."], guids=[4, 5, 6], tasks=["1.4.", "1.5."],
         patches=[("Окончательно ассет проверяется в задаче 1.9 (бот пишет в лог, что настройки загружены).",
                   "Окончательно ассет проверяется в части 3: без него бот пишет в лог `BotSettings not found`.")]),
    dict(n=3, slug="bootstrap-connection", title="Запуск и подключение: `BotBootstrap`, `AutoHostStarter`, `BotRunner`",
         prev="Add bot settings asset", model="Sonnet", human="да: теги MPPM и первая проверка в игре",
         goal="Бот сам создаётся при теге `Bot*`, подключается к хосту и переподключается; тег `AutoHost` сам запускает хост.",
         allowed=["Assets/_Game/Scripts/Runtime/Bots/BotBootstrap.cs(.meta)", "Assets/_Game/Scripts/Runtime/Bots/AutoHostStarter.cs(.meta)",
                  "Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs(.meta)", "ProjectSettings/VirtualProjectsConfig.json (меняет человек через редактор)"],
         add="Assets/_Game ProjectSettings/VirtualProjectsConfig.json", commit="Add bot bootstrap and auto connection",
         facts=["2.4.", "2.5."], guids=[7, 8, 9], tasks=["1.6.", "1.7.", "1.8."]),
    dict(n=4, slug="math-context", title="Математика и данные кадра: `BotMath`, `BotCommand`, `BotContext`",
         prev="Add bot bootstrap and auto connection", model="Haiku или Sonnet", human="нет",
         goal="Чистые функции перевода направлений во ввод (с тестами) и структуры данных для поведений. Код дан целиком.",
         allowed=["Assets/_Game/Scripts/Runtime/Bots/BotMath.cs(.meta)", "Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs(.meta)",
                  "Assets/_Game/Scripts/Runtime/Bots/BotContext.cs(.meta)", "Assets/_Game/Tests/EditMode/Bots/BotMathTests.cs(.meta)"],
         add="Assets/_Game", commit="Add bot math, command and context",
         facts=["2.3.", "2.6."], guids=[12, 13, 14, 15], tasks=["2.1.", "2.2."]),
    dict(n=5, slug="simple-behaviours", title="Простые поведения: `Idle`, `Strafe`, `Wander` и фабрика",
         prev="Add bot math, command and context", model="Sonnet", human="нет",
         goal="Три профиля поведения по пошаговым алгоритмам, фабрика профилей и тесты.",
         read=["Assets/_Game/Scripts/Runtime/Bots/BotContext.cs", "Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs",
               "Assets/_Game/Scripts/Runtime/Bots/BotMath.cs", "Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs (только свойства)"],
         allowed=["Assets/_Game/Scripts/Runtime/Bots/Behaviours.meta", "Assets/_Game/Scripts/Runtime/Bots/Behaviours/*.cs(.meta)",
                  "Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs(.meta)"],
         add="Assets/_Game", commit="Add Idle, Strafe and Wander bot behaviours",
         facts=["2.6."], guids=[16, 17, 18, 19, 20, 21, 22], tasks=["2.3."]),
    dict(n=6, slug="perception-input", title="Восприятие и виртуальный ввод: `BotPerception`, `BotInput`",
         prev="Add Idle, Strafe and Wander bot behaviours", model="Sonnet", human="нет",
         goal="Поиск видимых соперников, препятствий и застревания; перевод команды бота в события ввода шаблона.",
         read=["Assets/_Game/Scripts/Runtime/Bots/BotContext.cs", "Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs",
               "Assets/_Game/Scripts/Runtime/Bots/BotMath.cs", "Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs (только свойства)"],
         allowed=["Assets/_Game/Scripts/Runtime/Bots/BotPerception.cs(.meta)", "Assets/_Game/Scripts/Runtime/Bots/BotInput.cs(.meta)"],
         add="Assets/_Game", commit="Add bot perception and virtual input",
         facts=["2.2.", "2.3.", "2.4.", "2.6."], guids=[23, 24], tasks=["2.4.", "2.5."],
         patches=[("Отдельных тестов нет (нужна физика сцены), проверка в задаче 2.7.",
                   "Отдельных тестов нет (нужна физика сцены), проверка в игре — в части 7.")]),
    dict(n=7, slug="runner-loop", title="Игровой цикл бота в `BotRunner` и проверка в игре",
         prev="Add bot perception and virtual input", model="Sonnet", human="да: проверка Idle, Strafe, Wander в игре",
         goal="`BotRunner` каждый кадр собирает контекст, вызывает поведение и подаёт ввод; жёлтый оверлей в окне бота.",
         read=["Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs (его ты меняешь)", "Assets/_Game/Scripts/Runtime/Bots/BotInput.cs (только публичные члены)",
               "Assets/_Game/Scripts/Runtime/Bots/BotPerception.cs (только публичные члены)", "Assets/_Game/Scripts/Runtime/Bots/Behaviours/IBotBehaviour.cs"],
         allowed=["Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs", "Assets/_Game/Resources/BotSettings.asset (только поля invertLookX, invertLookY, lookGain по итогам проверки)"],
         add="Assets/_Game", commit="Run bot behaviours from BotRunner",
         facts=["2.2.", "2.4."], guids=[], tasks=["2.6.", "2.7."],
         patches=[
             ("(дополняешь задачу 1.7)", "(создан в части 3, дополняешь его)"),
             ("в ветке «был подключён, теперь нет» (шаг 5.3 задачи 1.7)",
              "в ветке, где `m_WasConnected` был `true`, а клиент уже не подключён (там пишется лог `[Bot] Disconnected. Will reconnect.`),"),
             ("в ветке «новый объект игрока» (шаг 6.2)",
              "в ветке `if (playerObject != m_PlayerObject)` (там пишется лог `[Bot] Player spawned`)"),
             ("при переходе в «активен» из «не активен» (шаг 6.3)",
              "в ветке `if (isActive != m_WasActive)`: при переходе в «активен»"),
         ]),
    dict(n=8, slug="duel", title="Профиль `Duel` и проверка в игре",
         prev="Run bot behaviours from BotRunner", model="Sonnet", human="да: проверка Duel в игре",
         goal="Бот находит соперника, включает прицел, держит дистанцию и стреляет очередями. С тестами.",
         read=["Assets/_Game/Scripts/Runtime/Bots/Behaviours/WanderBehaviour.cs", "Assets/_Game/Scripts/Runtime/Bots/Behaviours/StrafeBehaviour.cs",
               "Assets/_Game/Scripts/Runtime/Bots/Behaviours/BotBehaviourFactory.cs", "Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs (образец SetUp/TearDown)",
               "Assets/_Game/Scripts/Runtime/Bots/BotContext.cs", "Assets/_Game/Scripts/Runtime/Bots/BotMath.cs"],
         allowed=["Assets/_Game/Scripts/Runtime/Bots/Behaviours/DuelBehaviour.cs(.meta)", "Assets/_Game/Scripts/Runtime/Bots/Behaviours/BotBehaviourFactory.cs",
                  "Assets/_Game/Tests/EditMode/Bots/DuelBehaviourTests.cs(.meta)", "Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs (только если тест фабрики нужно расширить)",
                  "Assets/_Game/Resources/BotSettings.asset (только aimErrorDegrees, lookGain, invertLookX/Y, aimToggleCooldown по итогам проверки)"],
         add="Assets/_Game", commit="Add Duel bot profile",
         facts=["2.2.", "2.6."], guids=[25, 26], tasks=["3.1.", "3.2."],
         patches=[
             ("с `BotSettings` как в задаче 2.3.", "с `BotSettings` как в `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs`."),
             ("проверь `invertLookX/Y` (задача 2.7)", "проверь `invertLookX/Y` в `BotSettings.asset`"),
         ]),
    dict(n=9, slug="acceptance", title="Приёмка MVP",
         prev="Add Duel bot profile", model="Haiku или Sonnet", human="да: итоговый чек-лист",
         goal="Итоговые проверки сборки, тестов и границ изменений, затем приёмка человеком.",
         allowed=["ничего, если проверки прошли; исправления — только с согласия человека"],
         add=None, commit=None,
         facts=[], guids=[], tasks=["4.1.", "4.2."]),
]

for p in PARTS:
    out = []
    out.append(f"# Часть {p['n']} из {len(PARTS)}. {p['title']}")
    out.append("")
    out.append("**Прочитай сначала** `Docs/BotMVP/00-common.md`, затем этот файл. Другие файлы плана не читай.")
    out.append("")
    out.append(f"**Цель:** {p['goal']}")
    out.append("")
    out.append("**Условие начала:** ветка `feature/bot-mvp`, рабочее дерево чистое, а в истории есть коммит предыдущей части:")
    out.append("```bash")
    out.append("git branch --show-current")
    out.append("git status --short")
    out.append(f'git log --oneline -30 | grep "{p["prev"]}"')
    out.append("```")
    out.append(f"Если коммита «{p['prev']}» нет: **⛔ STOP**, напиши человеку «Сначала нужно выполнить часть {p['n'] - 1}» и закончи.")
    out.append("")
    if p.get("read"):
        out.append("**Прочитай из репозитория** (созданы в прошлых частях, нужны их точные имена):")
        out += [f"- `{r.split(' (')[0]}`" + (f" ({r.split(' (', 1)[1]}" if " (" in r else "") for r in p["read"]]
        out.append("")
    out.append("**Можно менять только:**")
    out += [f"- `{a.split(' (')[0]}`" + (f" ({a.split(' (', 1)[1]}" if " (" in a else "") if a.startswith(("Assets", "ProjectSettings")) else f"- {a}" for a in p["allowed"]]
    out.append("")
    out.append(f"**Нужен человек:** {p['human']}.")
    out.append("")
    if p["commit"]:
        out.append(f"**Коммит в конце:** `git add {p['add']}` и `git commit -m \"{p['commit']}\"` (порядок — раздел «Завершение части» в `00-common.md`).")
    else:
        out.append("**Коммит:** не нужен, если проверки прошли без исправлений.")
    out.append("")
    out.append("---")
    out.append("")
    fb = facts_block(p["facts"])
    if fb:
        out.append(fb)
        out.append("---")
        out.append("")
    if p["guids"]:
        out.append("## Файлы и GUID")
        out.append("")
        out.append(guid_table(p["guids"]))
        out.append("---")
        out.append("")
    out.append("## Задачи")
    out.append("")
    out.append(tasks(p["tasks"], p.get("patches", ())))
    out.append("---")
    out.append("")
    out.append("## Завершение")
    out.append("")
    if p["commit"]:
        out.append(f"Выполни раздел «Завершение части» из `00-common.md` с сообщением коммита `{p['commit']}`.")
    else:
        out.append("Выполни задачи выше. Если всё прошло, сообщи человеку, что MVP готов, и перечисли коммиты: "
                   "`git log --oneline development..HEAD`.")
    if p["n"] < len(PARTS):
        out.append(f"Следующая часть: `Docs/BotMVP/{PARTS[p['n']]['n']:02d}-{PARTS[p['n']]['slug']}.md`.")
    out.append("")
    name = f"{p['n']:02d}-{p['slug']}.md"
    open(os.path.join(OUT, name), "w", encoding="utf-8").write("\n".join(out))
    print(name, sum(1 for _ in "\n".join(out).split("\n")))

print("00-common.md", common.count("\n"))
