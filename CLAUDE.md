# MultiplayerThirdPersonGame

Мультиплеерная игра от третьего лица на Unity **6000.6.12f1** (URP 17.6). Основа — шаблон Unity
«Multiplayer Third Person Gameplay» 1.0.9: Netcode for GameObjects 2.14, Multiplayer Services 2.4.1,
Cinemachine, Input System, Animation Rigging, VFX Graph, Multiplayer Play Mode.

Ответы пользователю — на русском. Идентификаторы и комментарии в коде — на английском, как в шаблоне.

## Где что лежит

| Путь | Что это |
|------|---------|
| `Assets/_Game/` | **Наш код и контент.** Новое кладём сюда. |
| `Assets/Core/` | Основа шаблона: игрок, движение, камера, HUD, звук, статы, взаимодействия, сеть |
| `Assets/Platformer/` | Пример надстройки над Core: прыжковые площадки, телепорты, гравитация |
| `Assets/Shooter/` | Пример надстройки над Core: модульное оружие и снаряды. Здесь же арт окружения, который используют и сцены Platformer |
| `Assets/Blocks/` | UI сессий на UI Toolkit (Quick Join, вход по коду, список сессий), схема Element + ViewModel |
| `Assets/DefaultNetworkPrefabs.asset` | Список сетевых префабов |

Код шаблона без необходимости не правим: расширяем его из `Assets/_Game/` через точки расширения ниже.

Сцены идут парами: `Assets/<Модуль>/TestScenes/[BB] <Модуль>.unity` подключается напрямую через
`GameNetworkManager`, а `[BB] <Модуль> MultiplayerSession.unity` — через сессии Multiplayer Services.
Демо UI сессий: `Assets/Blocks/MultiplayerSession/Scenes/`.

## Сборки (asmdef)

| Сборка | Путь | GUID для ссылок |
|--------|------|-----------------|
| `Game` | `Assets/_Game/Scripts/Runtime/` | `dca75e200c8aa5586fd5056de7e8f073` |
| `Game.Tests.EditMode` | `Assets/_Game/Tests/EditMode/` | — |
| `Blocks.Gameplay.Core` | `Assets/Core/Scripts/Runtime/` | `ef87a43ecdba048edb51f3a3e5f7c971` |
| `Blocks.Gameplay.Shooter` | `Assets/Shooter/Scripts/Runtime/` | `3e40dc395626b4d2eb45571a9dbe52c0` |
| `Blocks.Gameplay.Platformer` | `Assets/Platformer/Scripts/` | `07f28fc9b4d1449b29ec487c4f0e8375` |
| `Blocks.Sessions`, `Blocks.Sessions.Common`, `Blocks.Common` | `Assets/Blocks/*/Runtime/` | см. `.asmdef.meta` |

`Game` ссылается на Core, Shooter, Platformer, Netcode, Collections, Input System, Cinemachine и TextMeshPro.
`Game.Tests.EditMode` видит `internal`-члены `Game` (см. `AssemblyInfo.cs`). Новой зависимости из пакета
нужна ссылка в `Game.asmdef`; GUID берётся из `.asmdef.meta` этого пакета в `Library/PackageCache/`.

## Точки расширения шаблона

- `IPlayerAddon` (`Core/Scripts/Runtime/Framework/Addons/`) — добавка к игроку.
- `IMovementAbility`, `MovementModifier` (`Core/.../Framework/MovementAbility/`) — способности движения.
- `ModularInteractable` + `IInteractionEffect` (`Core/.../Framework/Interaction/`) — интерактивные объекты;
  примеры эффектов в `Platformer/Scripts/Framework/`.
- `IFiringMechanism`, `IShootingBehavior`, `IProjectileEffect`, `IMovementBehavior`
  (`Shooter/Scripts/Runtime/Framework/`) — оружие и снаряды.
- `GameEvent`/`GameEvent<T>` (`Core/Scripts/Runtime/GameEvents/`) — каналы событий на ScriptableObject;
  ассеты событий лежат в папках `*/GameEvents/`.

## Сеть

- `NetworkManager` — префаб `Assets/Core/Prefabs/[BB] NetworkManager.prefab` (класс `GameNetworkManager`).
  Топология Distributed Authority, `UseCMBService` выключен: роль DA-сервиса играет хост.
- Сессии: `Assets/Blocks/MultiplayerSession/Settings/SessionSettings.asset`, тип сети Relay.
  Нужен привязанный проект Unity Cloud (уже привязан).
- Авторитет у владельца объекта: проверяем `HasAuthority`/`IsOwner`, RPC пишем как
  `[Rpc(SendTo.Authority | Everyone | Owner)]`, как в шаблоне, а не устаревшими `ServerRpc`/`ClientRpc`.
- Новый сетевой префаб регистрируем в `Assets/DefaultNetworkPrefabs.asset`.

## Как проверять изменения

1. **Компиляция без редактора, около 5 с.** Из корня репозитория:
   `dotnet build Game.csproj -nologo -v q -clp:ErrorsOnly` (или `Blocks.Gameplay.Shooter.csproj` и т. п.).
   Файлы `.csproj` генерирует Unity: новый `.cs` попадёт в сборку только после регенерации
   (открытый редактор или Preferences → External Tools → Regenerate project files).
   Собираем конкретный `.csproj`, а не `.sln`: `Assembly-CSharp*.csproj` бывают устаревшими.
2. **Редактор открыт: Unity CLI** (`unity`, пакет `com.unity.pipeline`). Связь: `unity pipeline editors`.
   - консоль: `unity command console get --level error`
   - перекомпиляция: `unity command script recompile`, затем `unity command script recompile_status`
   - тесты: `unity command test run --mode editor --filter-type Assembly --filter Game.Tests.EditMode`
   - Play Mode: `unity command editor.playmode start` / `stop` — команда возвращается, когда игра уже
     идёт, ждать не нужно; в Play Mode `editor status` отдаёт `"status": "playing"`, а не `ready`
   - скриншот: `unity command --result-only capture game_view --output-path <файл.png>`
   - поиск команд: `unity command --query <слово>`
   - порядок флагов: глобальные (`--no-banner`, `--json`) ставим до `command`, флаги `command`
     (`--result-only`, `--timeout`) — до имени группы. Всё после имени команды уходит в редактор как её
     параметры, и лишний флаг там даёт `INVALID_COMMAND_ARGS`. Пример:
     `unity --no-banner command --result-only editor status`
   - открыть проект и дождаться готовности редактора: `unity projects open . --until-ready`
3. **Редактор закрыт: batchmode.** Падает, если проект открыт в редакторе (блокировка проекта):
   ```
   "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Game.Tests.EditMode -testResults <файл.xml> -logFile <файл.log>
   ```
   Ошибки компиляции ищем в логе по `error CS`.

## Правила и подводные камни

- **Перезагрузка домена при входе в Play Mode выключена.** Статические поля переживают перезапуск.
  Статические кэши, синглтоны и события сбрасываем методом с
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`
  (пример: `Assets/Core/Scripts/Runtime/Components/CoreDirector.cs`).
- **У каждого файла и папки в `Assets/` есть `.meta` с GUID.** При переносе или переименовании двигаем
  `.meta` вместе с файлом, иначе ломаются ссылки. Пустые папки не создаём: git их не хранит, и Unity
  потом удалит осиротевший `.meta`.
- **Сцены и префабы — текстовый YAML на мегабайты.** Мелкие правки полей вручную допустимы. Крупные изменения
  делаем кодом, editor-скриптом или командами `unity command` (scene, prefab, gameobject).
- **Скобки `[BB]` в путях.** В шаблонах git и LFS (`.gitattributes`, `.gitignore`, `git lfs pull --include`)
  квадратные скобки — набор символов. Экранируем `\[BB\]` или заменяем на `*`.
- **LFS.** Бинарные ассеты (`png`, `tif`, `fbx`, `wav`, `exr`, `bytes` и др.) идут через LFS, см. `.gitattributes`.
  Новый бинарный тип добавляем в `.gitattributes` до первого коммита с ним.
- **Слияние сцен и префабов** идёт через UnityYAMLMerge. Драйвер прописан в локальном `.git/config`,
  путь привязан к версии редактора.
- **`Library/PackageCache/`** — исходники пакетов, только для чтения. Ищем в конкретном пакете
  (`Library/PackageCache/com.unity.netcode.gameobjects@*/`), а не по всей `Library`: это очень медленно.
- **Стиль кода — как в шаблоне.** Сериализуемые поля: `[SerializeField] private` в camelCase.
  Прочие приватные поля: `m_PascalCase`. XML-комментарии у публичных членов, блоки `#region`.
- Ветка по умолчанию — `development`.
