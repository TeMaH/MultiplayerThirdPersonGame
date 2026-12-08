# План MVP: бот-соперник для локальной проверки сети

Ветка: `feature/bot-mvp` (создана от `development`).

> Для выполнения по частям в отдельных сессиях используй `Docs/BotMVP/README.md`: там этот план
> нарезан на 9 самодостаточных частей. Части собраны из этого файла; если правишь план, правь здесь
> и пересобирай части.

Документ написан для исполнителя: другой модели или разработчика, который не видел обсуждения.
Все пути, GUID и имена API ниже проверены по коду репозитория. Ничего не ищи заново и не придумывай,
если план даёт готовое значение. Если что-то в репозитории расходится с планом, остановись и сообщи человеку.

---

## 0. Правила для исполнителя

### 0.1. Общие правила

1. Работай только в ветке `feature/bot-mvp`. Проверка: `git branch --show-current`.
2. Код шаблона (`Assets/Core`, `Assets/Shooter`, `Assets/Platformer`, `Assets/Blocks`) **не меняй**.
   Весь новый код лежит в `Assets/_Game/`. Единственное исключение: файл
   `ProjectSettings/VirtualProjectsConfig.json`, но его меняет человек через редактор (задача 1.8).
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
8. Коммит делай в конце каждого этапа, сообщение дано в задаче. Не пушь без просьбы человека.

### 0.2. Правила для `.meta`-файлов (обязательно)

У каждого файла и папки в `Assets/` есть `.meta` с GUID. Открытый редактор Unity может импортировать
новый файл раньше, чем ты создашь его `.meta`, и тогда сам выдаст ему другой GUID. Поэтому:

1. **Сначала создай `.meta`, потом сам файл или папку.** GUID бери из таблицы в разделе 3.
2. Если `.meta` уже существует (его создал редактор), **не перезаписывай его**: оставь как есть и
   дальше используй GUID из этого файла.
3. Для `BotSettings.asset` (задача 1.5) GUID скрипта бери **из фактического файла**
   `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs.meta` в момент создания ассета.
4. Пустые папки не создавай: папку создаёшь вместе с первым файлом в ней.
5. В конце каждого этапа выполни проверку, что у всех новых файлов и папок есть `.meta`:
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
   grep -c "Bots" Game.Tests.EditMode.csproj   # только если в этапе были тесты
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

---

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

---

## 2. Проверенные факты о шаблоне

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

## 3. Файлы и GUID

Корень бота: `Assets/_Game/Scripts/Runtime/Bots/`.

| # | Путь | GUID для `.meta` | Задача |
|---|------|------------------|--------|
| 1 | `Assets/_Game/Scripts/Runtime/Bots/` (папка) | `613cd86862db4e37b9c223b3fa0df018` | 1.2 |
| 2 | `Assets/_Game/Scripts/Runtime/Bots/BotProfile.cs` | `1e20d37129ea4fa7b5ecba316ef28401` | 1.2 |
| 3 | `Assets/_Game/Scripts/Runtime/Bots/BotLaunchOptions.cs` | `5a678f83e3d74a9691f2fb386b2f554d` | 1.3 |
| 4 | `Assets/_Game/Scripts/Runtime/Bots/BotSettings.cs` | `00b026ea36334df9bcf5c38bdd2f8c3c` | 1.4 |
| 5 | `Assets/_Game/Resources/` (папка) | `8d56a0492561459ca87caf3325d03b71` | 1.5 |
| 6 | `Assets/_Game/Resources/BotSettings.asset` | `6a5efba5df5e480b9d4c5ca7079aa76b` | 1.5 |
| 7 | `Assets/_Game/Scripts/Runtime/Bots/BotBootstrap.cs` | `608049874ca942b88de668a8cfea1a9e` | 1.6 |
| 8 | `Assets/_Game/Scripts/Runtime/Bots/AutoHostStarter.cs` | `c985bcae82a148d1a7c36422f0c81142` | 1.6 |
| 9 | `Assets/_Game/Scripts/Runtime/Bots/BotRunner.cs` | `2704014cabe54e51bcdf7c5a25e09439` | 1.7, 2.6 |
| 10 | `Assets/_Game/Tests/EditMode/Bots/` (папка) | `1588ce611fd54855b0c5d0fdb5be0507` | 1.3 |
| 11 | `Assets/_Game/Tests/EditMode/Bots/BotLaunchOptionsTests.cs` | `689756c12cb84c7b95c47dd9d735121c` | 1.3 |
| 12 | `Assets/_Game/Scripts/Runtime/Bots/BotMath.cs` | `885a9d0588ad4d4a9cd276bbc086e968` | 2.1 |
| 13 | `Assets/_Game/Tests/EditMode/Bots/BotMathTests.cs` | `34c818a4866241cdac26f575426738e1` | 2.1 |
| 14 | `Assets/_Game/Scripts/Runtime/Bots/BotCommand.cs` | `6511fd8ff53c4430be23eeb4fb16e999` | 2.2 |
| 15 | `Assets/_Game/Scripts/Runtime/Bots/BotContext.cs` | `8c902f77774348bca19dea2211cf8db4` | 2.2 |
| 16 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/` (папка) | `9de5fb8c159f46528ff2da50659786df` | 2.3 |
| 17 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/IBotBehaviour.cs` | `bd1ffe5303254641af5cdc252e54abc6` | 2.3 |
| 18 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/IdleBehaviour.cs` | `4a2d3b6517924f30a0960307551d669a` | 2.3 |
| 19 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/StrafeBehaviour.cs` | `cabb1a726c27479aa4b3d467a006df5b` | 2.3 |
| 20 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/WanderBehaviour.cs` | `ecb6a720b36544fe9522cbb19aa49ed8` | 2.3 |
| 21 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/BotBehaviourFactory.cs` | `9d60c5e4912542a3ab20def3d779074d` | 2.3, 3.1 |
| 22 | `Assets/_Game/Tests/EditMode/Bots/BotBehaviourTests.cs` | `ab8b5ec2f4e54d7fa7c2e787875e0cac` | 2.3 |
| 23 | `Assets/_Game/Scripts/Runtime/Bots/BotPerception.cs` | `93e6acf0a23c4b4a8fed61dfd1598a89` | 2.4 |
| 24 | `Assets/_Game/Scripts/Runtime/Bots/BotInput.cs` | `876b5a2f031041848f8c3e76514f2a4c` | 2.5 |
| 25 | `Assets/_Game/Scripts/Runtime/Bots/Behaviours/DuelBehaviour.cs` | `1366370506574f04bfb62104c5bd2751` | 3.1 |
| 26 | `Assets/_Game/Tests/EditMode/Bots/DuelBehaviourTests.cs` | `921fc455fa874ef19f80dbf415a7036f` | 3.1 |

---

## Этап 1. Каркас: режим бота, настройки, подключение

Результат этапа: виртуальный игрок с тегом `Bot_Idle` сам подключается к хосту и стоит на месте. Основной
редактор с тегом `AutoHost` сам запускает хост.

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
импорта ассета. Окончательно ассет проверяется в задаче 1.9 (бот пишет в лог, что настройки загружены).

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

### Задача 1.9. Коммит этапа 1

1. Проверка `.meta` из раздела 0.2 → пусто.
2. Тесты `Game.Tests.EditMode` зелёные.
3. ```bash
   git add Assets/_Game ProjectSettings/VirtualProjectsConfig.json Docs/BotMVP.md
   git status --short
   git commit -m "Add bot launch options, settings and auto connection"
   ```
   В `git status` перед коммитом не должно быть файлов вне `Assets/_Game`, `ProjectSettings/VirtualProjectsConfig.json`
   и `Docs/`. Если есть, не добавляй их и спроси человека.

---

## Этап 2. Виртуальный ввод и простые профили

Результат этапа: профили `Idle`, `Strafe` и `Wander` работают по сети.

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

**Готово, когда:** компилируется. Отдельных тестов нет (нужна физика сцены), проверка в задаче 2.7.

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

### Задача 2.6. `BotRunner`: игровой цикл и оверлей

**Файл:** `BotRunner.cs` (дополняешь задачу 1.7). Здесь, и только здесь, используются типы Shooter:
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
2. В `UpdateConnection`, в ветке «был подключён, теперь нет» (шаг 5.3 задачи 1.7) добавь `m_Input.ReleaseAll();`.
3. В `UpdatePlayer`, в ветке «новый объект игрока» (шаг 6.2) добавь:
   ```csharp
   m_AimController = playerObject.GetComponentInChildren<AimController>();
   m_WeaponController = playerObject.GetComponentInChildren<WeaponController>();
   m_Behaviour.Reset();
   m_Perception.Reset();
   ```
4. В `UpdatePlayer`, при переходе в «активен» из «не активен» (шаг 6.3) добавь `m_Behaviour.Reset();`, при переходе в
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

### Задача 2.8. Коммит этапа 2

Проверка `.meta` (раздел 0.2) → пусто. Тесты зелёные. Затем:
```bash
git add Assets/_Game
git status --short
git commit -m "Add bot input, perception and Idle, Strafe, Wander profiles"
```

---

## Этап 3. Профиль `Duel`

Результат этапа: бот находит соперника, целится, держит дистанцию и стреляет.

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

**Тесты** `DuelBehaviourTests` (`Game.Tests`), `[SetUp]`/`[TearDown]` с `BotSettings` как в задаче 2.3.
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
- Бот вертится и не наводится → проверь `invertLookX/Y` (задача 2.7), уменьши `lookGain` до `0.2`.

### Задача 3.3. Коммит этапа 3

Проверка `.meta` → пусто, тесты зелёные.
```bash
git add Assets/_Game
git commit -m "Add Duel bot profile"
```

---

## Этап 4. Приёмка MVP

### Задача 4.1. Итоговые проверки

1. `dotnet build Game.csproj -nologo -v q -clp:ErrorsOnly` → без ошибок.
2. `dotnet build Game.Tests.EditMode.csproj -nologo -v q -clp:ErrorsOnly` → без ошибок.
3. Все EditMode-тесты `Game.Tests.EditMode` зелёные (включая старые `CoreFrameworkTests`).
4. `git diff development --stat` — изменения только в `Assets/_Game/`, `ProjectSettings/VirtualProjectsConfig.json`, `Docs/`.
5. `grep -rn "Debug.Log" Assets/_Game/Scripts/Runtime/Bots | grep -v "\[Bot\]"` → пусто (все логи с префиксом).

### Задача 4.2. Приёмка человеком

**⛔ STOP — шаг человека.** Напиши человеку чек-лист и попроси отметить пункты:

> 1. Player 2 с тегом `Bot` подключается к хосту и появляется за 5 секунд.
> 2. Duel: бот находит вас, целится и стреляет; урон проходит.
> 3. Бот после смерти продолжает играть.
> 4. После перезапуска хоста бот переподключается сам.
> 5. Без тегов (уберите теги у Main Editor и Player 2) игра ведёт себя как раньше: никакого автохоста, бота, жёлтой строки.
> 6. Сцена `[BB] Shooter MultiplayerSession` с тегом `Bot`: бот не включается, в консоли предупреждение `[Bot] Scene ... Bot disabled.`

После подтверждения сообщи человеку, что MVP готов, и перечисли коммиты ветки: `git log --oneline development..HEAD`.

---

## Если что-то не работает

| Симптом | Причина | Что делать |
|---------|---------|------------|
| Нет строки `[Bot] Enabled` | Тег не назначен или назван иначе | Попроси человека проверить тег Player 2 в окне Multiplayer Play Mode. Тег должен быть ровно `Bot` или `Bot_<Профиль>` |
| `[Bot] BotSettings not found` | Ассет не импортирован или лежит не там | Проверь путь `Assets/_Game/Resources/BotSettings.asset` и что `m_Script` в нём совпадает с GUID в `BotSettings.cs.meta` |
| Бот бесконечно пишет `Connecting to host...` | Хост не запущен | Проверь, что у Main Editor тег `AutoHost` или что человек нажал Start Host |
| `Connection timed out, retrying` каждые 10 с при запущенном хосте | Разные адреса или порты | Попроси человека проверить, что оба экземпляра в одной сцене `[BB] Shooter`. Адрес по умолчанию берётся из префаба `[BB] NetworkManager` |
| Бот подключён, но стоит при `Bot_Wander` | События не подключены в ассете | Проверь 9 GUID в `BotSettings.asset` (задача 1.5, шаг 5) |
| Строка `[BOT] ... Menu open` | В окне бота открыто меню (Esc) | Попроси человека нажать Esc в окне Player 2 |
| Камера отворачивается от цели | Знак оси Look | `invertLookX: 1` или `invertLookY: 1` в `BotSettings.asset` |
| Камера дрожит у цели | Слишком большой коэффициент | `lookGain: 0.2` |
| Бот целится (`aim True`), но нет выстрелов | Огонь нажат до включения прицела, или идёт перезарядка, или смена оружия | Убедись, что `DuelBehaviour` даёт `WantFire = false` в паузах (тест `Engaged_BurstThenPause`), а `BotInput` нажимает огонь только при `IsAiming` |
| `aim` переключается туда-сюда | Пауза между переключениями слишком мала | `aimToggleCooldown: 0.8` |
| Бот не видит цель за прозрачным объектом | Луч видимости бьёт в коллайдер | Для MVP допустимо. Сообщи человеку объект |

Если проблема не из таблицы: собери строки консоли с `[Bot]`, опиши, что делал, и сообщи человеку. Не меняй код шаблона.

---

## После MVP (не делать сейчас)

1. Сетевые условия на бота через тег (`Bot_Duel_Lag150`) и `UnityTransport.SetDebugSimulatorParameters`.
2. Подключение через сессии Multiplayer Services (Quick Join).
3. NavMesh для навигации (пакет `com.unity.ai.navigation`).
4. Хаос-сценарии: случайные отключения, вход посреди матча.
5. Метрики в лог: выстрелы, попадания, расхождение позиций, RTT.
6. Запись и повтор ввода живого игрока.
