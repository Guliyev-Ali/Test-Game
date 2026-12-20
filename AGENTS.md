# AGENTS.md — правила для ИИ-агентов и участников команды

Проект **Test-Game** — 3D-игра на **Unity 6000.7.1f1 (Unity 6.7 LTS, URP)**.

Документация и общение — на русском. Код, имена файлов/ассетов, коммиты, ветки и игровые UI-строки — на английском (если в `docs/DECISIONS.md` не решено иначе).

Этот файл обязателен для всех: и для людей, и для ИИ-агентов (OpenCode и любых других). Если ты ИИ-агент — следуй правилам буквально.

## 0. Главные правила

1. **Один агент = одна задача = одна ветка = одна рабочая папка.** Никогда не работай в чужой папке и не запускай двух агентов в одном клоне/редакторе Unity.
2. **`main` защищён.** Прямой push в `main`, force-push и коммиты в `main` запрещены. Только ветка → Pull Request → merge.
3. **Не выходи за пределы своей зоны** (`docs/ARCHITECTURE.md`). Нашёл проблему вне зоны — создай Issue или напиши в PR, но не правь молча.
4. **Не переписывай чужой код и чужие файлы** без необходимости. Не делай рефакторинг и фичи сверх задачи.
5. **Секреты, токены, пароли, ключи — никогда в репозиторий.** Репозиторий публичный.
6. **Не меняй без согласования:** `ProjectSettings/**`, `Packages/**`, `Assets/Settings/**`, `AGENTS.md`, `.gitattributes`, `LICENSE*`, правила репозитория. Это отдельные PR (зона C / интегратор).

## 1. Перед началом работы

1. Прочитай `AGENTS.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md`, `docs/TASKS.md` и Issue по своей задаче.
2. Убедись, что задача свободна: в Issue нет assignee и она не в статусе `In Progress`. Если доска не ведётся — напиши в чат команды и зафиксируй задачу в Issue.
3. Обнови `main` и создай ветку:

```bash
git fetch origin
git switch main
git pull --ff-only origin main
git switch -c <type>/<short-name>
```

Типы веток: `feat/`, `fix/`, `docs/`, `chore/`, `refactor/`, `test/`, `art/`, `ui/`.

Примеры: `feat/player-movement`, `fix/hud-null-ref`, `docs/update-architecture`.

4. Работай только в своём клоне (или своём `git worktree`). Если несколько человек на одной машине — у каждого своя папка-worktree и своя ветка.

## 2. Правила Unity

- **Версия редактора:** строго `6000.7.1f1`. Не обновляй версию Unity и пакеты в обычных PR.
- **Не редактируй вручную YAML** сцен, префабов, `.asset`, `.mat`, `.controller` и других ассетов Unity. Только через редактор Unity или Editor-скрипты.
- **Сцены и префабы:**
  - у каждой сцены/префаба в конкретный момент один владелец;
  - `Assets/Scenes/Main.unity` — общая точка входа, её правит только назначенный интегратор (зона C) или по договорённости;
  - новые фичи подключай префабами, а не ручным редактированием общей сцены;
  - не редактируй одну сцену/префаб параллельно с другим человеком или агентом.
- **`.meta` файлы:**
  - всегда коммить `.meta` вместе с ассетом/папкой;
  - не удаляй и не меняй GUID вручную;
  - не переименовывай и не перемещай ассеты через проводник Windows — только через Unity (иначе ломаются ссылки).
- **Не коммить:** `Library/`, `Temp/`, `Logs/`, `obj/`, `Build/`, `Builds/`, `UserSettings/`, `*.csproj`, `*.sln`, `.vs/`, `.vscode/`, `.idea/`, `*.unitypackage`. Они уже в `.gitignore`.
- **Бинарные ассеты** (png, psd, fbx, wav, mp3, mp4, ttf и т.д.) идут через Git LFS — см. `.gitattributes`. Не отключай LFS. Файлы больше ~50 МБ и большие видео согласуй с командой (квота LFS ограничена).
- **После изменений:** открой Unity, дождись компиляции, убедись, что в Console нет новых ошибок, проверь изменение в Play Mode (для визуала — сделай скриншот/видео).
- **Unity MCP / автоматизация:** только один запущенный редактор Unity на проект и один агент, подключённый к нему. Не подключайся к чужому запущенному редактору.

## 3. Код

- Язык: C#. Неймспейсы: `TestGame.Core`, `TestGame.Gameplay`, `TestGame.UI`, `TestGame.Editor`.
- Один публичный класс = один файл с тем же именем.
- Поля, которые видны в инспекторе: `[SerializeField] private`, не `public`.
- Не вызывай `FindObjectOfType` / `GameObject.Find` в `Update`; кэшируй ссылки.
- **Границы модулей заданы assembly definitions (asmdef), изменения проверяет компилятор Unity:**
  - `TestGame.Core` (`Assets/Scripts/Core/TestGame.Core.asmdef`) — без ссылок на Gameplay, UI, Editor, Input System и `UnityEngine.UI`;
  - `TestGame.Gameplay` (`Assets/Scripts/Gameplay/TestGame.Gameplay.asmdef`) — ссылается только на `TestGame.Core` и `Unity.InputSystem`; **нельзя** `TestGame.UI`, `UnityEngine.UI`, `TMPro`, `Unity.TextMeshPro`;
  - `TestGame.UI` (`Assets/Scripts/UI/TestGame.UI.asmdef`) — ссылается на `TestGame.Core`, `UnityEngine.UI`, `Unity.InputSystem`; **нельзя** `TestGame.Gameplay`;
  - `TestGame.Editor` (`Assets/Scripts/Editor/TestGame.Editor.asmdef`) — только Editor.
  - Менять состав ссылок в asmdef — только отдельным PR по согласованию и с записью в `docs/DECISIONS.md`.
- **UI и Gameplay не зависят друг от друга напрямую.** Gameplay влияет на UI только через контракты и события в `Assets/Scripts/Core/Contracts/` (например, `HealthChanged`, `AmmoChanged`). Если для задачи нужно, чтобы UI реагировал иначе:
  - не лезь в `Assets/Scripts/UI`, `Assets/Prefabs/UI` и не используй `UnityEngine.UI` / `TestGame.UI` из Gameplay;
  - опиши в Issue/PR, какой контракт или событие нужен; изменения в `Core` идут через зону C, а PR, влияющий на UI, обязательно смотрит `@toggi36`;
  - в PR отметь пункт «Влияет на UI» и запроси ревью у владельца UI.
- Новые общие интерфейсы, события и структуры данных сначала добавляй в `Assets/Scripts/Core/Contracts/` (контракт), затем реализуй.
- Editor-скрипты — только в `Assets/Scripts/Editor/`.
- Перед PR локально запускай проверку границ: `python .github/scripts/check_architecture.py`.
- Комментарии — коротко и по делу, на русском или английском (в рамках файла единообразно).
- Не добавляй новые пакеты в `Packages/manifest.json` без согласования.

## 4. Git и коммиты

- Маленькие коммиты: один коммит — одно логическое изменение.
- Формат сообщений — Conventional Commits:

```text
feat(gameplay): add player movement
fix(ui): prevent HUD null reference on respawn
docs(architecture): describe gameplay/UI contracts
chore(repo): update gitignore
art(player): add hero model
```

- Перед коммитом проверь `git status` и `git diff --staged`: в коммите не должно быть лишних, сгенерированных или чужих файлов.
- Пуш только своей ветки:

```bash
git push -u origin <branch-name>
```

- Не ребейзи/не пушь чужую ветку без договорённости. После merge своего PR удали ветку (кнопка **Delete branch** на GitHub или `git push origin --delete <branch-name>`).

## 5. Pull Request

- Заголовок PR — по Conventional Commits, описание — по шаблону `.github/PULL_REQUEST_TEMPLATE.md`.
- В PR обязательно: что сделано, как проверить, какие файлы/сцены/префабы затронуты, скрин/видео для визуальных изменений, риски.
- Один PR — одна задача и, по возможности, одна зона. Крупные задачи — несколькими PR.
- Ревью и merge: PR, который меняет только файлы своей зоны, можно мержить самому без ожидания ревью (в ruleset `Required approvals: 0`, но обязательны зелёные проверки `architecture-guard` и `zone-guard`). Если PR затрагивает чужую зону (включая asmdef, контракты в `Core`, файлы `UI`/`Gameplay`), **нужен Approve владельца каждой затронутой чужой зоны** — это проверяет обязательная проверка `zone-guard`. CODEOWNERS автоматически зовёт владельцев зон в ревьюеры. Ревью напарника по своей зоне — по желанию, если нужна вторая пара глаз.
- После merge подтяни `main` к себе:

```bash
git switch main
git pull --ff-only origin main
```

## 6. Definition of Done

- [ ] Задача из Issue выполнена, критерии приёмки закрыты.
- [ ] Проект компилируется без ошибок; в Console нет новых ошибок.
- [ ] Изменение проверено в Play Mode (написать в PR, что именно проверял).
- [ ] Нет конфликтов с `main`; все `.meta` на месте; нет лишних/сгенерированных файлов.
- [ ] `python .github/scripts/check_architecture.py` проходит; CI `architecture-guard` зелёный.
- [ ] Если затронута чужая зона — есть апрув её владельца; CI `zone-guard` зелёный.
- [ ] `docs/TASKS.md` и Issue обновлены; при изменении архитектуры/договорённостей обновлён `docs/DECISIONS.md`.
- [ ] PR открыт, описание заполнено, CI зелёный; если затронута чужая зона — есть Approve её владельца; ветка удалена после merge.

## 7. Координация и передача работы

- Вся важная информация живёт в репозитории (Issue, PR, `docs/`), а не в личных чатах ИИ.
- ИИ-агенты не видят переписку друг друга — поэтому договорённости дублируй в Issue/PR/`docs/DECISIONS.md`.
- Завершая задачу или сессию, оставь короткий handoff в PR/Issue: что сделано, что осталось, где смотреть, какие риски.
- Большую задачу веди как Draft PR и разбивай на подзадачи.
- Документацию ведём на русском; одно решение = одна запись в `docs/DECISIONS.md`.
