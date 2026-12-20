# Архитектура и зоны ответственности

> Статус: стартовый документ. Впишите имена владельцев и поправьте под выбранную игру.
> Любое изменение архитектуры или договорённостей фиксируйте в [`DECISIONS.md`](DECISIONS.md).

## 1. Стек

- Unity **6000.7.1f1** (Unity 6.7 LTS), 3D, **URP 17.7** (`com.unity.render-pipelines.universal`).
- **Input System 6.7** (`com.unity.inputsystem`) — ввод только через него, не через старый `UnityEngine.Input`.
- **UGUI 2.7** (`com.unity.ugui`) — интерфейс; UI Toolkit — только по отдельному решению в `DECISIONS.md`.
- Git + GitHub, Git LFS для бинарных ассетов.

## 2. Зоны ответственности

Главный принцип: **у каждой папки, системы, сцены и префаба есть один хозяин**. Остальные могут читать и предлагать изменения, но менять — только через PR с ревью владельца или по явной договорённости в Issue.

| Зона | Роль | Владелец | Основные файлы и папки |
|------|------|----------|------------------------|
| **A** | Gameplay / Systems | `Fransizko` | `Assets/Scripts/Gameplay/**`, `Assets/Prefabs/Gameplay/**`, `Assets/Data/Gameplay/**` |
| **B** | UI / Content / Levels | `toggi36` | `Assets/Scripts/UI/**`, `Assets/Prefabs/UI/**`, `Assets/Scenes/Levels/**`, `Assets/Art/**`, `Assets/Audio/**` |
| **C** | Core / Build / Integration | `Guliyev-Ali` | `Assets/Scripts/Core/**`, `Assets/Scripts/Editor/**`, `Assets/Settings/**`, `Assets/Scenes/Main.unity`, `Packages/**`, `ProjectSettings/**`, `.github/**` |
| **Все** | Документация и договорённости | все | `AGENTS.md`, `docs/**` — отдельным PR, желательно с апрувом напарника |

Это стартовое распределение. Если удобнее поделить иначе — поправьте таблицу отдельным PR и зафиксируйте в `DECISIONS.md`.

Правила для общих файлов:

- `Assets/Scenes/Main.unity` — общая точка входа. Её правит только интегратор (зона C) или тот, с кем договорились заранее.
- `Assets/InputSystem_Actions.inputactions`, `Assets/Settings/**`, `Packages/manifest.json`, `ProjectSettings/**`, `AGENTS.md`, `.gitattributes`, `LICENSE*` — не трогать в фичевых PR.
- Если нужна правка в чужой зоне — создай Issue или попроси владельца; не правь молча.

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
    Main.unity        главная сцена (build scene)
    Levels/           сцены уровней (по одной на уровень/владельца)
    Dev/              личные тестовые сцены разработчиков (не в build)
  Scripts/
    Core/             bootstrap, контракты, события, сохранения, настройки, сервисы
      Contracts/      интерфейсы и события для связи модулей
    Gameplay/         игровые системы
    UI/               HUD, меню, презентеры
    Editor/           редакторные инструменты и валидаторы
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

Связь `Gameplay ↔ UI` — только через контракты и события из `Core` (например, `IDamageable`, `HealthChangedEvent`). Порядок работы:

1. Сначала в `main` попадает контракт (интерфейс/событие/структура) — маленьким PR в `Core`.
2. Затем `Gameplay` и `UI` параллельно реализуют свои стороны, не залезая в чужие папки.

## 5. Сцены и префабы

- **Prefab-first:** каждая фича собирается как префаб в `Assets/Prefabs/...` и подключается в сцену. Так несколько человек могут работать параллельно и не конфликтовать в `Main.unity`.
- **Один владелец на сцену/префаб в моменте.** Не редактируй `Main.unity` или общий префаб одновременно с другим человеком/агентом.
- `Assets/Scenes/Main.unity` — только точка сборки: камера, окружение, менеджеры, экземпляры префабов. Вся логика — в префабах и скриптах.
- Личные тестовые сцены — `Assets/Scenes/Dev/<ник>.unity`, в Build Settings не добавляются.
- Сцены уровней — `Assets/Scenes/Levels/<level-name>.unity`, у каждой один владелец.
- Serialization Mode — **Force Text** (уже включено), `.meta` всегда коммитятся вместе с ассетом.
- Не редактируй YAML сцен/префабов вручную и не перемещай ассеты через проводник Windows — только средствами Unity.

## 6. Соглашения по коду

- Неймспейсы: `TestGame.Core`, `TestGame.Gameplay`, `TestGame.UI`, `TestGame.Editor`.
- Один публичный класс = один файл с тем же именем. Имена файлов и классов — на английском.
- Инспекторные поля: `[SerializeField] private`.
- Не вызывай `FindObjectOfType`, `FindFirstObjectByType`, `GameObject.Find` в `Update` — кэшируй ссылки в `Awake`/`Start` или передавай через `[SerializeField]`.
- Не используй `public` поля для данных — свойства или `[SerializeField] private` + публичный геттер.
- Магические числа и конфиги — в `Assets/Data` (ScriptableObject) или `const`.
- Editor-код — только в `Assets/Scripts/Editor/`.
- Форматирование — по `.editorconfig` (4 пробела, LF).
- Assembly Definition пока не используем; когда модули разрастутся — введём отдельным решением.

## 7. Ассеты и данные

- Исходники и экспорт — в `Assets/Art/...` и `Assets/Audio/...`; бинарники идут через Git LFS.
- Крупные исходники (PSD, .blend, сырое видео) и файлы > ~50 МБ — только по согласованию; при нехватке квоты LFS храним вне git (облако/диск) и кладём в репо только экспортированные игровые ассеты.
- Чужие ассеты (модели, звуки, шрифты, музыка) — только с лицензией, совместимой с проектом, и записью в `CREDITS.md`.
- Готовые сборки (`Build/`, `Builds/`, `*.apk`, `*.exe`) в git не коммитим — только артефакты CI или релизы.
