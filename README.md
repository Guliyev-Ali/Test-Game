# Test-Game

3D-игра на **Unity 6.7 LTS (6000.7.1f1, URP)**. Совместный проект трёх человек и их ИИ-агентов (OpenCode) в одном репозитории.

> Название, жанр и идею игры команда фиксирует в [`docs/GDD.md`](docs/GDD.md).

## Стек

- Unity **6000.7.1f1** (Unity 6.7 LTS), 3D, Universal Render Pipeline (URP 17.7)
- Input System 6.7, UGUI 2.7
- Git + GitHub, Git LFS для бинарных ассетов

## Быстрый старт

1. Установи Unity **6000.7.1f1** через Unity Hub — версия должна совпадать у всех троих.
2. Установи Git и Git LFS (`git lfs install`), настрой имя и почту:
   ```bash
   git config --global user.name "Твоё имя"
   git config --global user.email "твой@email"
   ```
3. Клонируй репозиторий:
   ```bash
   git clone https://github.com/Guliyev-Ali/Test-Game.git
   cd Test-Game
   ```
4. Unity Hub → **Add → Add project from disk** → выбери папку `Test-Game`.
5. Открой проект, дождись импорта и открой сцену `Assets/Scenes/Main.unity`.
6. Открой OpenCode **в папке репозитория** — он автоматически прочитает [`AGENTS.md`](AGENTS.md).

## Как мы работаем

- `main` защищён: напрямую пушить нельзя. Любая работа — отдельная ветка → Pull Request → ревью → merge.
- Правила для людей и ИИ-агентов: [`AGENTS.md`](AGENTS.md).
- Архитектура и зоны ответственности: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).
- Принятые решения (ADR): [`docs/DECISIONS.md`](docs/DECISIONS.md).
- Задачи для ИИ-агентов: [`docs/TASKS.md`](docs/TASKS.md). Статусы и галочки там не ведём — распределяем на созвонах.

## Структура проекта

```text
Assets/
  Art/          Models, Textures, Materials, Animations, VFX
  Audio/        Music, SFX
  Data/         ScriptableObjects (конфиги, данные)
  Prefabs/      Gameplay, UI, Environment
  Scenes/       Main.unity и сцены уровней/разработчиков
  Scripts/      Core, Gameplay, UI, Editor
  Settings/     URP-настройки и volume-профили
  InputSystem_Actions.inputactions
Packages/       manifest.json, packages-lock.json
ProjectSettings/
docs/           GDD, архитектура, решения, задачи
```

## Лицензии

- Код — проприетарная лицензия «All Rights Reserved», см. [`LICENSE`](LICENSE). Без письменного разрешения правообладателей код нельзя использовать, копировать, изменять, распространять или продавать.
- Оригинальные ассеты (арт, модели, звук, музыка) — проприетарная лицензия «All Rights Reserved», см. [`LICENSE-ASSETS`](LICENSE-ASSETS).
- Сторонние материалы — [`CREDITS.md`](CREDITS.md). Они не покрываются лицензиями проекта и остаются под своими лицензиями; любой чужой ассет добавляем только с лицензией, разрешающей коммерческое распространение в составе игры, и записью в `CREDITS.md`.
