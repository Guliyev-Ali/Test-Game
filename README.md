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

## Сборка и запуск (Windows)

В Build Settings уже входят две сцены: `Assets/Scenes/Main.unity` (индекс 0, bootstrap) и `Assets/Scenes/Levels/HospitalCorridor.unity` (индекс 1). `Main` загружает уровень через `GameBootstrap`.

**В редакторе:** открой `Assets/Scenes/Main.unity`, затем **File → Build Profiles** (или Build Settings) → платформа **Windows** (x64) → **Build**. Папку для сборки выбирай вне репозитория, например `%TEMP%\TestGameWinBuild`.

**Из командной строки** (нужна активная лицензия Unity — запусти Unity Hub и войди):

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
& $unity -batchmode -quit -projectPath "C:\path\to\Test-Game" `
  -buildWindows64Player "$env:TEMP\TestGameWinBuild\TestGame.exe" `
  -logFile "$env:TEMP\testgame-build.log"
```

Успешная сборка: код возврата `0` и строка `Build Finished, Result: Success.` в логе сборки. Запусти `TestGame.exe` из папки сборки.

Лог игрока: `%USERPROFILE%\AppData\LocalLow\TestGame\Test-Game\Player.log` (или путь, указанный в `-logFile`).

## Управление

Основное управление — клавиатура и мышь. В `Assets/InputSystem_Actions.inputactions` есть частичные привязки для геймпада (движение, камера, взаимодействие, прицеливание/выстрел, прыжок, закрытие окна); полная поддержка геймпада — вне MVP.

| Действие | Клавиша / кнопка |
|----------|------------------|
| Движение | WASD / стрелки |
| Камера | мышь |
| Бег | Left Shift |
| Присесть (удерживать) | C |
| Прыжок | Space |
| Взаимодействие (взять, открыть, сохраниться) | E |
| Инвентарь | I / Tab; закрыть — Esc / B на геймпаде |
| Слот инвентаря | 1–6 (выбор и использование предмета) или клик по слоту в окне |
| Выбрать / использовать предмет в окне | клик — выбрать, двойной клик — использовать |
| Перенести / обменять / выбросить предмет | перетащить слот на другой слот — перенести или обменять; перетащить за пределы окна — выбросить на пол (подбирается по E) |
| Смена оружия | слот оружия в инвентаре (1–6 или двойной клик); смена занимает 1,5 с |
| Прицеливание | правая кнопка мыши |
| Выстрел | левая кнопка мыши |
| Перезарядка | R |
| Фонарь | F |
| Пауза | Esc |

**Инвентарь и оружие:** в инвентаре 6 слотов; клик выбирает предмет и показывает его в `SELECTED`, двойной клик использует, перетаскивание на другой слот переносит или меняет предметы местами, перетаскивание за пределы окна выбрасывает предмет перед игроком (его можно подобрать обратно по E). Смена P9 ↔ SMG-9 занимает 1,5 с; в это время нельзя стрелять, целиться и перезаряжаться.

**Сохранение:** чекпоинт у рации (`SaveRadio` на 1F, `SaveRadio_2F` на 2F) хранится в памяти на время запуска игры. После смерти или рестарта уровня состояние восстанавливается, в том числе позиция на 2F; после полного выхода из игры сохранение не сохраняется (в демо это ограничение). Уровень двухэтажный: на 1F — Reception, коридор, Ward Archive, Security, пустая Arena и Exit Hall 1F, на 2F (через лифт в 1F Arena) — зеркальные комнаты и Arena с боссом. После победы над боссом на 2F игрок спускается лифтом на 1F и выходит через Exit Hall 1F (`FinishZone`, `ExitRoomTrigger`); см. `docs/GDD.md`, раздел 8, `docs/DECISIONS.md`, ADR-0014 и ADR-0015.

## Как мы работаем

- `main` защищён: напрямую пушить нельзя. Любая работа — отдельная ветка → Pull Request → ревью → merge.
- Правила для людей и ИИ-агентов: [`AGENTS.md`](AGENTS.md).
- Архитектура и зоны ответственности: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).
- Принятые решения (ADR): [`docs/DECISIONS.md`](docs/DECISIONS.md).
- Задачи для ИИ-агентов: [`docs/TASKS.md`](docs/TASKS.md). Статусы и галочки там не ведём — распределяем на созвонах.
- Чек-лист финальной приёмки демо (для агентов): [`docs/ACCEPTANCE.md`](docs/ACCEPTANCE.md).

## Структура проекта

```text
Assets/
  Art/          Models, Textures, Materials, Animations, VFX
  Audio/        Music, SFX
  Data/         ScriptableObjects (конфиги, данные)
  Prefabs/      Gameplay, UI, Environment
  Scenes/       Main.unity и сцены уровней/разработчиков
  Scripts/      Core, Gameplay, UI, Levels, Editor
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
