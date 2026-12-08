# Бот MVP: общие правила для всех частей

Этот файл читается в начале каждой части вместе с файлом самой части. Остальные файлы плана
(`Docs/BotMVP.md`, другие части) **не читай**: всё нужное для части уже есть в этих двух файлах
и в коде репозитория.

## 0. Правила для исполнителя

### 0.1. Общие правила

1. Работай только в ветке `feature/bot-mvp`. Проверка: `git branch --show-current`.
2. Код шаблона (`Assets/Core`, `Assets/Shooter`, `Assets/Platformer`, `Assets/Blocks`) **не меняй**.
   Весь новый код лежит в `Assets/_Game/`. Единственное исключение: файл
   `ProjectSettings/VirtualProjectsConfig.json`, но его меняет человек через редактор (часть 3).
3. Ответы человеку пишешь по-русски. Идентификаторы и комментарии в коде — по-английски.
4. Стиль кода как в шаблоне:
   - сериализуемые поля: `[SerializeField] private` в camelCase;
   - прочие приватные поля: `m_PascalCase`, статические: `s_PascalCase`, константы: `k_PascalCase`;
   - XML-комментарии `/// <summary>` у публичных типов и членов;
   - блоки `#region` (`Fields & Properties`, `Public Methods`, `Private Methods` и т. п.);
   - пространство имён `Game.Bots`, у тестов — `Game.Tests`.
5. Перезагрузка домена при входе в Play Mode выключена. Любое статическое поле сбрасывай методом
   `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`
   (образец: `Assets/Core/Scripts/Runtime/Components/CoreDirector.cs`, строки 12–17).
6. Каждая задача заканчивается проверкой из раздела «Готово, когда». Не переходи к следующей задаче,
   пока проверка не прошла.
7. Метка **⛔ STOP — шаг человека** означает: остановись, напиши человеку, что ему сделать (текст дан
   в задаче), и жди ответа. Ты не можешь управлять окнами Multiplayer Play Mode и нажимать кнопки в игре.
8. Коммит делай в конце каждой части, сообщение дано в файле части. Не пушь без просьбы человека.

### 0.2. Правила для `.meta`-файлов (обязательно)

У каждого файла и папки в `Assets/` есть `.meta` с GUID. Открытый редактор Unity может импортировать
новый файл раньше, чем ты создашь его `.meta`, и тогда сам выдаст ему другой GUID. Поэтому:

1. **Сначала создай `.meta`, потом сам файл или папку.** GUID бери из таблицы «Файлы и GUID» в файле части.
2. Если `.meta` уже существует (его создал редактор), **не перезаписывай его**: оставь как есть и
   дальше используй GUID из этого файла.
3. Для `BotSettings.asset` (часть 2) GUID скрипта бери **из фактического файла**
   `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs.meta` в момент создания ассета.
4. Пустые папки не создавай: папку создаёшь вместе с первым файлом в ней.
5. В конце каждой части выполни проверку, что у всех новых файлов и папок есть `.meta`:
   ```bash
   cd "E:/Own_files/Github/Unity/MultiplayerThirdPersonGame/MultiplayerThirdPersonGame"
   for f in $(git ls-files --others --exclude-standard Assets/_Game); do
     case "$f" in *.meta) ;; *) [ -f "$f.meta" ] || echo "NO META: $f";; esac
   done
   for d in $(find Assets/_Game -type d); do [ -f "$d.meta" ] || echo "NO META: $d"; done
   ```
   Ожидаемый вывод: пусто. Папка `Assets/_Game` сама по себе уже имеет `.meta`.

Шаблоны `.meta` (формат взят из существующих файлов проекта, Unity 6000.6):

**Скрипт `.cs`** (`<GUID>` — из таблицы):
```
fileFormatVersion: 2
guid: <GUID>
```

**Папка:**
```
fileFormatVersion: 2
guid: <GUID>
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
```

**ScriptableObject `.asset`:**
```
fileFormatVersion: 2
guid: <GUID>
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 11400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
```

Обрати внимание: строки `userData: `, `assetBundleName: `, `assetBundleVariant: ` заканчиваются пробелом.

### 0.3. Как проверять компиляцию и тесты

Корень репозитория: `E:/Own_files/Github/Unity/MultiplayerThirdPersonGame/MultiplayerThirdPersonGame`.
Все команды ниже выполняются из него.

**Важно: `dotnet build` может пройти, не скомпилировав новый код.** Файлы `.csproj` генерирует Unity.
Новый `.cs` попадает в `Game.csproj` только после того, как редактор перегенерирует проекты.
Поэтому каждая проверка компиляции идёт в таком порядке:

1. Убедись, что редактор видит новые файлы:
   ```bash
   grep -c "Bots" Game.csproj
   grep -c "Bots" Game.Tests.EditMode.csproj   # только если в части есть тесты
   ```
   Число должно быть больше 0 и расти с каждым новым файлом.
2. Если число 0 или новый файл не найден (`grep -c "BotMath.cs" Game.csproj` даёт 0):
   ```bash
   unity --no-banner pipeline editors
   ```
   - Если в колонке `serverReachable` стоит `true`: выполни
     `unity --no-banner command script recompile`, затем повторяй
     `unity --no-banner command script recompile_status`, пока компиляция не закончится, и вернись к шагу 1.
   - Если `serverReachable` = `false` или команды `unity` нет: **⛔ STOP — шаг человека.** Напиши:
     «Переключитесь, пожалуйста, на окно редактора Unity, чтобы он импортировал новые файлы. Если файлы всё
     равно не попали в проект, выберите Edit → Preferences → External Tools → Regenerate project files.
     Напишите, когда будет готово».
3. Собери сборки:
   ```bash
   dotnet build Game.csproj -nologo -v q -clp:ErrorsOnly
   dotnet build Game.Tests.EditMode.csproj -nologo -v q -clp:ErrorsOnly
   ```
   Ожидаемый результат: нет строк с `error`. Предупреждения о чужом коде шаблона не важны.
4. Если сервер редактора доступен, проверь консоль редактора:
   `unity --no-banner command console get --level error`. Ожидается: нет ошибок, относящихся к `Game.Bots`.

**Запуск EditMode-тестов:**
- Редактор открыт и сервер доступен:
  `unity --no-banner command test run --mode editor --filter-type Assembly --filter Game.Tests.EditMode`
- Редактор закрыт:
  ```bash
  "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Game.Tests.EditMode -testResults Logs/bot-tests.xml -logFile Logs/bot-tests.log
  ```
  Результат в `Logs/bot-tests.xml` (атрибут `failed="0"` у корневого `test-run`). Ошибки компиляции
  ищи в логе по `error CS`. Batchmode падает, если проект открыт в редакторе.
- Редактор открыт, но сервер недоступен: **⛔ STOP — шаг человека.** Напиши: «Запустите, пожалуйста, тесты:
  Window → General → Test Runner → EditMode → Run All, и пришлите результат».

## 1. Что строим

**Бот — это обычный клиент игры**, в котором ввод вместо клавиатуры и мыши даёт программа. Он
запускается как виртуальный игрок Multiplayer Play Mode (MPPM) с тегом `Bot` или как сборка с аргументом
`-bot`, сам подключается к хосту и играет в сцене `Assets/Shooter/TestScenes/[BB] Shooter.unity`.

Почему так: у бота свой `ClientId`, своё владение объектами и свой сетевой путь (RPC, `NetworkVariable`,
`NetworkTransform`), как у живого игрока. Глобальные ScriptableObject-каналы ввода в отдельном процессе
безопасны: на них подписан только игрок этого процесса.

**Поток данных за кадр:**

```
BotRunner.Update
 ├─ подключение (StartClientConnection, повтор, таймаут)
 ├─ поиск своего игрока: NetworkManager.LocalClient.PlayerObject
 ├─ BotPerception.Fill(ctx)      — видимые соперники, препятствие, застревание
 ├─ IBotBehaviour.Tick(ctx)      — решение: куда идти, куда смотреть, целиться ли, стрелять ли
 └─ BotInput.Apply(cmd, ctx)     — поднимает те же GameEvent, что CoreInputHandler / ShooterInputHandler
```

Дальше по цепочке всё работает как у живого игрока: `CorePlayerManager`, `CoreMovement`, `CoreCameraController`,
`ShooterAddon`, `WeaponController`, `AimController`.

**Профили поведения (`BotProfile`):**

| Профиль | Что делает | Зачем |
|---------|-----------|-------|
| `Idle` | Стоит, поворачивает камеру к ближайшему видимому сопернику | Синхронизация позиции и анимаций, попадания по неподвижной цели |
| `Strafe` | Ходит влево-вправо, иногда прыгает, смотрит на ближайшего соперника | Интерполяция, попадания по движущейся цели |
| `Wander` | Бегает по уровню, обходит препятствия, при застревании прыгает | Синхронизация движения на длинных дистанциях |
| `Duel` | Ищет соперника, целится, держит дистанцию, стреляет очередями | Полноценный соперник; профиль по умолчанию |

**Не входит в MVP:** сессии Multiplayer Services и Relay (бот работает только в сценах без `MultiplayerSession`
в имени), NavMesh, Platformer, запись и повтор ввода, хаос-сценарии, метрики, сетевые условия на каждого бота.

## Если что-то не работает

| Симптом | Причина | Что делать |
|---------|---------|------------|
| Нет строки `[Bot] Enabled` | Тег не назначен или назван иначе | Попроси человека проверить тег Player 2 в окне Multiplayer Play Mode. Тег должен быть ровно `Bot` или `Bot_<Профиль>` |
| `[Bot] BotSettings not found` | Ассет не импортирован или лежит не там | Проверь путь `Assets/_Game/Resources/BotSettings.asset` и что `m_Script` в нём совпадает с GUID в `BotSettings.cs.meta` |
| Бот бесконечно пишет `Connecting to host...` | Хост не запущен | Проверь, что у Main Editor тег `AutoHost` или что человек нажал Start Host |
| `Connection timed out, retrying` каждые 10 с при запущенном хосте | Разные адреса или порты | Попроси человека проверить, что оба экземпляра в одной сцене `[BB] Shooter`. Адрес по умолчанию берётся из префаба `[BB] NetworkManager` |
| Бот подключён, но стоит при `Bot_Wander` | События не подключены в ассете | Проверь 9 GUID в `BotSettings.asset` (часть 2, задача 1.5, шаг 5) |
| Строка `[BOT] ... Menu open` | В окне бота открыто меню (Esc) | Попроси человека нажать Esc в окне Player 2 |
| Камера отворачивается от цели | Знак оси Look | `invertLookX: 1` или `invertLookY: 1` в `BotSettings.asset` |
| Камера дрожит у цели | Слишком большой коэффициент | `lookGain: 0.2` |
| Бот целится (`aim True`), но нет выстрелов | Огонь нажат до включения прицела, или идёт перезарядка, или смена оружия | Убедись, что `DuelBehaviour` даёт `WantFire = false` в паузах (тест `Engaged_BurstThenPause`), а `BotInput` нажимает огонь только при `IsAiming` |
| `aim` переключается туда-сюда | Пауза между переключениями слишком мала | `aimToggleCooldown: 0.8` |
| Бот не видит цель за прозрачным объектом | Луч видимости бьёт в коллайдер | Для MVP допустимо. Сообщи человеку объект |

Если проблема не из таблицы: собери строки консоли с `[Bot]`, опиши, что делал, и сообщи человеку. Не меняй код шаблона.

## Завершение части (одинаково для всех частей)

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
