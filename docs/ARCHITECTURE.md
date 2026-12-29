# Архитектура и зоны ответственности

> Статус: стартовый документ. Впишите имена владельцев и поправьте под выбранную игру.
> Любое изменение архитектуры или договорённостей фиксируйте в [`DECISIONS.md`](DECISIONS.md).

## 1. Стек

- Unity **6000.7.1f1** (Unity 6.7 LTS), 3D, **URP 17.7** (`com.unity.render-pipelines.universal`).
- **Input System 6.7** (`com.unity.inputsystem`) — ввод только через него, не через старый `UnityEngine.Input`.
- **UGUI 2.7** (`com.unity.ugui`) — интерфейс; UI Toolkit — только по отдельному решению в `DECISIONS.md`.
- Git + GitHub, Git LFS для бинарных ассетов.

## 2. Зоны ответственности

Главный принцип: **у каждой папки, системы, сцены и префаба есть один хозяин**. Остальные могут читать и предлагать изменения, но менять — только через PR с ревью владельца или по явной договорённости с ним.

| Зона | Роль | Владелец | Основные файлы и папки |
|------|------|----------|------------------------|
| **A** | Gameplay / Systems | `Fransizko` | `Assets/Scripts/Gameplay/**`, `Assets/Prefabs/Gameplay/**`, `Assets/Data/Gameplay/**` |
| **B** | UI / Content / Levels | `toggi36` | `Assets/Scripts/UI/**`, `Assets/Scripts/Levels/**`, `Assets/Prefabs/UI/**`, `Assets/Scenes/Levels/**`, `Assets/Art/**`, `Assets/Audio/**` |
| **C** | Core / Build / Integration | `Guliyev-Ali` | `Assets/Scripts/Core/**`, `Assets/Scripts/Editor/**`, `Assets/Settings/**`, `Assets/Scenes/Main.unity`, `Packages/**`, `ProjectSettings/**`, `.github/**` |
| **Все** | Документация и договорённости | все | `AGENTS.md`, `docs/**` — отдельным PR, желательно с апрувом напарника |

Это стартовое распределение. Если удобнее поделить иначе — поправьте таблицу отдельным PR и зафиксируйте в `DECISIONS.md`.

Правила для общих файлов:

- `Assets/Scenes/Main.unity` — общая точка входа. Её правит только интегратор (зона C) или тот, с кем договорились заранее.
- `Assets/InputSystem_Actions.inputactions`, `Assets/Settings/**`, `Packages/manifest.json`, `ProjectSettings/**`, `AGENTS.md`, `.gitattributes`, `LICENSE*` — не трогать в фичевых PR.
- Если нужна правка в чужой зоне — напиши в PR или попроси владельца; не правь молча.

## 3. Структура проекта

```text
Assets/
  Art/
    Animations/       анимации и контроллеры
    Materials/        URP-материалы
    Models/           модели, меши, риги
    Textures/         текстуры
    VFX/              эффекты, шейдеры
  Audio/
    Music/
    SFX/
  Data/               ScriptableObjects: конфиги, параметры, события
  Prefabs/
    Gameplay/         персонаж, враги, предметы, интерактивные объекты
    UI/               экраны, HUD, виджеты
  Scenes/
    Main.unity        сцена входа: bootstrap (build index 0)
    Levels/           сцены уровней (по одной на уровень/владельца)
    Dev/              личные тестовые сцены разработчиков (не в build)
  Scripts/
    Core/             bootstrap, контракты, события, сохранения, настройки, сервисы
      Contracts/      интерфейсы и события для связи модулей
      TestGame.Core.asmdef
    Gameplay/         игровые системы
      TestGame.Gameplay.asmdef
    UI/               HUD, меню, презентеры
      TestGame.UI.asmdef
    Levels/           логика этажей и лифта: Elevator.cs, ElevatorButton.cs (namespace TestGame.Levels)
    Editor/           редакторные инструменты и валидаторы
      TestGame.Editor.asmdef
  Settings/           URP-ассеты, volume-профили, renderer'ы (зона C)
  InputSystem_Actions.inputactions
Packages/             manifest.json, packages-lock.json (зона C)
ProjectSettings/      настройки проекта (зона C)
docs/                 GDD, архитектура, решения, задачи
```

Пустые папки в git не хранятся — в них лежат `.gitkeep`. Не удаляй чужие `.gitkeep` без необходимости.

## 4. Модули и зависимости

```text
Core  ←  Gameplay
  ↑
  └────  UI
```

- **Core** — фундамент: загрузка сцен/потока игры, сохранения и настройки, общие контракты (`Core/Contracts`), события, пулы, аудио-сервис, утилиты. **Не знает** о `Gameplay` и `UI`.
- **Gameplay** — персонаж, управление, камера, взаимодействие, инвентарь, боевка, враги, триггеры, игровые правила. Зависит только от `Core` и Unity.
- **UI** — HUD, меню, пауза, экраны настроек. Зависит от `Core` и контрактов; не содержит игровой логики и не вызывается из `Gameplay` напрямую.
- **Editor** — редакторные скрипты и инструменты; в сборку не попадает, лежит в `Assets/Scripts/Editor/`.

Границы модулей закреплены assembly definitions (проверяются компилятором Unity и CI `architecture-guard`):

| Сборка | Файл | Ссылки | Что запрещено |
|--------|------|--------|---------------|
| `TestGame.Core` | `Assets/Scripts/Core/TestGame.Core.asmdef` | только Unity | `Gameplay`, `UI`, `TestGame.Editor`, `UnityEngine.UI`, `TMPro`, `Unity.InputSystem` |
| `TestGame.Gameplay` | `Assets/Scripts/Gameplay/TestGame.Gameplay.asmdef` | `TestGame.Core`, `Unity.InputSystem` | `TestGame.UI`, `UnityEngine.UI`, `TMPro`, `TestGame.Editor` |
| `TestGame.UI` | `Assets/Scripts/UI/TestGame.UI.asmdef` | `TestGame.Core`, `UnityEngine.UI`, `Unity.InputSystem` | `TestGame.Gameplay`, `TestGame.Editor` |
| `TestGame.Editor` | `Assets/Scripts/Editor/TestGame.Editor.asmdef` | `TestGame.Core`, `TestGame.Gameplay`, `TestGame.UI`, `Unity.InputSystem` | только Editor-платформа |

Скрипты этажей и лифта (`Assets/Scripts/Levels/**`, зона B, namespace `TestGame.Levels`) пока компилируются в `Assembly-CSharp`: отдельного asmdef у папки нет. После появления `Assets/Scripts/Levels/TestGame.Levels.asmdef` (ссылка на `TestGame.Core`) сборка добавляется в таблицу выше и в проверку `.github/scripts/check_architecture.py`.

Важно: **физическое расположение файла в папке Gameplay не гарантирует, что код не про UI.** Если код в `Scripts/Gameplay` пытается использовать `TestGame.UI` или `UnityEngine.UI`, сборка не скомпилируется. Если нужно повлиять на UI — только событие/контракт из `Core`, а изменение контракта проходит через зону C и ревью владельца UI.

Связь `Gameplay ↔ UI` — только через контракты и события из `Core` (например, `IDamageable`, `HealthChangedEvent`). Порядок работы:

1. Сначала в `main` попадает контракт (интерфейс/событие/структура) — маленьким PR в `Core`.
2. Затем `Gameplay` и `UI` параллельно реализуют свои стороны, не залезая в чужие папки.

### Загрузка сцен и bootstrap (C-02)

- `Assets/Scripts/Core/GameBootstrap.cs` — постоянный менеджер сцен (`DontDestroyOnLoad`), не зависит от `Gameplay` и `UI`. Объект `Game Bootstrap` лежит в `Main.unity`; в `Dev`-сценах без него bootstrap создаётся автоматически при старте Play Mode, поэтому `GameBootstrap.Instance` доступен и при прямом запуске dev-сцены.
- Поле `Initial Level Scene` у `Game Bootstrap` в `Main.unity` — имя сцены из Build Settings, которое загружается после `Main` (пусто — остаёмся в `Main`). Сейчас в Build Settings входят `Main.unity` (индекс 0) и `Assets/Scenes/Levels/HospitalCorridor.unity` (индекс 1), а `Initial Level Scene` = `HospitalCorridor`.
- API для `Gameplay` и `UI`:
  - `GameBootstrap.Instance.LoadLevel(sceneName)` — загрузить сцену в режиме `Single`; принимает имя или путь сцены из Build Settings, а в Editor Play Mode — ещё и путь к scene-ассету вне Build Settings (например, `Assets/Scenes/Dev/Fransizko.unity`; по одному имени вне Build Settings сцена не ищется). В сборке игры доступны только сцены из Build Settings. Возвращает `false`, если уже идёт загрузка, имя пустое или сцена недоступна;
  - `GameBootstrap.Instance.RestartLevel()` — перезагрузить текущий уровень (например, после смерти игрока); в Editor Play Mode работает и для dev-сцены вне Build Settings (загрузка идёт по сохранённому пути сцены; если её нет в Build Settings, используется `EditorSceneManager.LoadSceneAsyncInPlayMode`);
  - `CurrentLevelScene`, `IsLoading`, события `LevelLoadStarted(string)` и `LevelLoaded(string)` (оба передают имя сцены).
- Для `A-03` и `B-03`: рестарт после смерти — `GameBootstrap.Instance.RestartLevel()`; UI подписывается на события в `OnEnable` и отписывается в `OnDisable`. `Main.unity` остаётся сценой входа в Build Settings.

### События для UI (`Core/Contracts/GameEvents.cs`)

Подписка — в `OnEnable`, отписка — в `OnDisable`; статические события сбрасываются в `Reset()` при старте Play Mode. Снимки состояния передаются структурами (`HealthChangedEvent`, `StaminaChangedEvent`, `AmmoChangedEvent`, `FlashlightBatteryChangedEvent`, `InventoryChangedEvent`, `InteractionPromptChangedEvent`), простые флаги и индексы — через `Action<T>`.

| Событие | Payload | Кто поднимает | Когда |
|---------|---------|---------------|-------|
| `InventoryOpenChanged` | `bool` (открыто) | Gameplay (`Inventory`) | Окно инвентаря открывается и закрывается по `I` / `Tab`; `Esc` только закрывает окно, как и кнопка закрытия в UI, смерть или выключение; UI только показывает или прячет окно |
| `InventoryCloseRequested` | нет | UI (необязательно) | Нажата кнопка закрытия в окне инвентаря; Gameplay закрывает инвентарь штатным путём |
| `InventorySlotUseRequested` | `int` (индекс 0–5) | UI | Двойной клик по ячейке инвентаря; Gameplay проверяет индекс и вызывает `Inventory.UseSlot(i)`, результат приходит в `InventoryChanged` |
| `InventorySlotDropRequested` | `int` (индекс 0–5) | UI | Перетаскивание ячейки за пределы окна инвентаря; Gameplay проверяет индекс и выбрасывает предмет из указанного слота в мир, результат приходит в `InventoryChanged` |
| `InventorySlotMoveRequested` | `int, int` (откуда и куда, индексы 0–5) | UI | Перетаскивание ячейки на другую ячейку; Gameplay проверяет индексы, переносит предмет или меняет предметы местами, результат приходит в `InventoryChanged` |
| `AimingChanged` | `bool` (прицеливание) | Gameplay (`WeaponAim`) | Начало или конец прицеливания (ПКМ / LT); UI скрывает или возвращает прицел в центре |
| `DemoEnded` | нет | Gameplay (`DemoEnding`) | Начало финального затемнения после плёнки; UI рисует экран «To be continued» |

Методы-подъёмники: `RaiseInventoryOpenChanged(bool)`, `RaiseInventoryCloseRequested()`, `RaiseInventorySlotUseRequested(int)`, `RaiseInventorySlotDropRequested(int)`, `RaiseInventorySlotMoveRequested(int, int)`, `RaiseAimingChanged(bool)`, `RaiseDemoEnded()`.

## 5. Сцены и префабы

- **Prefab-first:** каждая фича собирается как префаб в `Assets/Prefabs/...` и подключается в сцену. Так несколько человек могут работать параллельно и не конфликтовать в `Main.unity`.
- **Один владелец на сцену/префаб в моменте.** Не редактируй `Main.unity` или общий префаб одновременно с другим человеком/агентом.
- `Assets/Scenes/Main.unity` — минимальная сцена входа: `Game Bootstrap`, камера, свет и Global Volume. Уровень и UI живут в `Assets/Scenes/Levels/HospitalCorridor.unity` и загружаются bootstrap'ом; сборка и bootstrap описаны в разделе 4 и ADR-0013.
- Личные тестовые сцены — `Assets/Scenes/Dev/<ник>.unity`, в Build Settings не добавляются.
- Сцены уровней — `Assets/Scenes/Levels/<level-name>.unity`, у каждой один владелец.
- Serialization Mode — **Force Text** (уже включено), `.meta` всегда коммитятся вместе с ассетом.
- Не редактируй YAML сцен/префабов вручную и не перемещай ассеты через проводник Windows — только средствами Unity.

## 6. Соглашения по коду

- Неймспейсы: `TestGame.Core`, `TestGame.Gameplay`, `TestGame.UI`, `TestGame.Levels`, `TestGame.Editor`.
- Один публичный класс = один файл с тем же именем. Имена файлов и классов — на английском.
- Инспекторные поля: `[SerializeField] private`.
- Не вызывай `FindObjectOfType`, `FindFirstObjectByType`, `GameObject.Find` в `Update` — кэшируй ссылки в `Awake`/`Start` или передавай через `[SerializeField]`.
- Не используй `public` поля для данных — свойства или `[SerializeField] private` + публичный геттер.
- Магические числа и конфиги — в `Assets/Data` (ScriptableObject) или `const`.
- Editor-код — только в `Assets/Scripts/Editor/`.
- Форматирование — по `.editorconfig` (4 пробела, LF).
- Границы модулей заданы asmdef-файлами (см. раздел 4). Не меняй состав ссылок в asmdef без отдельного PR и записи в `docs/DECISIONS.md`.
- Не используй `UnityEngine.UI`, `TMPro`, `TestGame.UI` в `Core` и `Gameplay`; `TestGame.Gameplay` — в `UI`.

## 7. Ассеты и данные

- Исходники и экспорт — в `Assets/Art/...` и `Assets/Audio/...`; бинарники идут через Git LFS.
- Крупные исходники (PSD, .blend, сырое видео) и файлы > ~50 МБ — только по согласованию; при нехватке квоты LFS храним вне git (облако/диск) и кладём в репо только экспортированные игровые ассеты.
- Чужие ассеты (модели, звуки, шрифты, музыка) — только с лицензией, разрешающей коммерческое распространение в составе игры, и записью в `CREDITS.md`.
- Готовые сборки (`Build/`, `Builds/`, `*.apk`, `*.exe`) в git не коммитим — только артефакты CI или релизы.

## 8. Защита границ

- **CODEOWNERS** (`.github/CODEOWNERS`) — автоматически запрашивает ревью у владельца зоны, если PR меняет файлы этой зоны.
- **Ruleset `main-protection`** — `Required approvals: 0` и обязательные проверки `architecture-guard`, `asset-guard`, `zone-guard`: PR только в своей зоне можно мержить самому; если PR задел чужую зону, его не даст смержить красный `zone-guard` до Approve владельца зоны. Галочка «Require review from Code Owners» не включается: у зоны один владелец, а GitHub не позволяет апрувить собственный PR.
- **asmdef** — компилятор не даёт `Gameplay`/`Core` ссылаться на `UI` и `UnityEngine.UI`, а `UI` — на `Gameplay`.
- **CI `Zone guard`** (`.github/workflows/zone-guard.yml`):
  - `architecture-guard` — запускает `.github/scripts/check_architecture.py`: проверяет ссылки в asmdef и запрещённые `using`/упоминания неймспейсов в коде;
  - `asset-guard` — запускает `.github/scripts/check_assets.py`: проверяет, что у каждого файла и папки в `Assets/` есть `.meta`, GUID в `.meta` валидны и уникальны, а временных файлов в `Assets/` нет (`.gitkeep` — исключение, Unity его не импортирует);
  - `zone-guard` — проверяет, что PR, затронувший чужую зону, имеет апрув (`APPROVED`) от владельца этой зоны; если владелец позже запросил изменения или его апрув снят — проверка падает.
- Локально перед PR: `python .github/scripts/check_architecture.py` и `python .github/scripts/check_assets.py`.
