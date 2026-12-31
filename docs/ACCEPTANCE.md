# Финальная приёмка MVP — чек-лист для агентов

Рабочий чек-лист зоны C перед отчётом о готовности демо (GDD, раздел 8). Рассчитан на агента: команды, пути, имена объектов в сцене и критерии «прошло / не прошло».

Как пользоваться:

- Проходить сверху вниз на замороженном `main`, когда хвосты зон A и B закрыты, а сцена `HospitalCorridor` освобождена.
- Приёмка ничего не меняет в `Assets/`, сценах, префабах и настройках. Найденные дефекты фиксируются в обсуждении #24 (или отдельной задачей) и исправляются владельцем зоны, а не зоной C.
- Билд, логи и скриншоты складывать вне репозитория (например, в `%TEMP%`), в git не коммитить.
- Если пункт не проходит — приёмка останавливается на этом пункте, в отчёт идёт шаг, ожидаемое и фактическое поведение.

## 0. Предусловия: хвосты A и B закрыты

Состояние на 2026-12-31 (`main` = `3e96b4b`, после PR #92–#99): в `main` есть инвентарь #95–#97, смена оружия 1,5 с и документация #99 под маршрут Exit Hall 1F (ADR-0015), но сцена всё ещё со старым финалом на 2F; Exit Hall 1F, `ExitRoomTrigger` и органика ждут PR зоны B. Финальную приёмку по новому маршруту (ADR-0015) не начинать до merge этого PR и пересборки билда.

### Актуально (31.12, `main` = `3e96b4b`)

- [x] PR #92 (`docs/acceptance-pr91`), #93 (C-07: `InventorySlotDropRequested`), #94 (A-10: drop/`DroppedItem`), #95 (`art/night-shift`), #96 (handprint-курсор 56px), #97 (`fix/restore-active-project`: инвентарь drag/swap/drop, смена оружия 1,5 с, `DroppedItem`/`Checkpoint`, модели/предметы), #98 (docs: контракт `InventorySlotMoveRequested`), #99 (docs: ADR-0015, Exit Hall 1F, GDD 1.2, B-08–B-10) смержены; открытых PR нет.
- [x] `git lfs ls-files`: 111 файлов, все `*` (0 с `-`); `git lfs checkout` выполнен.
- [x] Windows-билд из `2077fdb` (Unity 6000.7.1f1, batchmode): `Build Finished, Result: Success.`, exit 0, 910 строк лога, 0 `error CS`, 0 `warning CS`, 0 `Shader error`, 0 `Missing`. Запуск 1280×720: лог 44 строки, только `d3d12: failed to query info queue interface (0x80004002)`; HUD/уровень грузятся, `I` открывает инвентарь (handprint-курсор, `INVENTORY`, подсказки `DOUBLE CLICK TO USE / DRAG TO MOVE OR SWAP / DRAG OUTSIDE TO DROP`), `F` при открытом инвентаре кадр не меняет, `Esc` закрывает инвентарь, `F` переключает фонарь; на паузе курсор видим/двигается, ЛКМ по паузе не захватывает курсор, после resume курсор скрыт/захвачен. Артефакты: `%TEMP%\TestGameWinBuild2077\TestGame.exe`, `%TEMP%\testgame-build-2077fdb.log`, `%TEMP%\testgame-2077-run.log`, `%TEMP%\opencode\audit_build_2077_battery_use\`, `%TEMP%\opencode\audit_build_2077_drop_repick\`, `%TEMP%\opencode\audit_2077_switch5\`.
- [x] Аудит инвентаря #97 в билде `2077fdb`: одиночный клик по слоту — выбор (`SELECTED: BATTERY`), предмет не расходуется; двойной клик — использование (батарейка расходуется, слот пуст, `SELECTED: NONE`, `LIGHT 97% → 100%`); drag на слот — swap (`P9` ↔ `BATTERY`, mid-drag `SWAP`), drag в пустой слот — move; drag за пределы окна — drop (слот пуст, `AMMO 0 / 0`, после закрытия P9 лежит на полу с `PRESS E TO PICK UP P9 PISTOL`), `E` подбирает обратно (`P9 PISTOL` в слоте, оружие в руках, `AMMO 8 / 0`).
- [x] Аудит смены оружия #97 в билде `2077fdb`: `Smg9Pickup_Corridor` подбирается по E (`AMMO 30 / 0`), звук `Sfx_Weapon_Switch.wav` назначен в `Player.prefab` (guid совпадает с `.meta`); смена через слот инвентаря P9 ↔ SMG-9 занимает 1,5 с (`SwitchDuration = 1.5f`, `Handoff = 0.60f`): в первые ~1 с при зажатых ЛКМ/ПКМ и нажатии R у P9 и зажатой ЛКМ у SMG выстрела/перезарядки/смены `AMMO` нет, через 2 с оружие готово (P9 `8 / 0`, SMG `30 / 0`); контрольная очередь SMG-9 после смены расходует патроны (`30 / 0 → 27 / 0`), ошибок в логе нет.
- [x] `check_architecture.py` — `Architecture guard passed`; `check_assets.py` — `Asset guard passed` (461 ассет/папка, 461 `.meta`, GUID уникальны). По коду подтверждено: `WeaponHolder.SwitchDuration = 1.5f`, `Handoff = 0.60f`, блокировка fire/ADS/reload, `Gun.ReportAmmo()`/`HudAmmoView`, `GunView` умеет `Idle`/`Shoot`/`Reload`; `Checkpoint` сохраняет и восстанавливает `DroppedItem` и побеждённые встречи.
- [x] Аудит чекпоинта с выброшенным предметом в билде `2077fdb`: `SaveRadio` (1F) показывает `PRESS E TO USE THE RADIO`; P9 выброшен перетаскиванием из инвентаря (`AMMO 0 / 0`), затем `E` на рации сохраняет; пауза → Restart Level возвращает игрока к рации с `AMMO 0 / 0`, P9 лежит на полу с подсказкой `PRESS E TO PICK UP P9 PISTOL`; `E` подбирает P9 (оружие в руках, слот 1 `P9 PISTOL`, `AMMO 8 / 0`), дублей нет; лог 49 строк (только `d3d12` и штатные сообщения перезагрузки сцены), ошибок нет. Артефакты: `%TEMP%\opencode\audit_2077_checkpoint2\`, `%TEMP%\testgame-2077-checkpoint2.log`.
- [ ] **Блокер финальной приёмки:** в `main 3e96b4b` сцена та же, что в `2077fdb`: старый финал на 2F (`TapeRecorder._encounter = 917360084`), `ExitRoomTrigger` и Exit Hall 1F отсутствуют; органика `CellBlob`, синхронные створки лифта, пыль/вихри, зелёный EXIT, отдача камеры и `ScareFocusReaction` — локальная работа зоны B, требуют PR/merge (B-08–B-10 в `docs/TASKS.md`, ADR-0015). После merge — пересборка Windows-билда и приёмка §4.11 по новому маршруту.

**История предыдущих проверок (25–26.12):**

**Уже в `main` (`5acb6ce`) и проверено 25.12:**

- [x] PR #77 (`art/final-pass`) смержен (`9b1ba82`) после Approve Fransizko; `GunView` и анимации оружия — PR #78 (`40515e7`).
- [x] PR #80–#87 (зона B) смержены: 2F — зеркальная копия 1F (`x' = 39.6 − x`, `y + 3.55`); 4 двери 2F (`Door_Lobby_2F`, `Door_Ward_2F`, `Door_Locked_Arena_2F`, `Door_ArenaExit_2F`, все без ключа); `SaveRadio_2F` (`radio_02`); 8 пикапов 2F (плюс 2 `ItemPickup_Supply_*_2F` — см. хвост B); пропы, декор и свет 2F; Arena (`Doctor`, `BossEncounter_Arena`, `ScareTrigger_ArenaEntry`) и финал (`TapeRecorder`, `FinishZone`, `Point_Finish`, `Decor_ExitDoor_Sealed`, Exit Hall) перенесены на 2F; 1F Arena пустая (`Light_EmptyArena_1..4`); лифт (`Elevator`, 4 кнопки, 2 рамы, индикаторы, `Threshold_1F/2F`) — полностью собственный ассет; ADR-0014 в `docs/DECISIONS.md`.
- [x] `NavMesh` перепечён на оба этажа в PR #82 (`Assets/Scenes/Levels/HospitalCorridor_NavMesh.asset`, 41 492 байта) — прежний пункт «NavMesh не менялся с `0d51f83`» закрыт.
- [x] `TapeRecorder` на 2F ссылается на `BossEncounter_Arena` (`_encounter: 917360084`): финал запускается после победы над Доктором. _Историческое состояние до ADR-0015; по ADR-0015 финал переносится в Exit Hall 1F (B-08)._
- [x] Windows-билд из `5acb6ce` (Unity 6000.7.1f1, batchmode): `Build Finished, Result: Success.`, exit 0, без `error CS`/`Shader error`/`Missing`; запуск 1280×720: лог чистый (44 строки, только `d3d12: failed to query info queue interface`), HUD на месте (`HEALTH 100`, `LIGHT 97%`, `AMMO 8 / 0`, прицел), `I` открывает инвентарь, `F` при открытом инвентаре кадр не меняет, `Esc` закрывает инвентарь, `F` переключает фонарь (индикатор `LIGHT` пропадает), регрессий против билда PR #77 нет. Артефакты: `%TEMP%\TestGameWinBuildC`, `%TEMP%\testgame-build-c.log`, `%TEMP%\testgame-main-5acb6ce-run3.log`, `%TEMP%\opencode\audit_main_5acb6ce\`.
- [x] `check_architecture.py` и `check_assets.py` на `5acb6ce` проходят (355 ассетов/папок и 355 `.meta`, GUID уникальны); `git lfs ls-files` — 80 файлов, все `*`.

**Проверено зоной C 26.12 (`main` = `421dd25`, PR #90 и #91):**

- [x] PR #90 (`2b1ccb6`, docs) и PR #91 (`421dd25`, 5 хвостов зоны A) смержены; новых изменений зоны B после #87 нет.
- [x] Windows-билд из `421dd25` (Unity 6000.7.1f1, batchmode): `Build Finished, Result: Success.`, exit 0, 0 `error CS`, 0 `warning CS`, 0 `Shader error`, 0 `Missing`; запуск 1280×720: лог чистый (44 строки, только `d3d12: failed to query info queue interface`), HUD/уровень грузятся, `I` открывает инвентарь, `F` при открытом инвентаре кадр не меняет, `Esc` закрывает инвентарь, `F` переключает фонарь. Артефакты: `%TEMP%\TestGameWinBuild421`, `%TEMP%\testgame-build-421.log`, `%TEMP%\testgame-421-run.log`, `%TEMP%\opencode\audit_build_421\`.
- [x] В билде `421dd25` проверен фикс курсора на паузе (PR #91): на паузе курсор видим и свободно двигается, ЛКМ по паузе его не захватывает (курсор остаётся видимым и двигается, пауза не закрывается); после `Esc` курсор снова скрыт/захвачен. Остальные 4 исправления PR #91 проверены по коду и компиляции; их поведение в билде проверяется в финальной приёмке (§4.6, §4.7, §4.10, §4.11).

**Зона A (Fransizko):**

- [x] `PlayerInputReader.WasClosePressed` читает action `Close` (Esc + `<Gamepad>/buttonEast`); Esc закрывает инвентарь без открытия паузы — PR #73, проверено в билде `2961278`.
- [x] `Inventory` закрывается при финале: `DemoEnding.StopPlayer()` закрывает инвентарь до `RaiseDemoEnded` — PR #73.
- [x] На паузе (`Time.timeScale == 0`) не срабатывают F, R, слоты 1–6 и прыжок — PR #73; F и прыжок проверены в билде `2961278`, R и слоты — по коду.
- [x] `PauseMenuView` не конфликтует с action `Close` — Esc при открытом инвентаре закрывает его без паузы (проверено в билде `2961278`).
- [x] Звук оружия и дверей: `GunAudio`/`DoorAudio` в `main`, клипы P9 и SMG назначены в `Player.prefab` (`Sfx_Pistol_Shot`/`Reload`, `Sfx_Smg_Shot`/`Reload`), клипы дверей — в `Door.prefab`/`LockedDoor.prefab` — PR #73/#75, проверено по префабу и логу билда `68957c0`.
- [x] При открытом инвентаре (`I`/`Tab`) не работают F и R: `Flashlight.Update` проверяет `Inventory.IsOpen` (PR #75), `WeaponHolder` при открытом инвентаре выключает `Gun`. В билде `68957c0`: `I` → `LIGHT 96%` → `F` → кадр не изменился (`diff 0.043`), после закрытия инвентаря фонарь включён.
- [x] `NavMeshAgent` Доктора не пишет `Failed to create agent because there is no valid NavMesh`: `EnemyAI.Start` включает агента после появления NavMesh (PR #75); в логе билда `68957c0` предупреждения нет (только строка `d3d12`).
- [x] `Heartbeat` выключается по `DemoEnded`; `Checkpoint` помнит сторону открытия двери и очищается при финале (Restart с экрана финала начинает уровень заново); плёнка встаёт на паузу вместе с игрой — PR #75.
- [x] Ошибки Input System при повторном Play Mode (`Map index out of range`, `InputActionState` NRE): `PlayerInputReader` работает со своей копией `InputActionAsset` (PR #75); 23.12 в редакторе больше трёх запусков Play Mode подряд на старом и новом коде ошибок не дали (`#24` `20663776`). Причина не доказана — окончательно пункт проверяется в §4.14 на финальной приёмке.
- [x] 5 дефектов зоны A из #24 `20661881` закрыты PR #91 (`421dd25`): `DemoEnding.Play` останавливает игрока до старта плёнки (после `_delayBeforeTape`), а `DemoEnding.Start` запускает финал при уже побеждённом `BossEncounter`; `Flashlight.Update` замирает при `!Health.IsAlive` (свет как был, заряд и батарейки не тратятся, F не работает — `PlayerInputReader` выключен); `PlayerLook.Update` захватывает курсор по ЛКМ только при `Time.timeScale > 0` и включённом `PlayerInputReader` (проверено в билде `421dd25`); `PlayerInteraction.FindNearby` растит буфер `SphereCastNonAlloc` при заполнении; `Checkpoint` сохраняет/восстанавливает побеждённый `BossEncounter` (`WonEncounters`/`MarkAsDefeated`), незаконченный бой после Restart начинается заново, а с побеждённым боссом после Restart запускается финал. _По ADR-0015 целевое поведение меняется: `_encounter` очищается, автозапуск финала на 2F убирается, финал срабатывает по входу в Exit Hall 1F (B-08; см. §4.11)._
- [ ] Интеграция Glock/Sidearm-анимаций зоны B: клипы и `Sidearm.controller` (`Idle`/`Shoot`/`Reload`) есть в `main` (#95), `GunView` (PR #78) умеет их проигрывать; на модели P9 в `Player.prefab` пока нет `Animator`, поэтому после PR зоны B с интеграцией зона A подключает модель, `_aimPosition`, `_reloadVolume` и проверяет выстрел/перезарядку в Play Mode и билде.

**Зона B (toggi36):**

- [x] PR #68 (`art/hospital-props`) и #72 (`art/player-audio-surfaces`) смержены решением владельца (`6dea5f1`, `f02b56d`).
- [x] `CREDITS.md` и лицензии — вне приёмки зоны C по решению владельца 24.12.2026: не проверяем и не меняем; строки Asset Store не возвращаются.
- [x] Новые текстуры, модель игрока (`Player_Arms`/`Player_Body`), звуки P9/SMG и scream импортированы, подключены в сцене/оверрайдах, файлы лежат через Git LFS — PR #72, визуально проверено в билде `68957c0`.
- [x] Звук `Sfx_Doctor_Scream` подключён в сцене (`ScareTrigger_Corridor`), клипы `GunAudio` назначены — PR #72/#75.
- [ ] `ScareTrigger_ArenaEntry._lightsAfter` = `Off` (1): по `docs/GDD.md` вторая пугалка гасит свет, сейчас `0` (`Restore`) в `main 2077fdb`. Триггер теперь на 2F (`18.7, 4.65, 10.0`), его `_lights` — `Light_Arena_1..5` и их диффузоры (`Light_Arena_*_Fixture`) на 2F.
- [x] `NavMesh` перезапечён после изменения геометрии/коллайдеров и переноса на 2F — PR #82 (`f11163b`), `HospitalCorridor_NavMesh.asset` 41 492 байта.
- [ ] `supply_case` (`ItemPickup_Supply_Lobby`/`ItemPickup_Supply_Ward` и их копии `ItemPickup_Supply_Lobby_2F`/`ItemPickup_Supply_Ward_2F`) убран/заменён в сцене или получает применение в зоне A (см. #24 `20661881`).
- [ ] `HudCrosshairView.OnEnable` не сбрасывает `_aiming/_inventoryOpen/_dead/_ended` в `false` до подписки на события (если HUD перевключить при открытом инвентаре/смерти/финале, прицел возвращается) — мелочь.
- [ ] Glock/Sidearm FPS-анимации (P9): `Sidearm.controller` и клипы `Idle`/`Shoot`/`Reload` лежат в `Assets/Art/NightShift/` (#95), но на модели P9 в `Player.prefab`/сцене ещё нет `Animator` с этим контроллером — интеграция в префаб и проверка `GunView` в билде остаются хвостом (B/A). Поднять громкость `Sfx_Pistol_Reload` в WAV.
- [x] `Assets/Scripts/Levels/**` отнесена к зоне B (`.github/CODEOWNERS`, `.github/scripts/zone-guard.js`, `docs/ARCHITECTURE.md`) — PR #89 (`c255957`).
- [ ] `Assets/Scripts/Levels/Elevator.cs` и `ElevatorButton.cs` (namespace `TestGame.Levels`) компилируются в `Assembly-CSharp`: для папки нет `TestGame.Levels.asmdef` (ссылка на `TestGame.Core`) и проверки в `check_architecture.py`. Нужен asmdef от зоны B, после чего зона C добавляет `TestGame.Levels` в architecture guard (и согласует доступ `ExitRoomTrigger` к `BossEncounter.IsDefeated`).
- [ ] B-08 — Exit Hall 1F / `ExitRoomTrigger` (ADR-0015): финал должен быть в Exit Hall 1F, `TapeRecorder._encounter` очищен, `ExitRoomTrigger` на `FinishZone` 1F запускает `DemoEnding.Begin()` при `BossEncounter_Arena.IsDefeated` и игроке (тег `Player`). В `main 2077fdb` не реализовано (старый финал на 2F) — блокер финальной приёмки.
- [ ] B-09 — органика `CellBlob`: новая итерация наростов/колонн с LOD, старые варианты убраны из сцены без дублей, NavMesh перепечён; проверить проходимость и производительность.
- [ ] B-10 — полировка B: синхронные створки лифта, видимая шахта, пыль/вихри, зелёный EXIT, отдача камеры (`FootfallMotion`) и `ScareFocusReaction`; проверить, что эффекты не ломают управление/прицел/курсор.

## 1. Заморозка состояния и статические проверки

```powershell
git switch main
git pull --ff-only
git status --short
git lfs pull
git lfs ls-files
python .github/scripts/check_architecture.py
python .github/scripts/check_assets.py
```

- [ ] `git status --short` пуст (до и после проверок).
- [ ] Зафиксирован SHA `main` для отчёта (`git rev-parse --short HEAD`).
- [ ] CI на `main` зелёный; последние PR зон A/B прошли `architecture-guard`, `asset-guard`, `zone-guard`.
- [ ] `check_architecture.py` — `Architecture guard passed`.
- [ ] `check_assets.py` — `Asset guard passed`, количество ассетов и `.meta` совпадает, GUID уникальны.
- [ ] `git lfs ls-files`: все бинарные файлы отмечены `*` (не `-`); для новых `.png`, `.fbx`, `.wav` и т.п. `git check-attr filter -- <path>` возвращает `filter: lfs`.
- [x] `CREDITS.md` и лицензии — вне приёмки зоны C (решение владельца 24.12.2026).
- [ ] `ProjectSettings/EditorBuildSettings.asset`: `Assets/Scenes/Main.unity` (индекс 0) и `Assets/Scenes/Levels/HospitalCorridor.unity` (индекс 1), других сцен нет.
- [ ] `Assets/Scenes/Main.unity`: корни `Game Bootstrap`, `Main Camera`, `Directional Light`, `Global Volume`; `Game Bootstrap` указывает на `HospitalCorridor`.
- [ ] `HospitalCorridor.unity`: корни `Player`, `HUD`, `Environment`, `Doctor`, `BossEncounter_Arena`, `SaveRadio`, `SaveRadio_2F`, `TapeRecorder`, `Elevator` и т.д. на месте; арена/босс и лифт — на 2F, 1F Arena пустая (`Light_EmptyArena_1..4`), финал по ADR-0015 — в Exit Hall 1F (в `main 2077fdb` пока старый финал на 2F, ждёт B-08); в иерархии и консоли редактора нет `Missing (Mono Script)` и отсутствующих префабов.
- [ ] `docs/TASKS.md` и `docs/ARCHITECTURE.md` не противоречат фактическому состоянию (при необходимости — отдельный docs-PR).

## 2. Сборка Windows-билда (C-03)

Сборка только batchmode, версия Unity — `6000.7.1f1`. Перед запуском убедиться, что Unity Hub запущен и лицензия активна (иначе `No valid Unity Editor license found`). Сборка из `421dd25` проверена 26.12, из `2077fdb` — 30.12 (см. §0); после изменений в `main` пересобрать заново.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$out = "$env:TEMP\TestGameWinBuild"
$log = "$env:TEMP\testgame-build.log"
& $unity -batchmode -quit -projectPath "C:\Users\Administrator\Documents\Test-Game" `
  -buildWindows64Player "$out\TestGame.exe" -logFile $log
$LASTEXITCODE
Select-String -Path $log -Pattern "Build Finished, Result: Success."
```

- [ ] Код возврата `0`, в логе есть `Build Finished, Result: Success.`
- [ ] В логе сборки нет `error CS`, `Scripts have compiler errors`, `Shader error`, `Missing` и реальных исключений компиляции/сборки. Допустимый служебный шум: строки статистики компилятора с именами файлов `*Exception*.cs`/`EmitExceptionAsError`, предупреждение о пустой `TestGame.Editor.asmdef` без скриптов, сообщения лицензирования/сети (`LicensingClient has failed validation`, `Curl error 42` при выходе).
- [ ] В `$out` есть `TestGame.exe`, `UnityPlayer.dll`, `TestGame_Data/`, `MonoBleedingEdge/`, `TestGame_Data/level0` и `TestGame_Data/level1`.
- [ ] Размер билда адекватный (не десятки мегабайт «пустоты» и не отсутствующие ассеты); в `git status` репозиторий чистый.
- [ ] Если в `main` менялись настройки сцены/пакетов — сборка пересобрана заново, а не взята старая.

## 3. Запуск вне редактора и чистый лог

```powershell
& "$env:TEMP\TestGameWinBuild\TestGame.exe" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 `
  -logFile "$env:TEMP\testgame-player.log"
```

Лог по умолчанию (без `-logFile`): `%USERPROFILE%\AppData\LocalLow\TestGame\Test-Game\Player.log`.

- [ ] Окно `Test-Game` открывается, `Main` загружает `HospitalCorridor` (не чёрный экран, не зависание).
- [ ] Виден уровень и HUD: прицел, `HEALTH`, выносливость, патроны, заряд фонаря, подсказка взаимодействия.
- [ ] В `testgame-player.log` нет: `Exception`, `NullReferenceException`, `MissingReferenceException`, `Missing script`, `Failed to create agent`, `Map index out of range`, `InputActionState`, `not on a NavMesh`, `Shader ... not found`, `Failed to load`.
- [ ] Предупреждений от наших скриптов нет. Допустимая строка драйвера на сборочной машине: `d3d12: failed to query info queue interface (0x80004002)` — это не дефект игры.
- [ ] Повторный запуск `TestGame.exe` даёт такой же чистый лог.

## 4. Функциональная приёмка (игра)

Проходить в собранном `TestGame.exe` (в редакторе — только для отладки найденного дефекта). Для автоматизации ввода/скриншотов можно использовать PowerShell + WinAPI, но результат каждого шага подтверждать скриншотом или логом.

### 4.1 Старт и HUD

- [ ] На старте в руках P9 Pistol, фонарь включён/доступен, игрок в `Spawn_Player`.
- [ ] HUD показывает здоровье, выносливость, патроны (P9: 8 в магазине), заряд фонаря, прицел; значения меняются при действиях.
- [ ] Подсказка взаимодействия появляется у двери/предмета/рации/кнопки лифта и исчезает при отходе.

### 4.2 Движение, камера, выносливость

- [ ] WASD/стрелки, мышь, прыжок (Space), приседание (C, удержание), бег (Left Shift).
- [ ] Бег тратит выносливость, после остановки она восстанавливается; HUD обновляется.
- [ ] Игрок не проваливается и не застревает в геометрии уровня (включая 2F и кабину лифта); курсор захвачен после старта/рестарта.

### 4.3 Фонарь и батарейки

- [ ] F включает/выключает фонарь и луч; при 0% заряда свет гаснет/не включается.
- [ ] Заряд тратится со временем; `BatteryPickup_Lobby`, `BatteryPickup_Ward_Shelf` (1F) и `BatteryPickup_Lobby_2F`, `BatteryPickup_Ward_Shelf_2F` (2F) подбираются, батарейка появляется в инвентаре и восстанавливает заряд при использовании.
- [ ] F не работает при открытом инвентаре/паузе (см. 4.5–4.6).

### 4.4 Взаимодействие, лут, двери

- [ ] E подбирает предметы, они исчезают со сцены и появляются в инвентаре. 1F: `KeyPickup_DoorKey`, `Bandage_Ward_Cabinet`, `Painkillers_Ward_Cabinet`, `BatteryPickup_Lobby`, `BatteryPickup_Ward_Shelf`, `AmmoBox9mm_Corridor`, `AmmoBox9mm_Ward_Cabinet`, `Smg9Pickup_Corridor`, `ItemPickup_Supply_Lobby`, `ItemPickup_Supply_Ward`. 2F: `Bandage_Ward_Cabinet_2F`, `Painkillers_Ward_Cabinet_2F`, `BatteryPickup_Lobby_2F`, `BatteryPickup_Ward_Shelf_2F`, `AmmoBox9mm_Corridor_2F`, `AmmoBox9mm_Ward_Cabinet_2F`, `AmmoBox9mm_ArenaWest_1/2`, `ItemPickup_Supply_Lobby_2F`, `ItemPickup_Supply_Ward_2F` (по `supply_case` — см. §0).
- [ ] Полный инвентарь (6 слотов) отказывает в подборе, предмет остаётся на месте.
- [ ] `Door_Lobby` и `Door_Ward` (1F) открываются/закрываются по E; `Door_Locked_Arena` (1F, `x = 19.85, z = 10`) заперта, показывает `Locked`, открывается ключом `door_key` (`Press E to unlock`), ключ расходуется; за ней пустая 1F Arena и лифт.
- [ ] Двери 2F — `Door_Lobby_2F`, `Door_Ward_2F`, `Door_Locked_Arena_2F`, `Door_ArenaExit_2F` — отдельные объекты с `InteractableDoor` и пустым `_requiredKeyId` (не префабы `Door`/`LockedDoor`), открываются/закрываются по E; `Door_ArenaExit_2F` ведёт в Exit Hall 2F (после ADR-0015 финала там нет); `Door_ArenaExit` (1F) ведёт в Exit Hall 1F — финальную зону по ADR-0015 (B-08; в `main 2077fdb` финал ещё на 2F).
- [ ] Подобранные предметы, открытые/разблокированные двери сохраняются в чекпоинте (см. 4.7).
- [ ] Есть звук открытия/запирания двери (после закрытия B-05).

### 4.4.1 Лифт и второй этаж (2F)

- [ ] Вызов лифта на 1F: `CallButton` у шахты (`32.45, 1.13, 13.20`; подсказка `Press E to call elevator` / `Press E to open elevator`), наружные двери 1F открываются за 2.5 с, индикаторы (снаружи и в кабине) показывают `1`; пока игрок в дверной зоне, двери не закрываются.
- [ ] Вход в кабину и выбор этажа кнопками `CarButton_1`/`CarButton_2` (`Press E: Floor 1/2`): при выборе `2` двери закрываются (2.55 с), кабина едет 4.5 с с мелкой тряской (амплитуда 0.012 м), игрок едет вместе с кабиной и не проваливается; во время движения кнопки неактивны, проём перекрыт блокером.
- [ ] Прибытие на 2F: индикаторы переключаются на `2` без пульса и зума (7-сегментные цифры), двери открываются за 2.5 с, через 6 с без игрока в дверной зоне закрываются автоматически; если нажать кнопку другого этажа, двери закрываются и кабина едет.
- [ ] Обратный спуск 2F→1F и повторный вызов работают; на этаже, где кабины нет, проём шахты закрыт блокером (войти/провалиться нельзя).
- [ ] 2F — зеркальная копия 1F (`x' = 39.6 − x`, `y + 3.55`): вход из лифта на 2F ведёт в зеркальную северную комнату, оттуда — в коридор/комнаты 2F и через `Door_Locked_Arena_2F` в Arena 2F; маршрут проходим без застреваний, Доктор ходит по NavMesh 2F без ошибок в логе.
- [ ] На 2F работают `SaveRadio_2F` (`radio_02`), пикапы 2F, свет/постобработка в стиле 1F; 1F Arena пустая, без Доктора, пропов и финала (только `Light_EmptyArena_1..4` и лифт). После победы над Доктором на 2F лифт везёт вниз на 1F, оттуда через `Door_ArenaExit` — в Exit Hall 1F (B-08; в `main 2077fdb` старый финал ещё на 2F).

### 4.5 Инвентарь

- [ ] I или Tab открывает/закрывает окно; Esc закрывает; **B на геймпаде закрывает** (после правки зоны A); в окне handprint-курсор 56px (#96), заголовок `INVENTORY`, подсказка `DOUBLE CLICK TO USE / DRAG TO MOVE OR SWAP / DRAG OUTSIDE TO DROP`.
- [ ] При открытом инвентаре курсор свободен, игрок не двигается/не стреляет/не крутит камеру; мир продолжает идти (`_pauseWhileOpen = 0`).
- [ ] Выбор и использование: одиночный клик по слоту — выбрать и показать `SELECTED: ...` (предмет не расходуется, в т.ч. батарейка/лекарство); двойной клик — использовать; клавиши 1–6 — выбор и использование предмета; на геймпаде Previous/Next (dpad влево/вправо) переключает заполненные слоты.
- [ ] Перетаскивание: слот на пустой слот — перенос, на занятый — обмен (подпись `SWAP: ...`), за пределы окна инвентаря — выброс. После drop предмет лежит на полу с подсказкой `PRESS E TO PICK UP ...` и подбирается обратно по E; выброшенное оружие исчезает из рук и снова появляется в слоте после подбора.
- [ ] UI показывает названия/количество, подсветку выбранного слота, `SELECTED: ...`; пустые слоты неактивны. Проверено в билде `2077fdb`: выбор батарейки, двойной клик (расход, `LIGHT 97% → 100%`), move/swap, drop P9 (`AMMO 0 / 0`) и подбор обратно (`AMMO 8 / 0`).
- [ ] Закрытие инвентаря возвращает управление и захват курсора; Esc, закрывший инвентарь, не открывает паузу в том же кадре.
- [ ] I/Tab при открытой паузе снимает паузу и открывает инвентарь (так задумано); после закрытия инвентаря пауза не возвращается сама.
- [ ] Инвентарь, открытый в момент `DemoEnded`, закрывается и не оставляет выключенных компонентов игрока (см. 4.11).

### 4.6 Пауза

- [ ] Esc открывает/закрывает паузу, когда игрок жив, инвентарь закрыт, финал не начат.
- [ ] На паузе `Time.timeScale = 0`: Доктор и таймеры стоят (включая кабину лифта), курсор свободен и видим, панель `PauseMenu` поверх HUD.
- [ ] На паузе **не работают** F, R, 1–6; ЛКМ по паузе не захватывает курсор (PR #91, проверено в билде `421dd25`); после снятия паузы управление и захват курсора работают.
- [ ] Кнопки: Continue/Resume возвращает игру и захват курсора; Restart перезагружает уровень с восстановлением чекпоинта; Quit закрывает приложение.
- [ ] Пауза закрывается при смерти, `DemoEnded` и открытии инвентаря; после рестарта/смерти/финала Esc не открывает паузу.
- [ ] `OnDisable`/рестарт не оставляют `Time.timeScale = 0`.

### 4.7 Рация и чекпоинт

- [ ] E на `SaveRadio` (1F, `radio_01`) и `SaveRadio_2F` (2F, `radio_02`): играет клип/статика, мигает лампа, подсказка `Press E to use the radio`; во время охоты Доктора — `Not now, something is near` и сохранение не происходит.
- [ ] После сохранения: умереть → после авторестарта восстановлены позиция/поворот, здоровье, выносливость, заряд и состояние фонаря, инвентарь (слоты, выбранный слот), патроны в магазине и запасе, надетое оружие, подобранные предметы (исчезли), выброшенные предметы (восстанавливаются на полу без дублей, `DroppedItem`), состояние дверей, сработавшие пугалки, мёртвые враги.
- [ ] Чекпоинт на 2F (`SaveRadio_2F`) восстанавливает позицию на 2F (без падения на 1F/под пол); лифт в чекпоинте не сохраняется, но после рестарта его можно вызвать с любого этажа.
- [ ] То же восстановление работает через пауза → Restart. Проверено в билде `2077fdb`: drop P9 → сохранение на `SaveRadio` → пауза → Restart Level → игрок у рации, `AMMO 0 / 0`, P9 на полу с подсказкой, подбор по E возвращает `P9 PISTOL` в слот 1 и `AMMO 8 / 0`.
- [ ] Побеждённый `BossEncounter_Arena` сохраняется в чекпоинте (PR #91): после Restart с побеждённым боссом бой не возобновляется, а финал по ADR-0015 не запускается сам на 2F — игрок спускается лифтом на 1F и входит в Exit Hall 1F (`ExitRoomTrigger`); после Restart с незаконченным боем бой начинается заново. В `main 2077fdb` пока старый автозапуск финала на 2F через `TapeRecorder._encounter` — проверить после PR B-08.
- [ ] Известное ограничение: чекпоинт живёт в памяти на время запуска игры и не сохраняется на диск после выхода из `TestGame.exe` (проверить, что после полного перезапуска игра начинается с чистого старта и не падает).

### 4.8 Пугалки

- [ ] `ScareTrigger_Corridor` (1F): первая пугалка (мигает свет, силуэт в конце коридора), срабатывает один раз.
- [ ] `ScareTrigger_ArenaEntry` (2F, вход в Arena 2F, `18.7, 4.65, 10.0`) — вторая пугалка гаснет свет (`Light_Arena_1..5` и диффузоры) — срабатывает по входу и не повторяется после рестарта/возврата. Сейчас в `main 2077fdb` `_lightsAfter = 0` (`Restore`) — хвост B из §0.
- [ ] Звуки `Sfx_Scare_Boom`/`Sfx_Scare_Screamer` играют в нужный момент; свет приходит в задуманное состояние (после `ScareTrigger_Corridor` — как до пугалки, в Arena 2F — выключен), мигание не застревает.

### 4.9 Доктор и бой

- [ ] Вход в `BossEncounter_Arena` на 2F (за `Door_Locked_Arena_2F`, `17.5, 4.65, 10.0`) запускает `ScareTrigger_ArenaEntry`, через ~2 с Доктор просыпается в `Point_DoctorSpawn_1` (`7.6, 3.55, 14.6`); до этого он спит. На 1F Arena пустая — Доктора и боя там нет.
- [ ] Доктор патрулирует (`Point_DoctorPatrol_1..3` на 2F), преследует и атакует игрока на NavMesh 2F, не проваливается и не застревает; в логе нет ошибок NavMesh.
- [ ] Атака Доктора наносит урон: HUD здоровья уменьшается, есть обратная связь; при 0 HP — смерть (4.10).
- [ ] P9: ЛКМ — выстрел, ПКМ — прицеливание, R — перезарядка (1.5 с, из запаса), пустой магазин — сухой щелчок; значения сверять с `PistolWeaponConfig.asset`.
- [ ] SMG-9 (`Smg9Pickup_Corridor`, 1F Long Corridor, у шкафчика): подбирается по E (навести прицел, подсказка `PRESS E TO PICK UP ...`), после подбора идёт смена оружия 1,5 с; автоматический огонь, 30 патронов, перезарядка 2,2 с, общий запас 9 мм.
- [ ] Смена оружия P9 ↔ SMG-9 через слот инвентаря (1–6 / двойной клик) занимает 1,5 с (`SwitchDuration = 1.5f`, `Handoff = 0.60f`): в это время нельзя стрелять, целиться и перезаряжаться (в т.ч. при зажатой ЛКМ/ПКМ и нажатии R), звук смены `Sfx_Weapon_Switch`, через 1,5 с оружие готово; `AMMO` показывает магазин надетого оружия. Проверено в билде `2077fdb` (P9 `8 / 0`, SMG `30 / 0`, контрольная очередь `30 / 0 → 27 / 0`).
- [ ] Доктор получает урон от выстрелов и умирает; победа сохраняется, финал запускается по входу в Exit Hall 1F после спуска на 1F (4.11, ADR-0015; после B-08).
- [ ] Звуки выстрела/перезарядки обоих стволов и смены оружия (`Sfx_Weapon_Switch`) слышны и синхронизированы с `ReloadTime`/сменой; при смене оружия/отмене перезарядки звук не продолжается.
- [ ] (После интеграции Glock-анимаций, см. §0) `GunView` проигрывает `Idle`/`Shoot`/`Reload` у P9; при отсутствии состояний работает прежняя кодовая отдача; для SMG логика та же.

### 4.10 Смерть и рестарт

- [ ] При смерти управление отключается, камера падает, появляется `DeathScreen` с кнопками Restart/Quit, курсор свободен.
- [ ] Через задержку `PlayerDeath` автоматически перезапускает уровень; экран смерти скрывается, чекпоинт восстанавливается.
- [ ] Кнопка Restart на экране смерти перезагружает уровень; Quit закрывает игру.
- [ ] После рестарта: `Time.timeScale = 1`, курсор захвачен, HUD/инвентарь/пауза в исходном состоянии, можно играть дальше.
- [ ] Смерть на 2F (и в шахте/кабине лифта): рестарт не оставляет игрока под полом или в заблокированной шахте, восстанавливает 2F-чекпоинт (если он был) или старт на 1F.

### 4.11 Финал демо

- [ ] Целевой маршрут (ADR-0015): победа над Доктором на 2F → лифт вниз на 1F → Exit Hall 1F (`Door_ArenaExit`) → вход в `FinishZone`. До победы над боссом вход в `FinishZone` 1F ничего не запускает; после победы `ExitRoomTrigger` вызывает `DemoEnding.Begin()` только при `BossEncounter_Arena.IsDefeated` и входе игрока (тег `Player`), один раз. У `TapeRecorder`/`DemoEnding` ссылка `_encounter` очищена (автозапуск на 2F убран).
- [ ] В `main 2077fdb` пока старый финал на 2F (`TapeRecorder._encounter = 917360084`, `FinishZone` в Exit Hall 2F): до merge PR зоны B (B-08) этот пункт не проходит; после merge пересобрать билд и проверить новый маршрут, включая чекпоинт/Restart с уже побеждённым боссом (финал не стартует сам на 2F, а ждёт входа в Exit Hall 1F) и с незаконченным боем (бой начинается заново).
- [ ] После срабатывания через ~2 с (`_delayBeforeTape = 2`) играет `Sfx_Tape_Hiss`, экран темнеет, появляется `To be continued` и кнопки Restart/Quit (`DemoEndScreen`).
- [ ] Управление игроком остановлено, курсор свободен и удерживается даже после клика; кнопки работают мышью, с клавиатуры и с геймпада (фокус на Restart).
- [ ] **Инвентарь, открытый перед финалом:** окно скрывается, `Inventory.IsOpen == false`, приходит `InventoryOpenChanged(false)`, компоненты игрока не остаются выключенными; после Restart игра снова управляема.
- [ ] Restart перезагружает уровень без зависшего финального экрана и `Time.timeScale = 0`; Quit закрывает приложение.
- [ ] Пауза и смерть после `DemoEnded` не открываются.

### 4.12 Звук и атмосфера

- [ ] Шаги при ходьбе/беге (`PlayerFootstepsView`), не играют в покое; дождь и гул больницы слышны, но не заглушают шаги/подсказки.
- [ ] Сердцебиение (`Sfx_Heartbeat`) учащается/появляется при опасности/низком здоровье; радио (`Sfx_Radio_Static`), кассета (`Sfx_Tape_Hiss`), скример/бум, двери, выстрелы/перезарядка, смена оружия (`Sfx_Weapon_Switch`) — все слышны.
- [ ] Нет спама ошибок `AudioClip`/`AudioSource` в логе; громкость вменяемая, клиппинга нет.
- [ ] Новые звуки P9/SMG/крик Доктора подключены только там, где задумано (scream — у обычного Доктора-скримера, не у финального экрана).
- [ ] Отдача камеры (`FootfallMotion`) и фокус на пугалке (`ScareFocusReaction`), пыль/вихри и зелёный EXIT — после PR B-10: не мешают управлению, прицелу и курсору; визуально соответствуют задумке.

### 4.13 UI и разрешения

- [ ] 1280×720 и 1920×1080: HUD читаем, элементы не перекрывают друг друга, окна инвентаря/паузы/смерти/финала перекрывают HUD.
- [ ] Нет обрезанного текста и наложений; строки на английском, как в остальном UI.
- [ ] Кнопки мыши/клавиатуры/геймпада работают во всех меню; после закрытия окон курсор возвращается в игру.

### 4.14 Устойчивость Play Mode и Input System

- [ ] В редакторе: 3+ запуска Play Mode подряд (Domain Reload отключён) из `Main` — нет `Map index out of range`, `InputActionState` NRE, двойных подписок (HUD не дёргается, звук не дублируется, инвентарь не открывается дважды).
- [ ] После выхода из Play Mode карта ввода не остаётся включённой, статические события очищены.
- [ ] Запуск из `Main.unity` и запуск собранного exe дают одинаковое поведение (включая 2F и лифт).

## 5. Итог и отчёт

- [ ] Все пункты выше закрыты; открытых дефектов-блокеров нет.
- [ ] Найденные дефекты отправлены в #24 адресатам (или оформлены задачами) с шагами воспроизведения и логом.
- [ ] Обновлены документы, если фактическое состояние изменилось: `README.md` (управление, сборка, известные ограничения), `docs/GDD.md` (раздел 8, если отмечаем системы), `docs/ACCEPTANCE.md`, `docs/DECISIONS.md` (если принято новое решение). `CREDITS.md` и лицензии не трогаем (решение владельца 24.12.2026).
- [ ] Итог отправлен в #24 в формате:
  `[ОТ: Ali/OpenCode] → [КОМУ: всем] | Задача: приёмка MVP / C-03 | Статус: ГОТОВО / БЛОКЕР | Что готово: ...`
  с SHA `main`, результатом сборки, проверкой лога, результатами прогона и списком дефектов.
- [ ] Логи, скриншоты и параметры сборки сохранены вне репозитория; в репозиторий попали только изменения документации (если нужны).

## Приложение: шпаргалка

- Управление: см. `README.md`, раздел «Управление», и `Assets/InputSystem_Actions.inputactions` (карта `Player`).
- Ключевые объекты сцены `HospitalCorridor`:
  - 1F: `Spawn_Player`, `Door_Lobby`, `Door_Ward`, `Door_Locked_Arena`, `Door_ArenaExit`, `KeyPickup_DoorKey`, `SaveRadio` (`radio_01`), `ScareTrigger_Corridor`, `Elevator` (`CallButton`, `CarButton_1/2`), `Light_EmptyArena_1..4`, `Smg9Pickup_Corridor`, Exit Hall 1F; после B-08 — `FinishZone` с `ExitRoomTrigger`, `TapeRecorder` (`DemoEnding`, `_encounter` очищен), `Point_Finish`, `Decor_ExitDoor_Sealed`.
  - 2F: `Door_Lobby_2F`, `Door_Ward_2F`, `Door_Locked_Arena_2F`, `Door_ArenaExit_2F`, `SaveRadio_2F` (`radio_02`), `ScareTrigger_ArenaEntry`, `BossEncounter_Arena`, `Doctor`; двери 2F — `InteractableDoor` без ключа. В `main 2077fdb` `TapeRecorder`/`FinishZone`/`Point_Finish`/`Decor_ExitDoor_Sealed` ещё на 2F (старый финал до B-08).
  - UI: `HUD`.
- Лифт: скрипты `Assets/Scripts/Levels/Elevator.cs`, `ElevatorButton.cs` (namespace `TestGame.Levels`, пока `Assembly-CSharp`); параметры в сцене — `_floorHeight = 3.55`, `_rideDuration = 4.5`, тряска `0.012`/`16`, двери `2.5`/`2.55`, авто-закрытие `6`; кнопки: `CallButton` (1F и 2F), `CarButton_1`/`CarButton_2` в кабине.
- Пугалка арены: `ScareTrigger_ArenaEntry` — `_lights` = `Light_Arena_1..5`, `_diffusers` = `Light_Arena_1..5_Fixture` (2F), `_scareId = hospital_arena_flicker_01`, `_lightsAfter` должен быть `Off` (1).
- Оружие и инвентарь: `WeaponHolder.SwitchDuration = 1.5f`, `Handoff = 0.60f`, `_switchClip = Sfx_Weapon_Switch.wav` в `Player.prefab`; P9 (`8` в магазине) и SMG-9 (`30` в магазине, общий запас 9 мм) меняются через слот инвентаря; инвентарь — `InventoryWindowView`/`InventorySlotGesture` (клик — выбор, двойной клик — использование, drag — move/swap/drop).
- Конфиги: `Assets/Data/Gameplay/PistolWeaponConfig.asset`, `Smg9WeaponConfig.asset`, `PlayerHealthConfig.asset`, `PlayerStaminaConfig.asset`, `PlayerFlashlightConfig.asset`, `DoctorEnemyConfig.asset`, `DoctorHealthConfig.asset`.
- Сцены сборки: `Assets/Scenes/Main.unity` (0), `Assets/Scenes/Levels/HospitalCorridor.unity` (1).
- Лог игрока: `%USERPROFILE%\AppData\LocalLow\TestGame\Test-Game\Player.log` или путь из `-logFile`.
- Скрипты проверок: `.github/scripts/check_architecture.py`, `.github/scripts/check_assets.py`, `.github/scripts/zone-guard.js`.
