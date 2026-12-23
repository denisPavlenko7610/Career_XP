# Career XP — Development Backlog

**Версия 2.1 · Classic → Programmer → Life → Ages**  
**518 задач · 56 эпиков · 4 этапа**\
Дата: 16.12.2026 · Статус всех задач по умолчанию: TODO (`[ ]`).

также иконки можно брать отсюда https://www.flaticon.com/packs и нужно где-то указать лицензию под них по идее.
https://www.dicebear.com/styles/lorelei/?utm_source=chatgpt.com - пробуй это для генерации разных изображений персонажей если понадобится и если лицензия позволяет.

Источник требований: [Career_XP_GDD.md](Career_XP_GDD.md), §1–24. Этот файл заменяет DOCX. Все ID версии 2.0 сохранены; расширены критерии найма и старта эпохи, добавлены новые задачи. A/B не расширяются историческими системами. Порядок внутри каждого эпика — сверху вниз, если независимость явно не следует из задачи. Новые ID добавлены без перенумерации старых; задачи перед gate выполняются до него, даже если их номер выше.

| Этап | Задач | Цель | Приоритет |
| --- | ---: | --- | --- |
| A / Classic | 130 | Функциональный аналог референса, сначала завершить A4 | P0 |
| B / Programmer | 88 | Полноценный IT-симулятор | P1 |
| C / Life | 66 | Общая модель профессий, новая жизнь и социальная экономика | P2 |
| D / Ages | 234 | 12 эпох, технологические рубежи, мир, новости и хроника | P3 |

## Кому какая задача

Метка стоит в каждой открытой задаче. Поиск: `- [ ] ` и метка, например `` - [ ] `Junie Lite / Luna` ``.

| Метка | Кому | Что подходит |
|---|---|---|
| `Junie Lite / Luna` | JetBrains Junie, бесплатная модель Lite | Готовая таска: названы файлы, точные шаги, что не трогать и консольная проверка. Без решений и работы в Unity Editor, до 5 файлов |
| `Sonnet / Sol` | Средняя модель | Функция по существующему образцу в нескольких файлах, с тестами; контент с понятными критериями |
| `Opus / Astra` | Сильная модель | Архитектура, сохранения и миграции, симуляция и экономика, баланс, крупный рефакторинг, визуальный дизайн, gate |
| `Владелец` | Человек | Только то, что агенту нельзя: деньги, аккаунты и секреты, финальная кнопка публикации, приглашение живых тестеров |

В метке сначала модель Claude или Junie, затем аналог GPT: задачу может взять любая из двух. Аналоги выбраны по списку моделей Codex на 23.12.2026: Astra — самая
сильная, Sol — основная для кода, Luna — для простых задач. GPT Terra (картинки и управление компьютером) подходит для задач `Sonnet / Sol`, где главное — проверка экранов.

- Бери первую открытую незаблокированную задачу со своей меткой. Метка не отменяет порядок этапов, зависимости и gate.
- Junie Lite берёт только `Junie Lite / Luna`. Sonnet берёт `Sonnet / Sol`, при их отсутствии `Junie Lite / Luna`. Opus берёт `Opus / Astra` и всё, что застряло.
- Junie Lite работает по карточке буквально. Нет файла, шага или проверки — карточка не для неё, метка `Sonnet / Sol`.
- Если для приёмки нужен Unity, а запустить его нельзя, Junie Lite оставляет `[ ]`, ставит метку `Sonnet / Sol` и дописывает «Правка сделана, осталось: …».
- Sonnet и Opus выделяют из своих задач готовые карточки для Junie Lite: одна карточка — одна механическая правка.
- Решения по продукту, дизайну, коду, документам и удалению неиспользуемых файлов из Git принимает Opus и пишет строкой «Решение:». Владельца не ждём.
- Проверку без живых тестеров или устройства так и называть. Выдавать её за отзыв людей или запуск на телефоне нельзя.
- Если Junie Lite или Sonnet дважды не прошли проверку, вышли за названные файлы или должны выбрать решение, работа останавливается: вернуть свои правки,
  повысить метку на уровень и записать причину в карточке.
- Новая задача сразу получает метку. Сомневаешься между двумя — ставь более сильную. Смешанную задачу дели: решение — `Opus / Astra`, повторяющаяся часть — `Junie Lite / Luna`.

### Очередь текущего этапа A

Статус и приёмка — в карточках. Этапы B, C и D закрыты gate, их метки нужны для планирования.

| Метка | Задачи |
|---|---|
| `Junie Lite / Luna` | X01, X02, JL-001–JL-124 |
| `Sonnet / Sol` | X03, A01.07, A16.02, A16.03, A16.04, A16.05, A16.06, A16.07, UI-A01.03, UI-A04.06, UI-A07.02, UI-A07.03, UI-A07.04, UI-A07.05, UI-A07.06, UI-A08.01, UI-A08.02, UI-A08.03, UI-A08.04, UI-A08.05, UI-A09.01, UI-A09.02, UI-A09.03, UI-A09.04, UI-A09.05, UI-A09.06, UI-A10.04, UI-A10.05, UI-A10.06, UI-A11.01, UI-A11.02, UI-A11.03, UI-A11.04, UI-A11.05, UI-A11.06, X05, X06 |
| `Opus / Astra` | X04, A15.04, A15.06, A15.07, A16.08, UI-R01, UI-R03, UI-R04, UI-R05, UI-R06, UI-A10.01, UI-A10.02, UI-A10.03, UI-A11.07, X08, X09, X10 |

### Задачи по аудиту 23.12.2026

- [x] `Junie Lite / Luna` **X01 — Убрать неиспользуемые строки**
  - Файл: `Assets/_Project/Localization/UIStrings.csv`. Больше ничего не менять.
  - Шаг 1. Для каждого ключа выполнить `git grep -n "КЛЮЧ" -- Assets/_Project`: `profile.rank.novice`, `finance.property.action.confirm`,
    `finance.property.action.cancel`, `finance.business.action.confirm`, `finance.business.action.cancel`, `learning.education.cost`,
    `learning.education.duration`, `learning.education.reward`.
  - Шаг 2. Если ключ найден только в `UIStrings.csv`, удалить его строку целиком. Если найден ещё где-то, оставить и назвать в ответе.
  - Проверка: повторить поиск — удалённых ключей нет; `git diff --stat` показывает один файл, до 8 удалённых строк и ни одной добавленной.
  - **Приёмка:** в Unity проходят EditMode `LocalizationCoverageTests`, `CsvLocalizationProviderTests` и PlayMode `SessionShellSceneTests`.

- [ ] `Junie Lite / Luna` **X02 — Удалить старые иллюстрации**
  - Файлы: `Assets/_Project/Art/Illustrations/banner-*.jpg` и `education-*.jpg` (14 штук) с их `.meta`; строки про них в `Docs/ASSET_REGISTRY.md`.
    `scrim-bottom.png`, `scrim-left.png` и саму папку не трогать.
  - Шаг 1. Unity закрыт. Если открыт — остановиться и сообщить.
  - Шаг 2. Для каждого файла взять `guid` из `.meta` и выполнить `git grep -n "GUID" -- Assets ProjectSettings` и `git grep -n "ИМЯ_ФАЙЛА" -- Assets`.
  - Шаг 3. Нет ссылок, кроме собственного `.meta`, — удалить файл и `.meta` командой `git rm`. Есть ссылка — оставить и назвать в ответе.
  - **Решение (23.12.2026):** удаление разрешено, файлы есть в истории Git. Удалять только отслеживаемые файлы.
  - **Приёмка:** `git status` показывает только эти файлы и `ASSET_REGISTRY.md`; проект в Unity компилируется, картинки меню и карточек на месте.

- [ ] `Sonnet / Sol` **X03 — Разделить SessionShellSceneTests**
  - Файл `Tests/PlayMode/SessionShellSceneTests.cs` — 3088 строк. Разнести по классам вкладок, общую подготовку вынести в один вспомогательный класс.
  - **Приёмка:** число и имена тестов не изменились, все проходят, ни один файл не длиннее 800 строк.

- [ ] `Opus / Astra` **X04 — Разгрузить оболочку сессии**
  - `SessionShellView` (1495 строк), `SessionShellScreen` (1097) и `RoomView` (1102) совмещают навигацию, команды и отрисовку. Выделить обработку команд
    и комнату с городом без смены поведения и без `partial`.
  - **Приёмка:** каждый из трёх файлов короче 700 строк; EditMode и PlayMode проходят без правок ожиданий.

### Таски для Junie Lite (23.12.2026)

Находки проверены поиском по коду и данным: метод не вызывается ни в одном тесте, отказ не проверен, перевод пуст. Брать сверху вниз, по одной.

#### Порядок для тасок «Тесты»

1. Открой файл из «Код», найди метод и прочитай условие. Код игры не меняй.
2. Открой файл из «Тесты» в `Assets/_Project/Tests/EditMode`. Если его нет, создай; `using`, `namespace CareerXP.Tests` и вид класса возьми из `ContentIdTests.cs`.
3. На каждый отказ из таски напиши проверку `Assert.Throws<Исключение>(() => ...)`: один аргумент нарушает условие, остальные правильные.
   Значения и вспомогательные методы бери из соседних тестов. Если отказ уже проверен или до условия нельзя дойти, пропусти его и назови в ответе.
4. Метод без теста: вызови с обычными данными и на границе. Ожидаемый результат выведи из правил и кода. Похоже на ошибку в коде — остановись и опиши её.
5. Имена тестов и сообщения на английском, табы, явные типы, без комментариев.
6. Проверка: `unity command asset refresh --wait --project-path .`, затем `unity command test run --mode editor --filter ИМЯ_КЛАССА_ТЕСТОВ --project-path .`.
   Все тесты класса проходят, в `git status` из кода изменён только файл тестов. Новый `.meta` создаёт Unity, руками его не писать.
   Unity закрыт — действуй по общему правилу про недоступный Unity.

#### Список

- [x] `Junie Lite / Luna` **JL-001 — Тесты `BusinessMonthlyPeriodProcessor`.**
  Код: `Assets/_Project/Runtime/Gameplay/Business/BusinessMonthlyPeriodProcessor.cs`. Тесты: `BusinessMonthlyPeriodProcessorTests.cs` (создать).
  Отказы: `TryProcess(calendar, monthCloseMinute, businesses, catalog, wallet, report)`: `wallet == null` → `ArgumentNullException`.
- [x] `Junie Lite / Luna` **JL-002 — Тесты `BusinessMonthlyReport`.**
  Код: `Assets/_Project/Runtime/Gameplay/Business/BusinessMonthlyReport.cs`. Тесты: `BusinessMonthlyReportTests.cs`.
  Отказы: конструктор `BusinessMonthlyReport(monthStartMinute, monthCloseMinute, businessCount, grossIncomeMinor, operatingExpensesMinor)`: `monthStartMinute < 0` → `ArgumentOutOfRangeException`; `monthCloseMinute <= monthStartMinute` → `ArgumentOutOfRangeException`; `businessCount < 0` → `ArgumentOutOfRangeException`; `grossIncomeMinor < 0` → `ArgumentOutOfRangeException`; `operatingExpensesMinor < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-003 — Тесты `BusinessState`.**
  Код: `Assets/_Project/Runtime/Gameplay/Business/BusinessState.cs`. Тесты: `BusinessStateTests.cs` (создать).
  Отказы: `TryUpgrade(ContentId businessId, int maxLevel)`: `maxLevel <= 0` → `ArgumentOutOfRangeException`.
  Ни один тест не вызывает: `TryUpgrade(ContentId businessId, int maxLevel)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-004 — Тесты `CorporationRequirements`.**
  Код: `Assets/_Project/Runtime/Gameplay/Business/CorporationRequirements.cs`. Тесты: `CorporationRequirementsTests.cs` (создать).
  Отказы: конструктор `CorporationRequirements(int minimumBusinessCount, long minimumCapitalMinor)`: `minimumBusinessCount <= 0` → `ArgumentOutOfRangeException`; `minimumCapitalMinor <= 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-005 — Тесты `CorporationSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Business/CorporationSnapshot.cs`. Тесты: `CorporationSnapshotTests.cs` (создать).
  Отказы: конструктор `CorporationSnapshot(bool isCreated, long createdAtMinute)`: `isCreated && createdAtMinute < 0` → `ArgumentOutOfRangeException`; `!isCreated && createdAtMinute != -1` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-006 — Тесты `CorporationState`.**
  Код: `Assets/_Project/Runtime/Gameplay/Business/CorporationState.cs`. Тесты: `CorporationStateTests.cs` (создать).
  Отказы: `TryCreate(long minute)`: `minute < 0` → `ArgumentOutOfRangeException`.
  Ни один тест не вызывает: `TryCreate(long minute)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-007 — Тесты `CareerProgression`, часть 1.**
  Код: `Assets/_Project/Runtime/Gameplay/Careers/CareerProgression.cs`. Тесты: `CareerProgressionTests.cs` (создать).
  Отказы: `RecordCourseCompletion(ContentId courseId)`: `!courseId.IsValid` → `ArgumentException` ("courseId must be valid"). `RecordTournamentWin()`: `TournamentWins == int.MaxValue` → `InvalidOperationException` ("Tournament wins cannot exceed Int32.MaxValue"). `RecordTournamentWin(ContentId tournamentId, long minute)`: `!tournamentId.IsValid` → `ArgumentException` ("tournamentId must be valid"); `minute < 0` → `ArgumentOutOfRangeException`. `RecordTournamentWin(ContentId tournamentId, long minute, Guid operationId)`: `operationId == Guid.Empty` → `ArgumentException` ("operationId must not be empty"); `_tournamentRewardOperationIds.Contains(operationKey)` → `InvalidOperationException` ("The tournament operation has already been awarded").
- [ ] `Junie Lite / Luna` **JL-008 — Тесты `CareerProgression`, часть 2.**
  Код: `Assets/_Project/Runtime/Gameplay/Careers/CareerProgression.cs`. Тесты: `CareerProgressionTests.cs`.
  Отказы: `TryPromote(CareerRankDefinition currentRank, CareerRankDefinition nextRank)`: `currentRank == null` → `ArgumentNullException`; `nextRank == null` → `ArgumentNullException`.
  Ни один тест не вызывает: `TryGetLastTournamentWinMinute(ContentId tournamentId, out long minute)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-009 — Тесты `TournamentCooldownSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Careers/CareerProgressionSnapshot.cs`. Тесты: `TournamentCooldownSnapshotTests.cs` (создать).
  Отказы: конструктор `TournamentCooldownSnapshot(ContentId tournamentId, long lastWinMinute)`: `!tournamentId.IsValid` → `ArgumentException` ("tournamentId must be valid"); `lastWinMinute < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-010 — Тесты `KarmaScale`.**
  Код: `Assets/_Project/Runtime/Gameplay/Characters/KarmaScale.cs`. Тесты: `KarmaTests.cs`.
  Отказы: конструктор `KarmaScale(IEnumerable<KarmaRankDefinition> ranks)`: `ranks == null` → `ArgumentNullException`; `sorted.Count == 0` → `ArgumentException` ("The karma scale needs at least one status"); `expected != StartingConfig.MaximumKarma + 1` → `ArgumentException` ("The karma scale must end at ").
- [ ] `Junie Lite / Luna` **JL-011 — Тесты `ClassicCatalog`.**
  Код: `Assets/_Project/Runtime/Gameplay/Content/ClassicCatalog.cs`. Тесты: `ClassicCatalogTests.cs`.
  Отказы: конструктор `ClassicCatalog(actions, food, rest, housing, ranks, gigs, equipment, presets, software, education, courses, quizQuestions, tournaments, transports, businesses, corporationRequirements)`: `actions == null` → `ArgumentNullException`; `food == null` → `ArgumentNullException`; `rest == null` → `ArgumentNullException`; `housing == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`; `gigs == null` → `ArgumentNullException`; `equipment == null` → `ArgumentNullException`; `presets == null` → `ArgumentNullException`; `software == null` → `ArgumentNullException`; `education == null` → `ArgumentNullException`; `courses == null` → `ArgumentNullException`; `quizQuestions == null` → `ArgumentNullException`; `tournaments == null` → `ArgumentNullException`; `transports == null` → `ArgumentNullException`; `businesses == null` → `ArgumentNullException`; `corporationRequirements == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-012 — Тесты `ContentCatalog`.**
  Код: `Assets/_Project/Runtime/Gameplay/Content/ContentCatalog.cs`. Тесты: `GameSessionProjectionQueryTests.cs`.
  Отказы: конструктор `ContentCatalog(IEnumerable<T> items)`: `items == null` → `ArgumentNullException`; `item == null` → `ArgumentException` ("Catalog contains a null definition"); `!item.Id.IsValid` → `ArgumentException` ("Catalog contains a definition with an invalid id"); `!_byId.TryAdd(item.Id, item)` → `ArgumentException` ("Duplicate id ").
- [ ] `Junie Lite / Luna` **JL-013 — Тесты `ContentId`.**
  Код: `Assets/_Project/Runtime/Gameplay/Content/ContentId.cs`. Тесты: `ContentIdTests.cs`.
  Ни один тест не вызывает: `TryCreate(string value, out ContentId id)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-014 — Тесты `BankAccount`.**
  Код: `Assets/_Project/Runtime/Gameplay/Economy/BankAccount.cs`. Тесты: `BankAccountTests.cs`.
  Отказы: конструктор `BankAccount(Wallet wallet, Money openingDeposit)`: `wallet == null` → `ArgumentNullException`.
  Ни один тест не вызывает: `TryDepositAll()`, `TryWithdrawAll()`, `CalculateMonthlyInterest(Money minimumBalance)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-015 — Тесты `BankAccountSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Economy/BankAccountSnapshot.cs`. Тесты: `PeriodSchedulerTests.cs`.
  Отказы: конструктор `BankAccountSnapshot(Money depositBalance, Money minimumBalanceThisMonth, long lastInterestMonth)`: `lastInterestMonth < 0` → `ArgumentOutOfRangeException`; `minimumBalanceThisMonth > depositBalance` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-016 — Тесты `FinancialTransactionSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Economy/FinancialJournal.cs`. Тесты: `FinancialJournalTests.cs`.
  Отказы: конструктор `FinancialTransactionSnapshot(operationId, type, sourceKey, minute, amountCents, walletDeltaCents, depositDeltaCents)`: `string.IsNullOrWhiteSpace(operationId) || operationId.Length > 128` → `ArgumentException` ("Operation id must contain between 1 and 128 characters"); `!Enum.IsDefined(typeof(FinancialTransactionType), type)` → `ArgumentOutOfRangeException`; `string.IsNullOrWhiteSpace(sourceKey) || sourceKey.Length > 256` → `ArgumentException` ("Source key must contain between 1 and 256 characters"); `minute < 0` → `ArgumentOutOfRangeException`; `amountCents <= 0 || walletDeltaCents == 0 && depositDeltaCents == 0 || walletDeltaCents == long.MinValue || depositDeltaCents == long.MinValue` → `ArgumentOutOfRangeException`; `amountCents != Math.Max(walletMagnitude, depositMagnitude)` → `ArgumentException` ("Amount must match the largest account balance change").
- [ ] `Junie Lite / Luna` **JL-017 — Тесты `RewardCalculator`.**
  Код: `Assets/_Project/Runtime/Gameplay/Economy/RewardCalculator.cs`. Тесты: `ExperienceTests.cs`.
  Отказы: `RankWorkIncome(CareerRankDefinition rank, int durationMinutes, int pcRating)`: `rank == null` → `ArgumentNullException`; `durationMinutes <= 0 || durationMinutes % GameCalendar.MinutesPerHour != 0` → `ArgumentOutOfRangeException`.
  Ни один тест не вызывает: `RankWorkIncome(CareerRankDefinition rank, int durationMinutes, int pcRating)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-018 — Тесты `CourseProgressSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Education/CourseProgressSnapshot.cs`. Тесты: `CourseProgressSnapshotTests.cs` (создать).
  Отказы: конструктор `CourseProgressSnapshot(ContentId courseId, int remainingMinutes)`: `!courseId.IsValid` → `ArgumentException` ("Course id must be valid"); `remainingMinutes < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-019 — Тесты `CourseSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Education/CourseSnapshot.cs`. Тесты: `CourseStudyTests.cs`.
  Отказы: конструктор `CourseSnapshot(IEnumerable<ContentId> ownedCourseIds, IEnumerable<CourseProgressSnapshot> studyProgress)`: `ownedCourseIds == null` → `ArgumentNullException`; `!courseId.IsValid || !ownedSet.Add(courseId)` → `ArgumentException` ("Owned course ids must be unique valid ids"); `courseProgress == null || !ownedSet.Contains(courseProgress.CourseId) || !progressSet.Add(courseProgress.CourseId)` → `ArgumentException` ("Study progress must contain unique entries for owned courses"); `progressSet.Count != ownedSet.Count` → `ArgumentException` ("Study progress must contain an entry for every owned course").
- [ ] `Junie Lite / Luna` **JL-020 — Тесты `CourseState`.**
  Код: `Assets/_Project/Runtime/Gameplay/Education/CourseState.cs`. Тесты: `CourseStateTests.cs` (создать).
  Отказы: конструктор `CourseState(ContentCatalog<CourseDefinition> catalog)`: `catalog == null` → `ArgumentNullException`. `ConsumeStudyMinutes(ContentId courseId, int minutes)`: `!_remainingMinutesByCourseId.TryGetValue(courseId, out int remainingMinutes)` → `InvalidOperationException` ("The course is not owned"); `minutes <= 0 || minutes > remainingMinutes` → `ArgumentOutOfRangeException`. `Purchase(ContentId courseId, Wallet wallet, out long moneyDeltaMinor)`: `wallet == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-021 — Тесты `PcEquipmentSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Equipment/PcEquipmentSnapshot.cs`. Тесты: `PcEquipmentSnapshotTests.cs` (создать).
  Отказы: конструктор `PcEquipmentSnapshot(IEnumerable<ContentId> ownedItemIds, IEnumerable<ContentId> equippedItemIds)`: `ownedItemIds == null` → `ArgumentNullException`; `equippedItemIds == null` → `ArgumentNullException`; `!itemId.IsValid || !ownedSet.Add(itemId)` → `ArgumentException` ("Owned equipment ids must be unique valid ids"); `!itemId.IsValid || !ownedSet.Contains(itemId) || !equippedSet.Add(itemId)` → `ArgumentException` ("Equipped equipment ids must be unique owned ids").
- [ ] `Junie Lite / Luna` **JL-022 — Тесты `PcEquipmentState`, часть 1.**
  Код: `Assets/_Project/Runtime/Gameplay/Equipment/PcEquipmentState.cs`. Тесты: `PcEquipmentStateTests.cs`.
  Отказы: конструктор `PcEquipmentState(IEnumerable<PcEquipmentDefinition> availableItems)`: `availableItems == null` → `ArgumentNullException`; `item == null` → `ArgumentException` ("Available equipment contains a null definition"). `TryAddOwnedItem(PcEquipmentDefinition item)`: `item == null` → `ArgumentNullException`. `Purchase(PcEquipmentDefinition item, Wallet wallet, out long moneyDeltaMinor)`: `item == null` → `ArgumentNullException`; `wallet == null` → `ArgumentNullException`. `Sell(ContentId itemId, Wallet wallet, out long moneyDeltaMinor)`: `wallet == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-023 — Тесты `PcEquipmentState`, часть 2.**
  Код: `Assets/_Project/Runtime/Gameplay/Equipment/PcEquipmentState.cs`. Тесты: `PcEquipmentStateTests.cs`.
  Отказы: `PurchasePreset(PcPresetDefinition preset, Wallet wallet, out long moneyDeltaMinor)`: `preset == null` → `ArgumentNullException`; `wallet == null` → `ArgumentNullException`. `ApplyPreset(PcPresetDefinition preset)`: `preset == null` → `ArgumentNullException`.
  Ни один тест не вызывает: `PurchasePreset(PcPresetDefinition preset, Wallet wallet, out long moneyDeltaMinor)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-024 — Тесты `HousingSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Inventory/HousingSnapshot.cs`. Тесты: `PeriodSchedulerTests.cs`.
  Отказы: конструктор `HousingSnapshot(ContentId activeHousingId, long monthlyRentMinor, long nextRentPaymentMinute, IEnumerable<ContentId> ownedHousingIds)`: `!activeHousingId.IsValid` → `ArgumentException` ("The active housing id is invalid"); `monthlyRentMinor < 0` → `ArgumentOutOfRangeException`; `nextRentPaymentMinute < 0` → `ArgumentOutOfRangeException`; `monthlyRentMinor == 0 && nextRentPaymentMinute != 0` → `ArgumentException` ("A housing without rent cannot have a next payment date"); `monthlyRentMinor > 0 && (nextRentPaymentMinute == 0 || activeHousingId.Value == BasicHousingIdValue)` → `ArgumentException` ("A rental must have a payment date and cannot be the basic housing"); `!housingId.IsValid || !ownedSet.Add(housingId)` → `ArgumentException` ("Owned housing ids must be unique valid ids").
- [ ] `Junie Lite / Luna` **JL-025 — Тесты `SoftwareState`.**
  Код: `Assets/_Project/Runtime/Gameplay/Inventory/SoftwareState.cs`. Тесты: `SoftwareStateTests.cs` (создать).
  Отказы: конструктор `SoftwareState(ContentCatalog<SoftwareDefinition> catalog)`: `catalog == null` → `ArgumentNullException`. `Purchase(ContentId softwareId, Wallet wallet, out long moneyDeltaMinor)`: `wallet == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-026 — Тесты `TransportDefinition`.**
  Код: `Assets/_Project/Runtime/Gameplay/Inventory/TransportDefinition.cs`. Тесты: `TransportCatalogTests.cs`.
  Отказы: `GetEffectiveTravelDurationMinutes(int durationMinutes)`: `durationMinutes <= 0` → `ArgumentOutOfRangeException`.
  Ни один тест не вызывает: `GetEffectiveTravelDurationMinutes(int durationMinutes)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-027 — Тесты `TransportSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Inventory/TransportSnapshot.cs`. Тесты: `TransportSnapshotTests.cs` (создать).
  Отказы: конструктор `TransportSnapshot(ContentId? activeTransportId)`: `activeTransportId.HasValue && !activeTransportId.Value.IsValid` → `ArgumentException` ("The active transport id is invalid").
- [ ] `Junie Lite / Luna` **JL-028 — Тесты `TransportState`.**
  Код: `Assets/_Project/Runtime/Gameplay/Inventory/TransportState.cs`. Тесты: `TransportStateTests.cs` (создать).
  Отказы: `SetActiveTransport(ContentId? transportId, ContentCatalog<TransportDefinition> catalog)`: `catalog == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-029 — Тесты `RequirementContext`.**
  Код: `Assets/_Project/Runtime/Gameplay/Requirements/RequirementContext.cs`. Тесты: `RequirementContextTests.cs` (создать).
  Отказы: конструктор `RequirementContext(character, ranks, currentRankId, completedCourses, ownedSoftware, pcRating, tournamentWins)`: `character == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`; `!ranks.Contains(currentRankId)` → `ArgumentException` ("Unknown current rank "); `pcRating < 0` → `ArgumentOutOfRangeException`; `tournamentWins < 0` → `ArgumentOutOfRangeException`.
  Ни один тест не вызывает: `HasReachedRank(ContentId required)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-030 — Тесты `RequirementEvaluator`.**
  Код: `Assets/_Project/Runtime/Gameplay/Requirements/RequirementEvaluator.cs`. Тесты: `RequirementEvaluatorTests.cs`.
  Отказы: `ForGig(GigDefinition gig)`: `gig == null` → `ArgumentNullException`. `ForPromotion(CareerRankDefinition rank)`: `rank == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-031 — Тесты `GameState`.**
  Код: `Assets/_Project/Runtime/Gameplay/Simulation/GameState.cs`. Тесты: `ActionCommandHandlerTests.cs`.
  Отказы: конструктор `GameState(character, clock, random, log, needs, pcRating, equipment, software, courses, financialJournal, housing, transport, businesses, corporation)`: `character == null` → `ArgumentNullException`; `clock == null` → `ArgumentNullException`; `random == null` → `ArgumentNullException`; `log == null` → `ArgumentNullException`; `needs == null` → `ArgumentNullException`; `pcRating < 0 || pcRating > StartingConfig.MaximumPcRating` → `ArgumentOutOfRangeException`. `RecordProcessedOperation(Guid operationId)`: `operationId == Guid.Empty` → `ArgumentException` ("operationId must not be empty").
  Ни один тест не вызывает: `HasProcessedOperation(Guid operationId)`, `RecordProcessedOperation(Guid operationId)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-032 — Тесты `GameStateSnapshot`.**
  Код: `Assets/_Project/Runtime/Gameplay/Simulation/GameStateSnapshot.cs`. Тесты: `GameStateSnapshotTests.cs` (создать).
  Отказы: конструктор `GameStateSnapshot(character, minute, randomState, pcRating, career, equipment, software, courses, bank, financialJournal, housing, transport, businesses, corporation, processedOperationIds)`: `operationId == Guid.Empty || !uniqueOperationIds.Add(operationId)` → `ArgumentException` ("Processed operation ids must be unique and non-empty").
- [ ] `Junie Lite / Luna` **JL-033 — Тесты `GameCalendar`.**
  Код: `Assets/_Project/Runtime/Gameplay/Time/GameCalendar.cs`. Тесты: `PeriodSchedulerTests.cs`.
  Отказы: `MinutesUntilNext(ClockPeriod period, long totalMinutes)`: `totalMinutes < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-034 — Тесты `AdRewardCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/AdRewardCommandHandler.cs`. Тесты: `RewardedAdServiceTests.cs`.
  Отказы: конструктор `AdRewardCommandHandler(GameState state, ContentCatalog<GigDefinition> gigs, ContentCatalog<CareerRankDefinition> ranks)`: `state == null` → `ArgumentNullException`; `gigs == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`.
  Ни один тест не вызывает: `CanOfferEnergy(long utcDay)`, `GetShiftBonus(Guid shiftOperationId, long utcDay)`, `TryGrantEnergy(Guid claimId, long utcDay)`, `TryGrantShiftBonus(Guid shiftOperationId, long utcDay)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-035 — Тесты `AutoSaveCommandService`, часть 1.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: конструктор `AutoSaveCommandService(IGameSessionSavePort savePort)`: `savePort == null` → `ArgumentNullException`. `SaveChangeAsync(GameSession session, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`. `Begin(GameSession session, ActionCommandHandler handler, PerformActionCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-036 — Тесты `AutoSaveCommandService`, часть 2.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, PromotionCommandHandler handler, PromoteCareerCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, GigWorkCommandHandler handler, PerformGigCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-037 — Тесты `AutoSaveCommandService`, часть 3.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, PcEquipmentTradeCommandHandler handler, PcEquipmentTradeCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, SoftwarePurchaseCommandHandler handler, SoftwarePurchaseCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-038 — Тесты `AutoSaveCommandService`, часть 4.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, CoursePurchaseCommandHandler handler, CoursePurchaseCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, HousingChangeCommandHandler handler, ChangeHousingCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-039 — Тесты `AutoSaveCommandService`, часть 5.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, HousingPurchaseCommandHandler handler, PurchaseHousingCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, BusinessPurchaseCommandHandler handler, PurchaseBusinessCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-040 — Тесты `AutoSaveCommandService`, часть 6.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, BusinessUpgradeCommandHandler handler, UpgradeBusinessCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, OpenCorporationCommandHandler handler, OpenCorporationCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-041 — Тесты `AutoSaveCommandService`, часть 7.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, HousingSaleCommandHandler handler, SellHousingCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, TransportTradeCommandHandler handler, TransportTradeCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-042 — Тесты `AutoSaveCommandService`, часть 8.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, CourseStudyCommandHandler handler, CourseStudyCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state"). `Begin(GameSession session, BankTransferCommandHandler handler, BankTransferCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
- [ ] `Junie Lite / Luna` **JL-043 — Тесты `AutoSaveCommandService`, часть 9.**
  Код: `Assets/_Project/Runtime/Application/Commands/AutoSaveCommandService.cs`. Тесты: `AutoSaveCommandServiceTests.cs`.
  Отказы: `Begin(GameSession session, TournamentPlayCommandHandler handler, TournamentPlayCommand command, CancellationToken cancellationToken)`: `session == null` → `ArgumentNullException`; `handler == null` → `ArgumentNullException`; `!session.HasState || !ReferenceEquals(session.State, handler.State)` → `InvalidOperationException` ("The command handler must use the active session state").
  Ни один тест не вызывает: `SaveChangeAsync(GameSession session, CancellationToken cancellationToken)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-044 — Тесты `BankTransferCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/BankTransferCommandHandler.cs`. Тесты: `BankTransferTests.cs`.
  Отказы: конструктор `BankTransferCommandHandler(GameState state, OperationLedger ledger)`: `state == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-045 — Тесты `BusinessPurchaseCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/BusinessPurchaseCommandHandler.cs`. Тесты: `BusinessPurchaseCommandHandlerTests.cs` (создать).
  Отказы: конструктор `BusinessPurchaseCommandHandler(GameState state, ContentCatalog<BusinessDefinition> businesses, ContentCatalog<CareerRankDefinition> ranks, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `businesses == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-046 — Тесты `BusinessUpgradeCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/BusinessUpgradeCommandHandler.cs`. Тесты: `BusinessUpgradeTests.cs`.
  Отказы: конструктор `BusinessUpgradeCommandHandler(GameState state, ContentCatalog<BusinessDefinition> businesses, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `businesses == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-047 — Тесты `CommandResult`.**
  Код: `Assets/_Project/Runtime/Application/Commands/CommandResult.cs`. Тесты: `ActionCommandHandlerTests.cs`.
  Ни один тест не вызывает: `AsReplay()`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-048 — Тесты `CoursePurchaseCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/CoursePurchaseCommandHandler.cs`. Тесты: `CoursePurchaseTests.cs`.
  Отказы: конструктор `CoursePurchaseCommandHandler(GameState state, ContentCatalog<CourseDefinition> courses, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `courses == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-049 — Тесты `CourseStudyCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/CourseStudyCommandHandler.cs`. Тесты: `CourseStudyTests.cs`.
  Отказы: конструктор `CourseStudyCommandHandler(state, courses, ledger, housing, transports, businesses)`: `state == null` → `ArgumentNullException`; `courses == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-050 — Тесты `GigWorkCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/GigWorkCommandHandler.cs`. Тесты: `GigWorkCommandHandlerTests.cs`.
  Отказы: конструктор `GigWorkCommandHandler(state, gigs, ranks, ledger, transports, housing, businesses)`: `state == null` → `ArgumentNullException`; `gigs == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-051 — Тесты `HousingChangeCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/HousingChangeCommandHandler.cs`. Тесты: `HousingRentalTests.cs`.
  Отказы: конструктор `HousingChangeCommandHandler(GameState state, ContentCatalog<HousingDefinition> housing, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `housing == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-052 — Тесты `HousingPurchaseCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/HousingPurchaseCommandHandler.cs`. Тесты: `HousingPurchaseTests.cs`.
  Отказы: конструктор `HousingPurchaseCommandHandler(GameState state, ContentCatalog<HousingDefinition> housing, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `housing == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-053 — Тесты `HousingSaleCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/HousingSaleCommandHandler.cs`. Тесты: `HousingSaleTests.cs`.
  Отказы: конструктор `HousingSaleCommandHandler(GameState state, ContentCatalog<HousingDefinition> housing, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `housing == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-054 — Тесты `OpenCorporationCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/OpenCorporationCommandHandler.cs`. Тесты: `CorporationCommandHandlerTests.cs`.
  Отказы: конструктор `OpenCorporationCommandHandler(GameState state, CorporationRequirements requirements, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `requirements == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-055 — Тесты `PcEquipmentTradeCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/PcEquipmentTradeCommandHandler.cs`. Тесты: `PcEquipmentTradeCommandHandlerTests.cs` (создать).
  Отказы: конструктор `PcEquipmentTradeCommandHandler(GameState state, ContentCatalog<PcEquipmentDefinition> equipment, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `equipment == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-056 — Тесты `PromotionCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/PromotionCommandHandler.cs`. Тесты: `PromotionCommandHandlerTests.cs`.
  Отказы: конструктор `PromotionCommandHandler(GameState state, ContentCatalog<CareerRankDefinition> ranks, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-057 — Тесты `RankWorkActionStep`.**
  Код: `Assets/_Project/Runtime/Application/Commands/RankWorkActionStep.cs`. Тесты: `RankWorkActionStepTests.cs` (создать).
  Отказы: конструктор `RankWorkActionStep(ContentCatalog<CareerRankDefinition> ranks)`: `ranks == null` → `ArgumentNullException`. `Apply(GameState state, ActionDefinition action)`: `state == null` → `ArgumentNullException`; `action == null` → `ArgumentNullException`; `!_ranks.TryGet(state.Career.CurrentRankId, out CareerRankDefinition rank)` → `InvalidOperationException` ("The active career rank is missing from the catalog"); `!state.Character.Wallet.TryDeposit(income)` → `OverflowException` ("work reward would exceed the maximum money amount").
- [ ] `Junie Lite / Luna` **JL-058 — Тесты `SoftwarePurchaseCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/SoftwarePurchaseCommandHandler.cs`. Тесты: `SoftwarePurchaseTests.cs`.
  Отказы: конструктор `SoftwarePurchaseCommandHandler(GameState state, ContentCatalog<SoftwareDefinition> software, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `software == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-059 — Тесты `TournamentPlayCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/TournamentPlayCommandHandler.cs`. Тесты: `TournamentPlayCommandHandlerTests.cs`.
  Отказы: конструктор `TournamentPlayCommandHandler(GameState state, ContentCatalog<TournamentDefinition> tournaments, ContentCatalog<QuizQuestionDefinition> questions)`: `state == null` → `ArgumentNullException`; `tournaments == null` → `ArgumentNullException`; `questions == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-060 — Тесты `TournamentPlayResult`.**
  Код: `Assets/_Project/Runtime/Application/Commands/TournamentPlayResult.cs`. Тесты: `TournamentPlayCommandHandlerTests.cs`.
  Ни один тест не вызывает: `AsReplay()`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-061 — Тесты `TransportTradeCommandHandler`.**
  Код: `Assets/_Project/Runtime/Application/Commands/TransportTradeCommandHandler.cs`. Тесты: `TransportTradeTests.cs`.
  Отказы: конструктор `TransportTradeCommandHandler(GameState state, ContentCatalog<TransportDefinition> transports, OperationLedger ledger)`: `state == null` → `ArgumentNullException`; `transports == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-062 — Тесты `SaveResult`.**
  Код: `Assets/_Project/Runtime/Application/Ports/SaveResult.cs`. Тесты: `FileSavePortTests.cs`.
  Отказы: `Failure(SaveStatus status)`: `status == SaveStatus.Succeeded` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-063 — Тесты `ActionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/ActionQueryService.cs`. Тесты: `ActionQueryServiceTests.cs`.
  Отказы: конструктор `ActionQueryService(state, actions, rest, housing, transports, businesses, ranks)`: `state == null` → `ArgumentNullException`; `actions == null` → `ArgumentNullException`.
  Ни один тест не вызывает: `GetEffectiveAction(ContentId actionId)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-064 — Тесты `BankProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/BankProjection.cs`. Тесты: `BankProjectionTests.cs` (создать).
  Отказы: конструктор `BankProjection(walletBalance, depositBalance, minimumBalanceThisMonth, projectedInterest, nextInterestMonth)`: `minimumBalanceThisMonth > depositBalance` → `ArgumentOutOfRangeException`; `nextInterestMonth < 1` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-065 — Тесты `BusinessProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/BusinessProjection.cs`. Тесты: `BusinessProjectionTests.cs`.
  Отказы: конструктор `BusinessProjection(currentRankNameKey, currentRank, ownedCount, ownedGrossMonthlyMinor, ownedUpkeepMonthlyMinor, businesses)`: `string.IsNullOrWhiteSpace(currentRankNameKey)` → `ArgumentException` ("currentRankNameKey is required"); `currentRank <= 0` → `ArgumentOutOfRangeException`; `ownedCount < 0` → `ArgumentOutOfRangeException`; `ownedGrossMonthlyMinor < 0` → `ArgumentOutOfRangeException`; `ownedUpkeepMonthlyMinor < 0` → `ArgumentOutOfRangeException`; `businesses == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-066 — Тесты `BusinessOptionProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/BusinessProjection.cs`. Тесты: `BusinessProjectionTests.cs`.
  Отказы: конструктор `BusinessOptionProjection(definition, isOwnedByPlayer, isUnavailable, currentLevel, forecastLevel, requiredRankNameKey, requiredRank, rankRequirementMet, canPurchase, canUpgrade, grossMonthlyMinor, upkeepMonthlyMinor, investmentMinor, nextUpgradeCostMinor, paybackMonths)`: `definition == null` → `ArgumentNullException`; `currentLevel < 0 || currentLevel > definition.MaxLevel` → `ArgumentOutOfRangeException`; `forecastLevel < 1 || forecastLevel > definition.MaxLevel` → `ArgumentOutOfRangeException`; `string.IsNullOrWhiteSpace(requiredRankNameKey)` → `ArgumentException` ("requiredRankNameKey is required"); `requiredRank <= 0` → `ArgumentOutOfRangeException`; `grossMonthlyMinor < 0 || upkeepMonthlyMinor < 0 || investmentMinor < 0 || nextUpgradeCostMinor < 0 || paybackMonths < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-067 — Тесты `BusinessProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/BusinessProjectionQueryService.cs`. Тесты: `BusinessProjectionTests.cs`.
  Отказы: конструктор `BusinessProjectionQueryService(GameState state, ContentCatalog<BusinessDefinition> businesses, ContentCatalog<CareerRankDefinition> ranks)`: `state == null` → `ArgumentNullException`; `businesses == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`. `GetProjection()`: `!_ranks.TryGet(definition.RequiredRankId, out CareerRankDefinition requiredRank)` → `InvalidOperationException` ("Business ").
- [ ] `Junie Lite / Luna` **JL-068 — Тесты `CareerWorkProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/CareerWorkProjection.cs`. Тесты: `CareerWorkProjectionTests.cs` (создать).
  Отказы: конструктор `CareerWorkProjection(currentRank, nextRank, currentXp, ranks, gigs)`: `currentRank == null` → `ArgumentNullException`; `currentXp < 0` → `ArgumentOutOfRangeException`; `ranks == null` → `ArgumentNullException`; `gigs == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-069 — Тесты `CareerRankProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/CareerWorkProjection.cs`. Тесты: `CareerRankProjectionTests.cs` (создать).
  Отказы: конструктор `CareerRankProjection(rank, isCurrent, isReached, isNext, isAvailable, failure, currentXp, currentPcRating, currentKarma, currentTournamentWins, xpRequirementMet, pcRatingRequirementMet, karmaRequirementMet, tournamentWinsRequirementMet, requiredCourseCompleted)`: `rank == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-070 — Тесты `CareerGigProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/CareerWorkProjection.cs`. Тесты: `CareerGigProjectionTests.cs` (создать).
  Отказы: конструктор `CareerGigProjection(gig, currentRankNameKey, requiredRankNameKey, currentPcRating, currentEnergy, requirement, durationMinutes)`: `gig == null` → `ArgumentNullException`; `string.IsNullOrWhiteSpace(currentRankNameKey)` → `ArgumentException` ("currentRankNameKey is required"); `string.IsNullOrWhiteSpace(requiredRankNameKey)` → `ArgumentException` ("requiredRankNameKey is required").
- [ ] `Junie Lite / Luna` **JL-071 — Тесты `CareerWorkProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/CareerWorkProjectionQueryService.cs`. Тесты: `CareerWorkProjectionQueryTests.cs`.
  Отказы: конструктор `CareerWorkProjectionQueryService(GameState state, ContentCatalog<CareerRankDefinition> ranks, ContentCatalog<GigDefinition> gigs, ContentCatalog<TransportDefinition> transports)`: `state == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`; `gigs == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-072 — Тесты `FoodRestProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/FoodRestProjection.cs`. Тесты: `FoodRestProjectionTests.cs` (создать).
  Отказы: конструктор `FoodRestProjection(IEnumerable<FoodRestOptionProjection> food, IEnumerable<FoodRestOptionProjection> rest)`: `food == null` → `ArgumentNullException`; `rest == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-073 — Тесты `FoodRestOptionProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/FoodRestProjection.cs`. Тесты: `FoodRestProjectionQueryTests.cs`.
  Отказы: конструктор `FoodRestOptionProjection(id, nameKey, costMinor, durationMinutes, before, after, isAvailable, failure)`: `!id.IsValid` → `ArgumentException` ("A food or rest action requires a valid id"); `string.IsNullOrWhiteSpace(nameKey)` → `ArgumentException` ("A food or rest action requires a name key"); `costMinor < 0` → `ArgumentOutOfRangeException`; `durationMinutes <= 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-074 — Тесты `FoodRestProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/FoodRestProjectionQueryService.cs`. Тесты: `FoodRestProjectionQueryServiceTests.cs` (создать).
  Отказы: конструктор `FoodRestProjectionQueryService(GameState state, ClassicCatalog catalog)`: `state == null` → `ArgumentNullException`; `catalog == null` → `ArgumentNullException`. `GetProjection()`: `action == null || action.CostMinor != definition.PriceMinor || action.DurationMinutes != definition.DurationMinutes` → `InvalidOperationException` ("Food catalog does not match its action: "); `action == null || action.CostMinor != definition.PriceMinor` → `InvalidOperationException` ("Rest catalog does not match its action: ").
- [ ] `Junie Lite / Luna` **JL-075 — Тесты `GameSessionProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/GameSessionProjection.cs`. Тесты: `GameSessionProjectionQueryTests.cs`.
  Отказы: конструктор `GameSessionProjection(snapshot, actions, bank, careerWork, pcEquipment, software, learning, foodRest, tournaments, property, business)`: `snapshot.SessionId == Guid.Empty` → `ArgumentException` ("A session projection requires an active session id"); `actions == null` → `ArgumentNullException`; `actions == null) throw new ArgumentNullException(nameof(actions)); } Snapshot = snapshot;` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-076 — Тесты `GameSessionProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/GameSessionProjectionQueryService.cs`. Тесты: `GameSessionProjectionQueryTests.cs`.
  Отказы: конструктор `GameSessionProjectionQueryService(GameSession session, Func<ContentCatalog<ActionDefinition>> getActions)`: `session == null` → `ArgumentNullException`; `getActions == null` → `ArgumentNullException`. конструктор `GameSessionProjectionQueryService(GameSession session, Func<ClassicCatalog> getClassicCatalog)`: `session == null` → `ArgumentNullException`; `getClassicCatalog == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-077 — Тесты `GameSessionSnapshotQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/GameSessionSnapshotQueryService.cs`. Тесты: `GameSessionSnapshotQueryTests.cs`.
  Отказы: конструктор `GameSessionSnapshotQueryService(GameSession session)`: `session == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-078 — Тесты `LearningProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/LearningProjection.cs`. Тесты: `LearningProjectionTests.cs` (создать).
  Отказы: конструктор `LearningProjection(IEnumerable<EducationLevelProjection> educationLevels, IEnumerable<LearningCourseProjection> courses)`: `educationLevels == null` → `ArgumentNullException`; `courses == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-079 — Тесты `EducationLevelProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/LearningProjection.cs`. Тесты: `EducationLevelProjectionTests.cs` (создать).
  Отказы: конструктор `EducationLevelProjection(EducationDefinition education, string prerequisiteNameKey)`: `education == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-080 — Тесты `LearningCourseProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/LearningProjection.cs`. Тесты: `LearningProjectionQueryTests.cs`.
  Отказы: конструктор `LearningCourseProjection(course, prerequisiteNameKey, isPurchased, isCompleted, remainingMinutes, canPurchase, requiredRankNameKeys)`: `course == null` → `ArgumentNullException`; `remainingMinutes < 0 || remainingMinutes > course.DurationMinutes` → `ArgumentOutOfRangeException`; `requiredRankNameKeys == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-081 — Тесты `LearningProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/LearningProjectionQueryService.cs`. Тесты: `LearningProjectionQueryTests.cs`.
  Отказы: конструктор `LearningProjectionQueryService(GameState state, ContentCatalog<EducationDefinition> education, ContentCatalog<CourseDefinition> courses, ContentCatalog<CareerRankDefinition> ranks)`: `state == null` → `ArgumentNullException`; `education == null` → `ArgumentNullException`; `courses == null` → `ArgumentNullException`; `ranks == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-082 — Тесты `PcEquipmentProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PcEquipmentProjection.cs`. Тесты: `PcEquipmentProjectionQueryTests.cs`.
  Отказы: конструктор `PcEquipmentProjection(int currentRating, long balanceMinor, IEnumerable<PcEquipmentSlotProjection> slots, IEnumerable<PcPresetProjection> presets)`: `currentRating < 0` → `ArgumentOutOfRangeException`; `balanceMinor < 0` → `ArgumentOutOfRangeException`; `slots == null` → `ArgumentNullException`; `presets == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-083 — Тесты `PcPresetProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PcEquipmentProjection.cs`. Тесты: `PcPresetProjectionTests.cs` (создать).
  Отказы: конструктор `PcPresetProjection(id, nameKey, tier, expectedPriceMinor, expectedRating, isCurrentConfiguration)`: `!id.IsValid` → `ArgumentException` ("Preset id must be valid"); `string.IsNullOrWhiteSpace(nameKey)` → `ArgumentException` ("Preset name key must not be empty"); `tier <= 0` → `ArgumentOutOfRangeException`; `expectedPriceMinor < 0` → `ArgumentOutOfRangeException`; `expectedRating < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-084 — Тесты `PcEquipmentSlotProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PcEquipmentProjection.cs`. Тесты: `PcEquipmentSlotProjectionTests.cs` (создать).
  Отказы: конструктор `PcEquipmentSlotProjection(slot, currentItemId, currentItemNameKey, currentItemTier, currentRatingPoints, items)`: `!Enum.IsDefined(typeof(PcEquipmentSlot), slot)` → `ArgumentOutOfRangeException`; `currentRatingPoints < 0m` → `ArgumentOutOfRangeException`; `currentItemTier < 0` → `ArgumentOutOfRangeException`; `items == null` → `ArgumentNullException`; `currentItemId.HasValue != !string.IsNullOrWhiteSpace(currentItemNameKey) || currentItemId.HasValue != (currentItemTier > 0)` → `ArgumentException` ("Current item id, name key and tier must be provided together").
- [ ] `Junie Lite / Luna` **JL-085 — Тесты `PcEquipmentProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PcEquipmentProjectionQueryService.cs`. Тесты: `PcEquipmentProjectionQueryServiceTests.cs` (создать).
  Отказы: конструктор `PcEquipmentProjectionQueryService(GameState state, ContentCatalog<PcEquipmentDefinition> equipment, ContentCatalog<PcPresetDefinition> presets)`: `state == null` → `ArgumentNullException`; `equipment == null` → `ArgumentNullException`; `presets == null` → `ArgumentNullException`. `GetProjection()`: `_state.Equipment == null` → `InvalidOperationException` ("The game state has no PC equipment state").
- [ ] `Junie Lite / Luna` **JL-086 — Тесты `PropertyProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PropertyProjection.cs`. Тесты: `GameSessionProjectionQueryTests.cs`.
  Отказы: конструктор `PropertyProjection(currentMonthlyExpensesMinor, currentHousingEffectBps, currentTransportEffectBps, housing, transport)`: `currentMonthlyExpensesMinor < 0` → `ArgumentOutOfRangeException`; `housing == null` → `ArgumentNullException`; `transport == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-087 — Тесты `HousingOptionProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PropertyProjection.cs`. Тесты: `GameSessionProjectionQueryTests.cs`.
  Отказы: конструктор `HousingOptionProjection(definition, isOwned, isActive, canActivate, canPurchase, canSell, effectBps, monthlyCostMinor, projectedMonthlyExpensesMinor, projectedMonthlyExpensesAfterSaleMinor)`: `definition == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-088 — Тесты `TransportOptionProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PropertyProjection.cs`. Тесты: `TransportOptionProjectionTests.cs` (создать).
  Отказы: конструктор `TransportOptionProjection(definition, isActive, canPurchase, canSell, projectedMonthlyExpensesMinor, projectedMonthlyExpensesAfterSaleMinor)`: `definition == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-089 — Тесты `PropertyProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/PropertyProjectionQueryService.cs`. Тесты: `PropertyProjectionQueryServiceTests.cs` (создать).
  Отказы: конструктор `PropertyProjectionQueryService(GameState state, ContentCatalog<HousingDefinition> housing, ContentCatalog<TransportDefinition> transport)`: `state == null` → `ArgumentNullException`; `housing == null` → `ArgumentNullException`; `transport == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-090 — Тесты `SoftwareProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/SoftwareProjection.cs`. Тесты: `SoftwareProjectionTests.cs` (создать).
  Отказы: конструктор `SoftwareProjection(long balanceMinor, IEnumerable<SoftwareLicenseProjection> licenses)`: `balanceMinor < 0` → `ArgumentOutOfRangeException`; `licenses == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-091 — Тесты `SoftwareLicenseProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/SoftwareProjection.cs`. Тесты: `SoftwarePurchaseTests.cs`.
  Отказы: конструктор `SoftwareLicenseProjection(id, nameKey, priceMinor, isOwned, canPurchase, relatedGigs)`: `!id.IsValid` → `ArgumentException` ("id must be valid"); `string.IsNullOrWhiteSpace(nameKey)` → `ArgumentException` ("nameKey is required"); `priceMinor < 0` → `ArgumentOutOfRangeException`; `isOwned && canPurchase` → `ArgumentException` ("An owned license cannot be purchased"); `relatedGigs == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-092 — Тесты `SoftwareGigProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/SoftwareProjection.cs`. Тесты: `SoftwareGigProjectionTests.cs` (создать).
  Отказы: конструктор `SoftwareGigProjection(ContentId id, string nameKey, bool isAvailable, RequirementFailure failure)`: `!id.IsValid` → `ArgumentException` ("id must be valid"); `string.IsNullOrWhiteSpace(nameKey)` → `ArgumentException` ("nameKey is required").
- [ ] `Junie Lite / Luna` **JL-093 — Тесты `SoftwareProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/SoftwareProjectionQueryService.cs`. Тесты: `SoftwarePurchaseTests.cs`.
  Отказы: конструктор `SoftwareProjectionQueryService(GameState state, ContentCatalog<SoftwareDefinition> software, CareerWorkProjection careerWork)`: `state == null` → `ArgumentNullException`; `software == null` → `ArgumentNullException`; `careerWork == null` → `ArgumentNullException`. `GetProjection()`: `_state.Software == null` → `InvalidOperationException` ("The game state has no software state").
- [ ] `Junie Lite / Luna` **JL-094 — Тесты `TournamentProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/TournamentProjection.cs`. Тесты: `TournamentProjectionTests.cs` (создать).
  Отказы: конструктор `TournamentProjection(IEnumerable<TournamentCardProjection> tournaments)`: `tournaments == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-095 — Тесты `TournamentCardProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/TournamentProjection.cs`. Тесты: `TournamentProjectionQueryTests.cs`.
  Отказы: конструктор `TournamentCardProjection(definition, questions, lockReason, cooldownRemainingMinutes, canPractice)`: `definition == null` → `ArgumentNullException`; `questions == null` → `ArgumentNullException`; `cooldownRemainingMinutes < 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-096 — Тесты `TournamentQuestionProjection`.**
  Код: `Assets/_Project/Runtime/Application/Queries/TournamentProjection.cs`. Тесты: `TournamentQuestionProjectionTests.cs` (создать).
  Отказы: конструктор `TournamentQuestionProjection(QuizQuestionDefinition question)`: `question == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-097 — Тесты `TournamentProjectionQueryService`.**
  Код: `Assets/_Project/Runtime/Application/Queries/TournamentProjectionQueryService.cs`. Тесты: `TournamentProjectionQueryTests.cs`.
  Отказы: конструктор `TournamentProjectionQueryService(GameState state, ContentCatalog<TournamentDefinition> tournaments, ContentCatalog<QuizQuestionDefinition> questions)`: `state == null` → `ArgumentNullException`; `tournaments == null` → `ArgumentNullException`; `questions == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-098 — Тесты `GameSession`.**
  Код: `Assets/_Project/Runtime/Application/Sessions/GameSession.cs`. Тесты: `GameSessionTests.cs`.
  Отказы: `ReplaceState(GameSessionState state)`: `_disposed` → `ObjectDisposedException`; `state.State == null` → `ArgumentException` ("The game state is missing"). `ClearState()`: `_disposed` → `ObjectDisposedException`. `CaptureSaveData()`: `State == null` → `InvalidOperationException` ("The session has no active game state").
  Ни один тест не вызывает: `ClearState()`, `NotifyStateChanged()`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-099 — Тесты `GameSessionLifecycleService`.**
  Код: `Assets/_Project/Runtime/Application/Sessions/GameSessionLifecycleService.cs`. Тесты: `GameSessionLifecycleServiceTests.cs`.
  Отказы: конструктор `GameSessionLifecycleService(GameSession session, IGameSessionFactory factory, IGameSessionSavePort savePort)`: `session == null` → `ArgumentNullException`; `factory == null` → `ArgumentNullException`; `savePort == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-100 — Тесты `GameSessionSaveData`.**
  Код: `Assets/_Project/Runtime/Application/Sessions/GameSessionSaveData.cs`. Тесты: `GameSessionLifecycleServiceTests.cs`.
  Отказы: конструктор `GameSessionSaveData(contentVersion, gameSeed, character, totalMinutes, randomState, pcRating, career, equipment, software, courses, bank, financialJournal, housing, transport, businesses, corporation, processedOperationIds, adRewards)`: `contentVersion <= 0` → `ArgumentOutOfRangeException`; `totalMinutes < 0` → `ArgumentOutOfRangeException`; `pcRating < 0 || pcRating > StartingConfig.MaximumPcRating` → `ArgumentOutOfRangeException`; `operationId == Guid.Empty || !uniqueOperationIds.Add(operationId)` → `ArgumentException` ("Processed operation ids must be unique and non-empty").
- [ ] `Junie Lite / Luna` **JL-101 — Тесты `GameSessionState`.**
  Код: `Assets/_Project/Runtime/Application/Sessions/GameSessionState.cs`. Тесты: `GameSessionProjectionQueryTests.cs`.
  Отказы: конструктор `GameSessionState(GameState state, long gameSeed, int contentVersion)`: `state == null` → `ArgumentNullException`; `contentVersion <= 0` → `ArgumentOutOfRangeException`.
- [ ] `Junie Lite / Luna` **JL-102 — Тесты `SessionTransitionResult`.**
  Код: `Assets/_Project/Runtime/Application/Sessions/SessionTransitionResult.cs`. Тесты: `GameSessionLifecycleServiceTests.cs`.
  Отказы: `Failure(SessionTransitionStatus status)`: `status == SessionTransitionStatus.Succeeded` → `ArgumentOutOfRangeException`.
  Ни один тест не вызывает: `SuccessWithoutSession()`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-103 — Тесты `AddressablesTextSource`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Content/AddressablesTextSource.cs`. Тесты: `AddressablesTextSourceTests.cs` (создать).
  Отказы: `ReadTextAsync(string path)`: `handle.Status != AsyncOperationStatus.Succeeded || asset == null` → `CatalogImportException`.
- [ ] `Junie Lite / Luna` **JL-104 — Тесты `CatalogRow`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Content/CatalogRow.cs`. Тесты: `CatalogRowTests.cs` (создать).
  Ни один тест не вызывает: `GetOptionalInt(string column)`, `GetBool(string column)`. Проверить обычный результат и границу.
- [ ] `Junie Lite / Luna` **JL-105 — Тесты `ClassicCatalogLoader`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Content/ClassicCatalogLoader.cs`. Тесты: `ClassicCatalogTests.cs`.
  Отказы: конструктор `ClassicCatalogLoader(Func<string, string> readText)`: `readText == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-106 — Тесты `ClassicGameSessionFactory`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Content/ClassicGameSessionFactory.cs`. Тесты: `ClassicGameSessionFactoryTests.cs`.
  Отказы: конструктор `ClassicGameSessionFactory(ICatalogTextSource source, ClassicCatalogProvider catalogProvider)`: `source == null` → `ArgumentNullException`; `catalogProvider == null` → `ArgumentNullException`. `RestoreAsync(GameSessionSaveData data, CancellationToken cancellationToken)`: `data == null` → `ArgumentNullException`; `equipmentSnapshot != null && state.PcRating != data.PcRating` → `InvalidOperationException` ("The saved PC rating does not match the saved equipment loadout").
- [ ] `Junie Lite / Luna` **JL-107 — Тесты `DefinitionJson`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Content/DefinitionJson.cs`. Тесты: `DefinitionJsonTests.cs`.
  Отказы: `WritePcPresets(ContentCatalog<PcPresetDefinition> catalog)`: `catalog == null` → `ArgumentNullException`. `WriteRequirements(ContentCatalog<RequirementDefinition> catalog)`: `catalog == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-108 — Тесты `GameSessionSavePortAdapter`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Persistence/GameSessionSavePortAdapter.cs`. Тесты: `GameSessionSavePortAdapterTests.cs`.
  Отказы: конструктор `GameSessionSavePortAdapter(ISavePort<SaveData> savePort)`: `savePort == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-109 — Тесты `WebSavePort`.**
  Код: `Assets/_Project/Runtime/Infrastructure/Persistence/WebSavePort.cs`. Тесты: `WebSavePortTests.cs`.
  Отказы: конструктор `WebSavePort(IWebSaveStorage storage, ISaveSerializer serializer)`: `storage == null` → `ArgumentNullException`; `serializer == null` → `ArgumentNullException`.
- [ ] `Junie Lite / Luna` **JL-110 — Перевод объяснений викторины: испанский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `es`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `es` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-111 — Перевод объяснений викторины: бразильский португальский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `pt-BR`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `pt-BR` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-112 — Перевод объяснений викторины: немецкий.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `de`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `de` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-113 — Перевод объяснений викторины: французский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `fr`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `fr` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-114 — Перевод объяснений викторины: польский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `pl`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `pl` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-115 — Перевод объяснений викторины: турецкий.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `tr`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `tr` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-116 — Перевод объяснений викторины: японский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `ja`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `ja` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-117 — Перевод объяснений викторины: корейский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `ko`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `ko` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-118 — Перевод объяснений викторины: упрощённый китайский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `zh-Hans`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `zh-Hans` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-119 — Перевод объяснений викторины: итальянский.**
  Файл: `Assets/_Project/Content/GameData/Localization/Strings.csv`. В строках `classic.quiz.01.explanation` … `classic.quiz.30.explanation` пуст столбец `it`.
  Перевести 30 текстов со столбца `en`, термины взять из вопросов и ответов того же номера. Другие столбцы, порядок строк и переводы строк файла не менять; текст с запятой — в кавычках.
  Проверка: в столбце `it` нет пустых ячеек, `git diff --stat` показывает один файл и 30 строк.
- [ ] `Junie Lite / Luna` **JL-120 — Неиспользуемые стили.**
  Файлы: `UI/Screens/SessionShell.uss` (`.shell-page-title`), `UI/Theme/SharedStyles.uss` (`.text-accent`, `.text-display`, `.text-negative`).
  Для каждого имени выполнить `git grep -n "ИМЯ" -- Assets/_Project`. Найдено только в этом `.uss` — удалить правило целиком, иначе оставить и назвать.
  Проверка: повторный поиск пуст, в Console нет ошибок импорта USS.
- [ ] `Junie Lite / Luna` **JL-121 — Неиспользуемые свойства экранов.**
  Файлы: `SessionShellView.cs` (`HideAsync`), `UiProbeView.cs` (`LastInput`), `MoneyChartView.cs` (`PointCount`), `ConfirmationDialogView.cs` (`IsOpen`) в `Runtime/Presentation`.
  Для каждого выполнить `git grep -nw "ИМЯ" -- Assets/_Project`. Только объявление — удалить член и поле, которое больше нигде не читается. `HousingState.MoveToBasicHousing` не трогать: он нужен для просроченной аренды.
  Проверка: проект компилируется, тесты PlayMode `UiProbeSceneTests` и `SharedUiComponentsTests` проходят.
- [ ] `Junie Lite / Luna` **JL-122 — Старые SVG без ссылок.**
  Папка `Assets/_Project/UI/Icons`: `art-accent`, `art-avatar`, `art-background`, `art-button`, `art-glass`, `art-hero`, все `banner-*`, `icon-check`, `icon-code`, `icon-gig`, `icon-lock`, `icon-study`, `icon-work` (`.svg` и `.meta`). Однотипное удаление, поэтому файлов больше пяти.
  Unity закрыт. Для каждого файла взять `guid` из `.meta`, выполнить `git grep -n "GUID" -- Assets ProjectSettings` и `git grep -n "ИМЯ.svg" -- Assets Docs`. Ссылок в `Assets` нет — `git rm` файла и `.meta`, строку в `Docs/ASSET_REGISTRY.md` убрать. **Решение:** удаление разрешено, файлы остаются в истории Git.
  Проверка: `git status` показывает только эти файлы и `ASSET_REGISTRY.md`.
- [ ] `Junie Lite / Luna` **JL-123 — Буква ё в журнале финансов.**
  Файл `Assets/_Project/Localization/UIStrings.csv`, ключ `finance.journal.source.bank_withdrawal`: «Снятие со счета» → «Снятие со счёта».
  Проверка: `git diff` показывает одно изменённое слово.
- [ ] `Junie Lite / Luna` **JL-124 — Пустые строки между блоками.**
  Файлы: `ApplicationLifetimeScope.cs`, `BusinessSnapshot.cs`, `WebBrowserSaveStorage.cs`, `GameSessionSavePortAdapter.cs`, `InMemorySavePort.cs`.
  Вставить пустую строку перед `return` и после закрывающей `}` блока, если её нет и дальше идёт код. Больше ничего не менять.
  Проверка: `git diff --ignore-blank-lines -- ФАЙЛ` ничего не показывает.

### Ещё по аудиту

- [ ] `Sonnet / Sol` **X05 — Проверка каталогов в тестах**
  - `Content/GameData/validate_gamedata.py` падал на пустых переводах, и этого никто не видел. После тасок «Перевод объяснений викторины» перенести его проверки,
    которых нет в `ContentValidatorTests`, в EditMode.
  - **Приёмка:** скрипт и тест проходят; удалённый перевод роняет тест с ключом и языком.
- [ ] `Sonnet / Sol` **X06 — Тексты отказов в журнале тестов**
  - После тасок «Тесты» собрать названные Junie Lite недостижимые проверки. Лишнюю удалить, если то же условие уже проверяет вызывающий тип.
  - **Приёмка:** EditMode проходит, каждая удалённая проверка названа в ответе.
- [x] **X07 — Подсказка ведёт к новому рангу**
  - Главная кнопка советует работу, еду и отдых, но не нужный для ранга курс или деталь, поэтому новичок упирается в «нужен курс». Решить вместе с A15.03, сначала GDD §2.
  - **Приёмка:** тест проходит от старта до второго ранга, нажимая только главную кнопку.
  - **Сделано 23.12.2026:** рекомендация ведёт к курсу и деталям, выбирает длинную смену при равной оплате и не предлагает учёбу без энергии. Тесты
    `RoomRecommendationPathTests` и `Room_PrimaryButtonAloneReachesJunior` добавлены; EditMode 903/903, PlayMode 96/96.
- [ ] `Opus / Astra` **X08 — Подсказка к рангу 10**
  - Для ранга 10 нужна победа в турнире, но главная кнопка бесконечно советует работу. Решить, когда вести игрока к турниру, сначала GDD §11.
  - **Приёмка:** `RoomRecommendationPathTests` доходит до ранга 10 с настоящим турниром, без отказов и выданных наград.
- [ ] `Opus / Astra` **X09 — Слишком быстрые первые ранги**
  - Замер A15.03: первый апгрейд доступен сразу ($37,50 из $150), ранг 3 — за 14 нажатий, Junior — за 56. Цели GDD §7: апгрейд 5–15 минут, Junior 15–30.
    Решить вместе с A15.06, менять ли стартовые деньги, пороги XP и награды курсов.
  - **Приёмка:** новые числа сначала в GDD, затем в каталогах; повторены стратегии A15.02 и замер A15.03, отметки попадают в цели.
  - **Сделано 23.12.2026:** старт $20, новые пороги XP и турниров (GDD §7). Стратегии повторены без тупиков, Junior — 113 нажатий, первая деталь — 57.
    EditMode 903/903, PlayMode 58 из 96 прошли; осталось прогнать `SessionShellSceneTests` (38): прогон прервало окно лицензии Unity.
- [ ] `Opus / Astra` **X10 — Долгая смена почти без энергии**
  - Работа 4 часа стоит 32 энергии, но доступна при 15: недостающее не списывается, и смена выходит дешевле. Решить правило, сначала GDD §3.
  - **Приёмка:** тест на границе энергии проходит для смен 1, 2 и 4 часа; игрок не попадает в тупик; повторён прогон баланса.

## Рабочие правила для Codex

1. Прочитать `AGENTS.md`, GDD и этот backlog; проверить фактическую структуру проекта и UnityTemplates.
2. Выбрать один ID, проверить входные эпики и существующий код; сформулировать изменяемые файлы и минимальный результат. Не реализовывать соседние задачи без необходимости.
3. Реализовать задачу и тесты обычного пути, отказа и границ. Новые контентные данные валидировать; не добавлять чужие ассеты или неутверждённые SDK.
4. Запустить релевантные проверки; в отчёте указать ID, изменения, команды и результаты тестов, блокеры. `[x]` только после выполнения критерия приёмки. Для исследования результатом является проверяемый отчёт, а не обязательный код.
5. Дефекты P0/P1 в релизных gates — критичность дефекта, а не приоритет roadmap. Не начинать B до A4, D до C6. В D не создавать все эпохи до готовности пилота D1. В C реализовать найм и смену профессии внутри одной жизни; в D адаптировать рынок к каждой эпохе. Случайная эпоха при обычной новой игре — default, ручной выбор только при отключении настройки; продолжение жизни не рандомизируется.

**Definition of Done:** проект компилируется, тесты проходят, лог не содержит новых ошибок, UI локализован, сейвы читаются или мигрируют, данные валидны, зависимости документированы. Релизные задачи требуют реально собранный и проверенный артефакт. Фактические сроки и размер задач оцениваются после осмотра репозитория.

### Архитектурный контракт

`Assets/_Project/Gameplay` — чистый C#, `Application` — команды/запросы/порты, `Infrastructure` — адаптеры, `Presentation` — UI Toolkit, `Bootstrap` — RD.DependencyInjection. Остальные каталоги: Content, Art, Audio, UI, Scenes, Settings, Editor, Tests; reusable UnityTemplates в Packages. Не вводить Domain, ECS, глобальный EventBus или сервер без ADR. Presentation → Application → Gameplay; Infrastructure реализует порты; Bootstrap связывает слои. Для D расширения World, Eras, Technology, Legacy, Content/Eras — только внутри согласованных папок, без нового верхнего слоя.

### Зависимости и gates

- A00–A16: A4 завершается после A15/A16. A07.08 и A09.07 окончательно проверяются после A12 и A08/A09; каркасы тестов допустимы раньше. B11 завершает B; C6 после C4/C5; C5 может идти параллельно C3/C4.
- D0: D01–D07 после C6. Новые задачи C01 выполняются до выпуска C2–C8; новые D05/D07 до D08, задачи занятости каждого пакета до его gate. D1: D08, каменный век + уже существующий modern. D2: D09–D12; D3: D13–D16; D4: D17–D18. После D08 пакеты технически независимы, выпускать по одному; рекомендуемый порядок D2→D3→D4 можно изменить по обратной связи. D19 можно прототипировать после D08, но полная приёмка D5 требует всех заявленных пакетов. D20 завершает D5.
- Зависимость означает готовность используемого API и данных, не обязательно всех сквозных тестов. Gate проверяет весь этап. Исторические пакеты не изменяют Classic и не требуют их реализации для первой публикации.
- Неизвестные точные механики оригинала изучаются в A00; формулы и исторические рамки — проектные предложения. Версия Unity, точные reusable модули, расположение Docs, название и условия площадок проверяются отдельно.

## Карта эпиков

| ID / этап | Эпик | Задач |
| --- | --- | ---: |
| A00 / A0 | Референс и границы Classic | 6 |
| A01 / A0 | Каркас Unity и архитектура | 8 |
| A02 / A1 | Данные и контентный конвейер | 8 |
| A03 / A1 | Состояние персонажа и время | 8 |
| A04 / A1 | Действия и кошелёк | 8 |
| A05 / A1 | Сохранения и сессия | 8 |
| A06 / A2 | Оболочка и профиль | 8 |
| A07 / A2 | Карьера и подработки Classic | 8 |
| A08 / A2 | ПК, программы и покупки | 8 |
| A09 / A2 | Курсы и образование | 7 |
| A10 / A3 | Банк и периодические расчёты | 7 |
| A11 / A3 | Еда, отдых, развлечения | 7 |
| A12 / A3 | Турниры и правовая репутация | 8 |
| A13 / A3 | Жильё и транспорт | 8 |
| A14 / A3 | Пассивный бизнес и корпорация | 8 |
| A15 / A4 | Баланс и наполнение Classic | 7 |
| A16 / A4 | Локализация, UX и выпуск Classic | 8 |
| B01 / B1 | Навыки, специализации и перки | 8 |
| B02 / B1 | Вакансии, найм и карьера | 8 |
| B03 / B1 | Продвинутый фриланс | 8 |
| B04 / B1 | Потребности, расписание, репутация | 7 |
| B05 / B2 | Собственные продукты | 8 |
| B06 / B2 | Рынок, новости и игровые технологии | 7 |
| B07 / B2 | События и цепочки решений | 7 |
| B08 / B2 | Студия и сотрудники | 8 |
| B09 / B3 | Контент, достижения и релизный UX | 8 |
| B10 / B3 | Монетизация и аналитика | 11 |
| B11 / B3 | Публикация и решение по Steam | 8 |
| C01 / C1 | Общая модель профессий и миграция | 15 |
| C02 / C1 | Creator Update | 7 |
| C03 / C2 | Design Update | 7 |
| C04 / C3 | Смежные IT и AI | 7 |
| C05 / C4 | Профессии вне IT | 9 |
| C06 / C5 | Новая жизнь и метапрогрессия | 7 |
| C07 / C5 | Социальные связи и мир | 7 |
| C08 / C6 | Расширенная экономика и долгосрочная поддержка | 7 |
| D01 / D0 | Контракт эпох и режимов | 10 |
| D02 / D0 | Контент-пакеты и валидаторы | 10 |
| D03 / D0 | Календарь, мир и ресурсы | 10 |
| D04 / D0 | Экономические модели и быт | 10 |
| D05 / D0 | Технологии и эволюция профессий | 14 |
| D06 / D0 | Мировые события и новости эпох | 12 |
| D07 / D0 | Сохранения, выбор эпохи и UI | 20 |
| D08 / D1 | Каменный век — пилот Ages | 12 |
| D09 / D2 | Раннее земледелие | 11 |
| D10 / D2 | Ранние металлы и города | 11 |
| D11 / D2 | Античный городской мир | 11 |
| D12 / D2 | Средневековый мир | 11 |
| D13 / D3 | Раннее Новое время | 11 |
| D14 / D3 | Индустриальная эпоха | 11 |
| D15 / D3 | Ранний XX век | 11 |
| D16 / D3 | Ранняя цифровая эпоха | 11 |
| D17 / D4 | Ближнее будущее | 11 |
| D18 / D4 | Далёкое будущее | 11 |
| D19 / D5 | Хроника, наследие и переход эпох | 12 |
| D20 / D5 | Интеграция, баланс и выпуск Ages | 14 |

---

# Часть A–C — исходный backlog

## A00 — Референс и границы Classic

*A0   /   A00   /   CLASSIC • P0*

Вход:  —  |  Область: Документация

Результат эпика:  Зафиксирован объём аналога; неизвестные параметры не выдаются за оригинальные.

- [x] **A00.01 — Инвентаризация референса**
  - Сопоставить скриншот и архивные описания с перечнем функций GDD §1; отметить источник каждой механики.
  - **Приёмка:** REFERENCE.md содержит матрицу «подтверждено / предположение / неизвестно» по всем шести вкладкам.

- [x] **A00.02 — Проверка доступной версии**
  - При наличии законно доступной копии записать переходы, требования и результаты действий; иначе отметить недоступность.
  - **Приёмка:** Есть таблица наблюдений либо явно указан блокер; никаких чужих ассетов или кода в проекте.

- [x] **A00.03 — Фиксация отличий**
  - Описать свои валюту, шкалы сытости/энергии и пошаговое время; согласовать расхождения с наблюдениями.
  - **Приёмка:** Каждое отличие имеет причину и ссылку на раздел GDD.

- [x] **A00.04 — Матрица полноты Classic**
  - Перечислить 10 рангов, 21 заказ, 9 бизнесов, 10 машин, 10 жилья, 4 образования, банк, ПК, ПО, турнир.
  - **Приёмка:** Для каждой функции указан будущий эпик и способ проверки.

- [x] **A00.05 — Правила использования контента**
  - Задать собственные тексты, названия, иконки и лицензии.
  - **Приёмка:** В реестре ассетов записаны происхождение и условия использования; чужой APK не включён.

- [x] **A00.06 — Зафиксировать порядок реализации**
  - Создать план A0–A4 с блокировкой расширений B до приёмки A4.
  - **Приёмка:** AGENTS.md запрещает начинать B при незакрытом A4 и D до завершения C6 и требует проверяемый результат каждой задачи.


## A01 — Каркас Unity и архитектура

*A0   /   A01   /   CLASSIC • P0*

Вход:  A00  |  Область: Assets/_Project; Packages

Результат эпика:  Пустой проект собирается, направление зависимостей проверено.

- [x] **A01.01 — Настройка репозитория**
  - Выбрать поддерживаемую версию Unity по текущим проектам, закрепить Editor и пакеты; настроить Git и ignore.
  - **Приёмка:** После чистого clone проект открывается без ошибок; Library и сборки не отслеживаются.

- [x] **A01.02 — Структура Assets**
  - Создать Gameplay, Application, Infrastructure, Presentation, Bootstrap, Content, Art, Audio, UI, Scenes, Settings, Editor, Tests согласно GDD §12.
  - **Приёмка:** Нет отдельного Domain; скелет и назначение папок записаны в PROJECT_STRUCTURE.md.

- [x] **A01.03 — Ассембли слоёв**
  - Создать asmdef на уровне основных слоёв и тестов; Gameplay без UnityEngine.
  - **Приёмка:** Компиляция проходит, тест зависимостей запрещает ссылки Gameplay на SDK/UI.

- [x] **A01.04 — Аудит UnityTemplates**
  - Проверить доступные версии CSV, Localization, Save/Load, Tutorial, Tween, Input, Pause и Web/Android совместимость.
  - **Приёмка:** Таблица модулей с решением reuse/adapt/omit, версиями и причинами; нет выдуманных API.

- [x] **A01.05 — Composition Root**
  - Настроить RD.DependencyInjection в Bootstrap; зарегистрировать сервисы сессионного состояния и порты.
  - **Приёмка:** Запуск Main сцены создаёт одну сессию; повторный запуск не дублирует подписки.

- [x] **A01.06 — Документация кода**
  - Создать ARCHITECTURE.md, CODING_GUIDELINES.md, SIMULATION.md; уточнить правила AGENTS.md.
  - **Приёмка:** Описаны зависимости, владение состоянием, обработка ошибок, тесты и команды сборки.

- [ ] `Sonnet / Sol` **A01.07 — Проверка UI Toolkit**
  - Сделать минимальный экран с кнопкой, списком и текстом для Android, Web и Windows.
  - **Приёмка:** На реальных тестовых сборках работают прокрутка, touch и мышь; проблемы записаны.
  - **Решение (23.12.2026):** достаточно сборки Windows, Web в браузере и Android в эмуляторе. Если телефон подключён, проверить и на нём; если нет, записать «на устройстве не проверено».

- [x] **A01.08 — Автоматизация базовых проверок**
  - Добавить команды запуска EditMode/PlayMode и сборки в batchmode; предусмотреть журнал ошибок.
  - **Приёмка:** Команды воспроизводимы на чистом проекте и возвращают ненулевой код при сбое.


## A02 — Данные и контентный конвейер

*A1   /   A02   /   CLASSIC • P0*

Вход:  A01  |  Область: Content; Infrastructure/Content; Editor

Результат эпика:  Каталоги загружаются и проходят проверку до запуска игры.

- [x] **A02.01 — Стабильные идентификаторы**
  - Определить соглашение ID для actions, careers, items, courses, businesses, localization.
  - **Приёмка:** Переименование отображаемой строки не меняет ID и сохранение.

- [x] **A02.02 — Типизированные определения**
  - Создать определения действий, требований, эффектов и каталогов A с неизменяемыми runtime-данными.
  - **Приёмка:** Некорректные ссылки не попадают в runtime; UI не изменяет определения.

- [x] **A02.03 — Импорт плоских таблиц**
  - Подключить подходящий CSV-модуль; создать шаблоны и примеры строк.
  - **Приёмка:** Импорт корректно читает UTF-8, кавычки, разделители и числовые поля независимо от локали.

- [x] **A02.04 — Вложенные данные**
  - Выбрать JSON или ScriptableObject для составных требований и пресетов ПК.
  - **Приёмка:** Экспорт/импорт сохраняет все вложенные значения; ошибочная структура даёт понятный отчёт.

- [x] **A02.05 — Валидатор каталогов**
  - Проверять дубликаты ID, ссылки, отрицательные цены, длительности и диапазоны.
  - **Приёмка:** Тестовые повреждённые записи отклоняются с ID и именем поля.

- [x] **A02.06 — Валидатор графа прогрессии**
  - Проверять недостижимые требования и циклы курсов, рангов, оборудования.
  - **Приёмка:** Намеренно созданная циклическая блокировка обнаружена до запуска.

- [x] **A02.07 — Версии контента**
  - Ввести contentVersion и отчёт изменений ID; отделить баланс от исходников.
  - **Приёмка:** Изменение цены не требует изменения кода; удалённый ID отмечается как миграция.

- [x] **A02.08 — Editor-инструмент**
  - Добавить команду импорта и общей валидации перед сборкой.
  - **Приёмка:** Ошибка каталога останавливает сборку, отчёт показывает путь и строку.


## A03 — Состояние персонажа и время

*A1   /   A03   /   CLASSIC • P0*

Вход:  A02  |  Область: Gameplay/Characters; Time; Simulation

Результат эпика:  Чистая модель воспроизводима без сцены Unity.

- [x] **A03.01 — Начальное состояние**
  - Создать CharacterState: $150, 0 XP, карма 0, сытость 80, энергия 85; день 1 08:00.
  - **Приёмка:** Новая игра получает значения GDD §3 из конфигурации, а не из UI.

- [x] **A03.02 — Игровые часы**
  - Хранить целые минуты, вычислять день, час и игровые месяцы; зафиксировать календарь.
  - **Приёмка:** Переход через полночь и несколько месяцев выдаёт корректные границы периода.

- [x] **A03.03 — Сытость**
  - Уменьшать на 3 пункта/час с дробным остатком и ограничением 0–100.
  - **Приёмка:** Два действия по 30 мин эквивалентны одному часу; дробный остаток сохраняется.

- [x] **A03.04 — Энергия**
  - Применять стоимость работы/учёбы и восстановление; ограничить 0–100.
  - **Приёмка:** Отдых не переполняет шкалу; действие с недостаточной энергией не выполняется.

- [x] **A03.05 — IT-опыт**
  - Хранить неотрицательный накопительный XP, единый расчёт наград.
  - **Приёмка:** Отрицательная награда отвергается; большие значения не переполняют тип.

- [x] **A03.06 — Карма и статус**
  - Реализовать диапазон −100…100 и пять статусов GDD.
  - **Приёмка:** Тесты проверяют границы −30, −1, 0, 29, 30, 69, 70.

- [x] **A03.07 — Требования к состоянию**
  - Блокировать тяжёлую работу при сытости ниже 20 или энергии ниже 15.
  - **Приёмка:** На граничных значениях поведение однозначно; базовая помощь остаётся доступной.

- [x] **A03.08 — Случайность и журнал**
  - Создать seed/RNG state и простой журнал результатов команд.
  - **Приёмка:** Одинаковые seed и команды дают одинаковые результаты; UI не потребляет игровой RNG.


## A04 — Действия и кошелёк

*A1   /   A04   /   CLASSIC • P0*

Вход:  A03  |  Область: Gameplay/Actions; Economy; Application/Commands

Результат эпика:  Один цикл работа → еда → сон → обучение выполняется атомарно.

- [x] **A04.01 — Денежный тип**
  - Хранить деньги целыми центами, определить округление и безопасную арифметику.
  - **Приёмка:** Нельзя создать отрицательный остаток или потерять цент при серии покупок.

- [x] **A04.02 — Проверка требований**
  - Реализовать проверки XP, денег, состояния, предметов, курсов и ранга с причиной отказа.
  - **Приёмка:** Недоступная команда возвращает код причины без изменения состояния.

- [x] **A04.03 — Обработчик действий**
  - Определить команду по actionId и длительности; применять эффекты в порядке GDD §7.
  - **Приёмка:** Успешная команда меняет время и ресурсы один раз; отрицательное время отвергается.

- [x] **A04.04 — Атомарность**
  - Подготовить изменения до commit, откатывать неуспешную команду.
  - **Приёмка:** Искусственная ошибка в эффекте не списывает деньги и не продвигает часы.

- [x] **A04.05 — Защита от повторов**
  - Добавить идентификатор операции и блокировку повторного запуска из UI.
  - **Приёмка:** Двойной tap или повтор команды не начисляет двойную награду.

- [x] **A04.06 — Формула дохода**
  - Вынести множители ПК, навыков и состояния; ограничить суммарный множитель 2,0.
  - **Приёмка:** Тесты на минимум/максимум и округление совпадают с GDD; в A навык — базовый модификатор.

- [x] **A04.07 — Первые шесть действий**
  - Наполнить заказ $12, учёбу, еду $5, отдых, сон, развлечение значениями GDD §3.
  - **Приёмка:** Вертикальный тест подтверждает стоимость, XP, время и изменение потребностей.

- [x] **A04.08 — Запросы для UI**
  - Возвращать read-only snapshot, список действий и прогноз результата.
  - **Приёмка:** UI не вычисляет деньги/XP самостоятельно; прогноз совпадает с commit без случайного эффекта.


## A05 — Сохранения и сессия

*A1   /   A05   /   CLASSIC • P0*

Вход:  A04  |  Область: Application/Sessions; Infrastructure/Persistence

Результат эпика:  Игровой прогресс переживает перезапуск, сбой записи и обновление.

- [x] **A05.01 — DTO сохранения**
  - Описать SaveData с schemaVersion, contentVersion, seed/RNG, clock, character, wallet и данными A.
  - **Приёмка:** Round-trip сохраняет все поля, включая остаток сытости; формат не зависит от MonoBehaviour.

- [x] **A05.02 — Порт сохранений**
  - Определить операции load/save/backup/delete и результат ошибки.
  - **Приёмка:** In-memory адаптер тестируется отдельно от платформенных файлов.

- [x] **A05.03 — Атомарная запись**
  - Реализовать запись во временное место и замену основного файла на поддерживаемых платформах.
  - **Приёмка:** Прерванная запись оставляет последний целый сейв; резерв не уничтожается.

- [x] **A05.04 — Восстановление**
  - Проверять схему и данные при чтении; предложить резерв при повреждении.
  - **Приёмка:** Повреждённый JSON не вызывает бесконечного старта и не стирается без подтверждения.

- [x] **A05.05 — Автосохранение**
  - Сохранять после успешной команды; определить поведение при ошибке записи.
  - **Приёмка:** Игрок видит предупреждение, повтор save не дублирует награду; неуспешная команда не записана.

- [x] **A05.06 — Web-адаптер**
  - Подключить браузерное хранилище и проверяемое подтверждение записи.
  - **Приёмка:** Reload после подтверждённой записи восстанавливает состояние; quota/error отображается.

- [x] **A05.07 — Миграции**
  - Ввести цепочку schemaVersion N→N+1, тестовые фикстуры старых сейвов.
  - **Приёмка:** Миграция идемпотентна на актуальной версии, неизвестная новая версия не перезаписывается.

- [x] **A05.08 — Управление сессией**
  - Создать New/Continue/Reset с подтверждением сброса и корректной выгрузкой подписок.
  - **Приёмка:** Новая игра начинается с заданных параметров; Continue не повторяет месячные начисления.


## A06 — Оболочка и профиль

*A2   /   A06   /   CLASSIC • P0*

Вход:  A05  |  Область: Presentation/UI; Screens; Navigation; UI

Результат эпика:  Шесть вкладок и рабочий вертикальный срез доступны игроку.

- [x] **A06.01 — UI-токены**
  - Определить графитово-синюю палитру, акценты, типографику, отступы и состояния элементов.
  - **Приёмка:** Общие USS-токены применяются на всех экранах; предупреждения имеют текст/иконку.

- [x] **A06.02 — Корневой layout**
  - Создать верхнюю панель денег/времени, область контента и шесть вкладок из GDD.
  - **Приёмка:** Переходы не меняют игровое время; активная вкладка выделена.

- [x] **A06.03 — Адаптивная навигация**
  - На телефоне компактная горизонтальная навигация под фиксированной верхней панелью, на широком экране боковая; выбрать breakpoint тестами.
  - **Приёмка:** При изменении размера активный экран и состояние сохраняются.

- [x] **A06.04 — Профиль**
  - Показать XP, ранг, карму/статус, деньги, сытость и энергию.
  - **Приёмка:** После команды все значения обновляются из одного snapshot; шкалы не выходят за пределы.

- [x] **A06.05 — Карточка действия**
  - Создать общую карточку с временем, ценой/доходом, эффектами, требованиями и причиной блокировки.
  - **Приёмка:** Недоступная кнопка объясняет условие; доступная выполняет одну команду.

- [x] **A06.06 — Обратная связь**
  - Отображать изменения денег/XP, toast ошибок и короткую анимацию.
  - **Приёмка:** Быстрые последовательные действия не оставляют устаревшие значения и не блокируют ввод.

- [x] **A06.07 — Меню и настройки**
  - Добавить Continue/New Game, язык, звук, вибрацию и подтверждение сброса.
  - **Приёмка:** Настройки сохраняются отдельно; сброс игры не сбрасывает язык.

- [x] **A06.08 — Вертикальный срез**
  - Связать профиль с работой, учёбой, едой, сном, разовым апгрейдом ПК и сохранением.
  - **Приёмка:** Новый игрок зарабатывает и покупает `classic.preset.2` за 25 000 центов, повторная/недоступная покупка не меняет состояние, выполняет учёбу, еду и сон, затем после закрытия и Continue получает тот же снимок, включая рейтинг ПК.


## A07 — Карьера и подработки Classic

*A2   /   A07   /   CLASSIC • P0*

Вход:  A06  |  Область: Gameplay/Careers; Content/Catalogs; Screens

Результат эпика:  Десять рангов и 21 подработка доступны по условиям.

- [x] **A07.01 — Каталог рангов**
  - Внести десять ступеней от Новичка до IT Expert, XP 0…12 000 и оплату $8…200/ч.
  - **Приёмка:** Все пороги и требования сверены с GDD §4, включая ПК 4 и турнир для Expert.

- [x] **A07.02 — Повышение**
  - Реализовать отдельную команду повышения с требованиями XP, ПК, образования, кармы.
  - **Приёмка:** Нельзя перескочить закрытый ранг; неуспешное повышение не расходует ресурсы.

- [x] **A07.03 — Рабочие блоки**
  - Добавить 1/2/4 часа работы с оплатой сразу, расходом состояния и XP.
  - **Приёмка:** Выплата зависит от выбранного ранга и длительности; блок с недостатком ресурсов отказан до commit.

- [x] **A07.04 — Каталог заказов I**
  - Создать семь ранних заказов GDD §4: ввод данных, настройка ПК, установка ПО, файлы, обновление, таблица, скрипт.
  - **Приёмка:** Все 7 доступны по достижимым условиям; заданы деньги, XP, время и энергия.

- [x] **A07.05 — Каталог заказов II**
  - Создать семь средних заказов: багфикс, сайт, бот, тестирование, БД, модуль, сервер.
  - **Приёмка:** Нужные ПО/курсы/ПК реально открывают заказы; все 7 выполняются тестовым персонажем.

- [x] **A07.06 — Каталог заказов III**
  - Создать семь поздних заказов: API, оптимизация, интеграция, аудит, миграция, прототип, консультация.
  - **Приёмка:** Все 21 ID уникальны; задания описаны как игровая абстракция.

- [x] **A07.07 — Экран работы**
  - Показать текущий ранг, следующее повышение и список заказов; добавить фильтр доступности.
  - **Приёмка:** Карьера доступна за 1–2 нажатия с профиля; требования видны до выполнения.

- [x] **A07.08 — Тест прогрессии**
  - Проверить путь от ранга 1 до 10 с реальными курсами, покупками и турниром.
  - **Приёмка:** Нет недостижимых условий; тест не выдаёт XP или деньги через debug-команды.


## A08 — ПК, программы и покупки

*A2   /   A08   /   CLASSIC • P0*

Вход:  A07  |  Область: Gameplay/Equipment; Inventory; Content; Screens

Результат эпика:  Апгрейды дают измеримый эффект и открывают задания.

- [x] **A08.01 — Модель слотов**
  - Добавить CPU, GPU, RAM, SSD, монитор и интернет; один активный предмет на слот.
  - **Приёмка:** Предмет другого слота не экипируется; повторная покупка не дублирует бонус.

- [x] **A08.02 — Каталог компонентов**
  - Заполнить 4–6 уровней каждого из шести слотов с ценами и рейтингом.
  - **Приёмка:** 24–36 записей валидны; последовательность апгрейдов достижима.

- [x] **A08.03 — Рейтинг ПК**
  - Задать веса слотов и расчёт рейтинга; привязать к требованиям и множителю дохода.
  - **Приёмка:** Замена компонента меняет рейтинг предсказуемо, множитель не выше 1,5.

- [x] **A08.04 — Комплекты ПК**
  - Внести Старый, Офисный, Рабочий, Workstation, Pro Workstation с целевыми рейтингами 10/25/50/85/120.
  - **Приёмка:** Пресет заменяет слоты атомарно и не добавляет бонус поверх них.

- [x] **A08.05 — Покупка и продажа**
  - Списывать стоимость, заменять предмет; продажа старого — 40% исходной цены.
  - **Приёмка:** Покупка при недостатке денег не меняет инвентарь; цикл купил/продал убыточен.

- [x] **A08.06 — Каталог ПО**
  - Добавить IDE, редактор, тестирование, графику и серверный набор; однократная лицензия.
  - **Приёмка:** Каждая категория открывает минимум одно действие; повторная покупка заблокирована.

- [x] **A08.07 — Экран компьютера**
  - Показать слоты, рейтинг, сравнение текущего и нового предмета, цену и чистую стоимость.
  - **Приёмка:** Прогноз покупки совпадает с изменением рейтинга и кошелька.

- [x] **A08.08 — Экран программ**
  - Показать купленное ПО, доступность и связанные заказы.
  - **Приёмка:** После покупки карточка обновляется; сохранение восстанавливает лицензии.


## A09 — Курсы и образование

*A2   /   A09   /   CLASSIC • P0*

Вход:  A08  |  Область: Gameplay/Education; Content; Screens

Результат эпика:  Четыре образования и минимум десять курсов участвуют в рангах.

- [x] **A09.01 — Каталог образования**
  - Добавить самоучку, техникум, бакалавриат, магистратуру с ценой и длительностью.
  - **Приёмка:** Уровни не пропускаются в обход требований; стартовое образование явно определено.

- [x] **A09.02 — Каталог курсов**
  - Внести основы, C#, C++, Python, JS, SQL, алгоритмы, сети, тестирование, управление.
  - **Приёмка:** Минимум 10 записей; требования рангов используют существующие ID.

- [x] **A09.03 — Покупка курса**
  - Хранить купленные курсы отдельно от завершённых; списать оплату единожды.
  - **Приёмка:** Двойной tap и перезагрузка не списывают цену повторно.

- [x] **A09.04 — Учебные блоки**
  - Хранить остаток минут, расход энергии, начислять обычный XP по правилам.
  - **Приёмка:** Последний блок не превышает остаток; прогресс переживает reload.

- [x] **A09.05 — Завершение курса**
  - Выдать разовую награду и флаг квалификации; открыть связанные ранги/заказы.
  - **Приёмка:** Повторное завершение не выдаёт награду; повышение становится доступно.

- [x] **A09.06 — Экран обучения**
  - Показать образование, курсы, фильтры купленных/доступных, прогресс и требования.
  - **Приёмка:** Из карточки можно продолжить обучение; игрок видит, зачем нужен курс.

- [x] **A09.07 — Связь с карьерой**
  - Проверить соответствие «основы», «язык 1/2», «курс 2», «управление» конкретным ID.
  - **Приёмка:** Все 10 рангов проходимы; неоднозначные требования описаны в баланс-файле.


## A10 — Банк и периодические расчёты

*A3   /   A10   /   CLASSIC • P0*

Вход:  A05  |  Область: Gameplay/Economy; Simulation; Screens

Результат эпика:  Депозит и месячные начисления не допускают повторной выплаты.

- [x] **A10.01 — Модель счёта**
  - Создать отдельный кошелёк и депозит, хранить минимальный остаток текущего месяца.
  - **Приёмка:** Оба счёта неотрицательны; снятие уменьшает зафиксированный минимум.

- [x] **A10.02 — Переводы**
  - Реализовать внесение/снятие суммы и «всё», валидацию ввода в центах.
  - **Приёмка:** Сумма двух счетов при переводе неизменна; неверный ввод отвергается.

- [x] **A10.03 — Месячный процент**
  - Начислять 0,5% минимального остатка, максимум $1000 за месяц.
  - **Приёмка:** Повтор перевода и повторная загрузка не увеличивают выплату; нулевой минимум даёт ноль.

- [x] **A10.04 — Планировщик периодов**
  - Обрабатывать границы суток/месяцев при длинных действиях в хронологическом порядке.
  - **Приёмка:** При пересечении 3 месяцев каждое начисление происходит ровно один раз.

- [x] **A10.05 — Журнал финансов**
  - Записывать тип, сумму, время и ID операции; отображать движение денег.
  - **Приёмка:** Изменение баланса объяснимо по записям; старый журнал ограничен по размеру.

- [x] **A10.06 — Экран банка**
  - Показать баланс, депозит, текущий минимум, прогноз процента, дату начисления.
  - **Приёмка:** Прогноз учитывает лимит и корректно меняется после снятия.

- [x] **A10.07 — Тесты периодов**
  - Проверить сохранение на границе месяца, перенос нескольких периодов, пустой и крупный депозит.
  - **Приёмка:** Фикстуры подтверждают отсутствие удвоенных начислений и переполнений.


## A11 — Еда, отдых, развлечения

*A3   /   A11   /   CLASSIC • P0*

Вход:  A06  |  Область: Gameplay/Characters; Actions; Content; Screens

Результат эпика:  Восстановление доступно всегда, даже при нулевом кошельке.

- [x] **A11.01 — Каталог еды**
  - Создать 8 блюд с ценой, временем и восстановлением сытости.
  - **Приёмка:** Дешёвая еда доступна в ранней игре; все значения находятся в каталоге.

- [x] **A11.02 — Каталог отдыха**
  - Создать 6 способов отдыха, включая бесплатные отдых и сон.
  - **Приёмка:** Минимум один способ доступен при энергии 0 и деньгах 0.

- [x] **A11.03 — Развлечения**
  - Добавить игры, прогулку, кино, юмор как отдельные действия; в A только эффекты энергии.
  - **Приёмка:** Нет скрытого настроения до B; тексты оригинальные и локализованы.

- [x] **A11.04 — Аварийная помощь**
  - При нужде разрешить бесплатную еду +15 за 60 минут.
  - **Приёмка:** Из состояния 0 денег/0 сытости/0 энергии можно вернуться к работе без рекламы.

- [x] **A11.05 — Экраны отдыха**
  - Список еды и отдыха с ценой, временем и ожидаемым восстановлением.
  - **Приёмка:** Игрок видит реальный эффект с учётом расхода времени; недоступные покупки объяснены.

- [x] **A11.06 — Быстрые действия профиля**
  - Добавить доступ к еде и сну без перехода по нескольким меню.
  - **Приёмка:** Из профиля восстановление выполняется максимум за два нажатия.

- [x] **A11.07 — Проверка потребностей**
  - Прогнать действия на границах 0, 15, 20, 100 и длинный сон.
  - **Приёмка:** Нет отрицательных значений, неожиданного переполнения или необратимого тупика.


## A12 — Турниры и правовая репутация

*A3   /   A12   /   CLASSIC • P0*

Вход:  A09; A10  |  Область: Gameplay/Careers; Content; Screens

Результат эпика:  Турнирная победа открывает Expert; карма имеет понятные последствия.

- [x] **A12.01 — Банк вопросов**
  - Создать минимум 30 оригинальных IT-вопросов с 3 сложностями и объяснениями.
  - **Приёмка:** У каждого ровно один правильный ответ, стабильный ID и локализация EN/UK/RU.

- [x] **A12.02 — Генератор турнира**
  - Выбирать 5 разных вопросов нужной сложности по seed.
  - **Приёмка:** Одинаковый seed воспроизводит набор; отсутствуют дубликаты.

- [x] **A12.03 — Прохождение турнира**
  - Реализовать ответы, результат 4/5 для победы, награду XP/деньги.
  - **Приёмка:** 3/5 не даёт победу; 4/5 фиксирует требование ранга Expert.

- [x] **A12.04 — Cooldown**
  - Наградной повтор раз в 7 игровых дней; тренировка без выплат.
  - **Приёмка:** Перезагрузка и тренировка не сбрасывают ограничение; награда выдаётся один раз.

- [x] **A12.05 — Репутационные эффекты**
  - Добавить конфигурируемые изменения кармы через честные/сомнительные игровые решения.
  - **Приёмка:** Карма влияет на заданные требования; реальные инструкции нарушения закона отсутствуют.

- [x] **A12.06 — Интерфейс турнира**
  - Показать вопрос, прогресс, результат, награду и время до следующего турнира.
  - **Приёмка:** Выход или возврат не даёт повторной выплаты; причина блокировки видна.

- [x] **A12.07 — Сохранение турнира**
  - Сохранять результат, cooldown и активную попытку либо явно отменять её без выплаты.
  - **Приёмка:** Закрытие игры во время турнира не выдаёт награду и не ломает следующий запуск.

- [x] **A12.08 — Долговечность идемпотентности наград**
  - Не связывать защиту повторной выдачи награды с ограниченной длиной финансового журнала.
  - **Приёмка:** Повтор успешной команды с тем же `operationId` после перезапуска и более 256 последующих финансовых операций не выдаёт награду повторно; старые сохранения мигрируют.


## A13 — Жильё и транспорт

*A3   /   A13   /   CLASSIC • P0*

Вход:  A10; A11  |  Область: Gameplay/Inventory; Economy; Content; Screens

Результат эпика:  Десять видов жилья и десять машин/транспорта включены в цикл.

- [x] **A13.01 — Каталог жилья**
  - Внести все 10 позиций GDD §6 от комнаты у семьи до особняка; отделить аренду от покупки.
  - **Приёмка:** Цены/тип владения соответствуют стартовому балансу GDD; бесплатный вариант доступен.

- [x] **A13.02 — Аренда**
  - Хранить активное жильё, дату оплаты, месячные обязательства и смену адреса.
  - **Приёмка:** Неоплата переводит в базовое жильё; кошелёк не уходит в минус.

- [x] **A13.03 — Покупка недвижимости**
  - Владение и активное жильё хранить отдельно; подтверждать крупную покупку.
  - **Приёмка:** Нельзя купить дважды один уникальный объект; отмена не списывает деньги.

- [x] **A13.04 — Комфорт**
  - Задать влияние жилья на отдых, ограничить бонусы.
  - **Приёмка:** Улучшение жилья сокращает рутину; бонус не применяется дважды.

- [x] **A13.05 — Каталог транспорта**
  - Добавить 10 позиций от велосипеда до коллекционного автомобиля с ценой и эффектом.
  - **Приёмка:** Все 10 имеют уникальные ID; активен один транспорт.

- [x] **A13.06 — Эффект транспорта**
  - Сокращать время только действий с поездкой, задать минимальную длительность.
  - **Приёмка:** Сон и удалённая работа не ускоряются транспортом; время положительно.

- [x] **A13.07 — Продажа и обслуживание**
  - Реализовать собственные коэффициенты продажи и расходы в конфиге.
  - **Приёмка:** Цикл покупки/продажи не прибыльный; месячные расходы начисляются один раз.

- [x] **A13.08 — Интерфейс имущества**
  - Показать владение, активный предмет, ежемесячные расходы и сравнение.
  - **Приёмка:** После смены жилья/транспорта эффект и финансовый прогноз обновлены.


## A14 — Пассивный бизнес и корпорация

*A3   /   A14   /   CLASSIC • P0*

Вход:  A13; A12  |  Область: Gameplay/Business; Economy; Screens

Результат эпика:  Девять бизнесов, улучшения и цель корпорации доступны без серверов.

- [x] **A14.01 — Каталог бизнеса**
  - Внести ремонт ПК, интернет-магазин, веб-студию, хостинг, агентство, игровую студию, SaaS, техфирму, дата-центр.
  - **Приёмка:** 9 записей, цены $1k…$500k и условия открытия по GDD §6.

- [x] **A14.02 — Приобретение**
  - Создать BusinessState с ID, уровнем, владельцем и моментом приобретения.
  - **Приёмка:** Покупка списывает цену один раз; владение сохраняется.

- [x] **A14.03 — Доход и расходы**
  - Настроить периодические начисления с целевой чистой доходностью 3–7% в месяц.
  - **Приёмка:** Прогон периода совпадает с отчётом; до покупки доход не начисляется.

- [x] **A14.04 — Апгрейды бизнеса**
  - Добавить ограниченные уровни и стоимость улучшения; описать риск.
  - **Приёмка:** Максимальный уровень блокирует покупку; прибыль ограничена конфигом.

- [x] **A14.05 — Корпорация**
  - Проверять наличие 3 бизнесов и капитал $1 млн; определить состав капитала в SIMULATION.md.
  - **Приёмка:** Команда открытия работает на точной границе; повтор не выдаёт награду.

- [x] **A14.06 — Экран бизнеса**
  - Показать входную цену, доход, расходы, уровень, окупаемость и требования.
  - **Приёмка:** Прогноз учитывает обслуживание; не обещает доход в закрытой игре.

- [x] **A14.07 — Пассивные начисления**
  - Интегрировать бизнес в игровой планировщик; определить порядок банка, аренды и бизнеса.
  - **Приёмка:** Один длинный и несколько коротких периодов дают эквивалентный результат при равных условиях.

- [x] **A14.08 — Проверка поздней игры**
  - Пройти путь до первого бизнеса и корпорации ускоренным тестом без ручного добавления денег.
  - **Приёмка:** Есть отчёт о времени, кликах и доходе; при недостижимости открыт блокирующий балансный дефект.


## A15 — Баланс и наполнение Classic

*A4   /   A15   /   CLASSIC • P0*

Вход:  A14  |  Область: Content/Balance; Tests/Simulation

Результат эпика:  Контент полон; цель 2–4 часа проверена, а не объявлена достигнутой.

- [x] **A15.01 — Аудит количества**
  - Сверить каталоги с матрицей A00: ранги, заказы, бизнесы, машины, жильё, образование, курсы, вопросы, слоты.
  - **Приёмка:** Отчёт показывает фактические числа и отсутствующие записи; нулевые заглушки запрещены.

- [x] **A15.02 — Симулятор стратегий**
  - Реализовать headless runner для работы/курсов/апгрейдов/бизнеса с фиксированными seed.
  - **Приёмка:** Минимум 3 стратегии: работа, подработки, инвестиции; одинаковый seed воспроизводим.

- [x] **A15.03 — Темп первых минут**
  - Измерить первый заказ, еду, ранг и покупку оборудования по GDD §2.
  - **Приёмка:** Ручной тест фиксирует реальные минуты и число нажатий; отклонения заведены задачами.
  - **Решение (23.12.2026):** агент проходит первые минуты сам и записывает нажатия и время; отклонения от GDD §2 заводит задачами. Замер на живом игроке — вместе с отзывами закрытого теста.
  - **Замер 23.12.2026, только главная кнопка:** первый заказ — нажатие 1, курс — 5, ранг 2 — 8, ранг 3 — 14, еда — 18, оборудование — 22,
    Junior — 56, ранг 9 — 433. Отклонения: X08–X10.
  - **Время в игре, автоматические нажатия без пауз на чтение:** первый заказ — 0,5 с, курс — 2,7 с, ранг 2 — 5,3 с, ранг 3 — 9,1 с, еда — 11,5 с,
    оборудование — 14 с, Junior — 35,4 с. Это нижняя граница, а не время живого игрока: до 15 минут из GDD §7 не хватает около 15 с раздумий на каждое нажатие.

- [ ] `Opus / Astra` **A15.04 — Темп поздней игры**
  - Измерить достижение Expert, первого бизнеса и корпорации.
  - **Приёмка:** Цель полного цикла 2–4 часа активной игры проверена; капитал $1 млн не предполагается достижимым без теста.

- [x] **A15.05 — Проверка эксплойтов**
  - Прогнать банк, перепродажу, повтор команд, курсов, турниров и перезапуск.
  - **Приёмка:** Ни один тест не создаёт деньги или XP из повторной операции.

- [ ] `Opus / Astra` **A15.06 — Перебалансировка**
  - Менять XP/цены/доходы пакетно в Content/Balance, вести журнал до/после.
  - **Приёмка:** После правки повторены стратегии; отсутствуют обязательные рекламные ускорители.

- [ ] `Opus / Astra` **A15.07 — Тест новичков**
  - Дать чистую сборку нескольким тестерам без устных подсказок; собрать проблемы.
  - **Приёмка:** Записаны точки непонимания, тупики, реальные сессии и приоритет исправлений.
  - **Решение (23.12.2026):** этап не ждёт тестеров. Opus проходит чистую сборку как новичок, без знания кода, и записывает непонятные места. Живые тестеры — в B11.09; этот прогон отзывом людей не считать.


## A16 — Локализация, UX и выпуск Classic

*A4   /   A16   /   CLASSIC • P0*

Вход:  A15  |  Область: Presentation; Infrastructure/Localization; Tests; Build

Результат эпика:  A4 завершён только после сборок и прохождения полного чек-листа.

- [x] **A16.01 — Таблицы локализации**
  - Вынести UI и контент в EN/UK/RU, подключить существующий модуль после аудита.
  - **Приёмка:** Нет отсутствующих ключей; переключение языка не меняет идентификаторы.

- [ ] `Sonnet / Sol` **A16.02 — Форматирование**
  - Проверить числа, валюту, время, множественные формы и длинные строки.
  - **Приёмка:** Суммы и длительности читаемы во всех языках, не обрезаются.

- [ ] `Sonnet / Sol` **A16.03 — Адаптивность**
  - Проверить portrait, узкий браузер, широкий desktop, safe areas, scroll и масштаб текста.
  - **Приёмка:** Нет перекрытий вкладок, кнопок и диалогов на выбранной матрице разрешений.

- [ ] `Sonnet / Sol` **A16.04 — Ввод и доступность**
  - Настроить keyboard focus, мышь, touch, подписи и различимые состояния.
  - **Приёмка:** Все ключевые действия доступны без распознавания одного только цвета.

- [ ] `Sonnet / Sol` **A16.05 — Обучение игрока**
  - Провести игрока через работу, потребности, апгрейд и банк; дать пропуск/повтор.
  - **Приёмка:** Обучение не выдаёт повторных наград и не блокирует опытного игрока.

- [ ] `Sonnet / Sol` **A16.06 — Регрессия PlayMode**
  - Проверить шесть вкладок, покупки, отказ, сохранение, перезапуск, паузу и двойной tap.
  - **Приёмка:** Все критические сценарии проходят; открытых P0/P1 дефектов нет.

- [ ] `Sonnet / Sol` **A16.07 — Сборки платформ**
  - Собрать Android, Web и Windows; проверить запуск, сохранение и полный цикл.
  - **Приёмка:** Три артефакта имеют одинаковую версию контента; результаты smoke-теста записаны.

- [ ] `Opus / Astra` **A16.08 — Приёмка A4**
  - Сверить матрицу референса, контент, баланс, локализацию, тесты и права ассетов.
  - **Приёмка:** Classic полностью играбелен без рекламы; все блокеры закрыты или изменение GDD явно утверждено. Только затем B.


## B01 — Навыки, специализации и перки

*B1   /   B01   /   PROGRAMMER • P1*

Вход:  A16  |  Область: Gameplay/Skills; Careers; Content

Результат эпика:  Новая IT-прогрессия совместима с Classic.

- [ ] `Opus / Astra` **B01.01 — Миграция Classic → B**
  - Добавить новые поля навыков, перков и профессии; сопоставить завершённые курсы и ранги старым сейвам.
  - **Приёмка:** Сейв A с максимальным рангом и бизнесом загружается без потери имущества, XP и денег.

- [ ] `Sonnet / Sol` **B01.02 — Модель навыков**
  - Хранить XP по навыку, уровни 0–20, кривые роста и условия.
  - **Приёмка:** Переходы уровней воспроизводимы; опыт за работу и учёбу распределяется по каталогу.

- [ ] `Sonnet / Sol` **B01.03 — Каталог навыков**
  - Заполнить 30 профессиональных и общих навыков, включая языки, алгоритмы, английский, переговоры.
  - **Приёмка:** Все 30 имеют источники опыта и минимум одно игровое применение.

- [ ] `Sonnet / Sol` **B01.04 — Пять специализаций**
  - Добавить GameDev, Web/Backend, Mobile, AI, Security с собственными требованиями и контентом.
  - **Приёмка:** Переход не уничтожает общие навыки; каждая специализация имеет уникальные заказы.

- [ ] `Sonnet / Sol` **B01.05 — Система перков**
  - Создать условия открытия, эффекты и правила суммирования; не использовать произвольный код из CSV.
  - **Приёмка:** Недоступный перк не выдаётся; повторное открытие не дублирует эффект.

- [ ] `Sonnet / Sol` **B01.06 — Каталог перков**
  - Создать 40 перков: обучение, чистый код, автоматизация, переговоры, наставничество и др.
  - **Приёмка:** 40 уникальных записей, каждый эффект проверяем и влияет на реальный сценарий.

- [ ] `Sonnet / Sol` **B01.07 — Экран развития**
  - Показать уровни, источники опыта, специализации, доступные и закрытые перки.
  - **Приёмка:** Игрок видит причину блокировки и эффект до выбора; touch/keyboard работают.

- [ ] `Opus / Astra` **B01.08 — Баланс переноса навыков**
  - Сравнить развитие одной специализации и нескольких; учесть старые курсы и XP.
  - **Приёмка:** Нет бесконечного ускорения или обязательного сброса карьеры; результаты сравнения сохранены.


## B02 — Вакансии, найм и карьера

*B1   /   B02   /   PROGRAMMER • P1*

Вход:  B01  |  Область: Gameplay/Careers; Application; Screens

Результат эпика:  Работа по найму отличается от почасовых задач Classic.

- [ ] `Opus / Astra` **B02.01 — Модель вакансии**
  - Описать компанию, требования, зарплату, культуру, стабильность, график, удалённость.
  - **Приёмка:** Один шаблон создаёт валидное предложение с неизменяемыми условиями.

- [ ] `Sonnet / Sol` **B02.02 — Каталог вакансий**
  - Создать 60 шаблонов по пяти специализациям и уровням карьеры.
  - **Приёмка:** Все шаблоны достижимы, диапазоны зарплат и требований валидны.

- [ ] `Sonnet / Sol` **B02.03 — Недельный рынок вакансий**
  - Генерировать 5–10 предложений в неделю по seed, уровню и спросу.
  - **Приёмка:** Перезагрузка не меняет уже созданный набор; просроченные вакансии исчезают.

- [ ] `Sonnet / Sol` **B02.04 — Отклик и интервью**
  - Расчёт шанса от навыков и требований; хранить результат отклика и повторный cooldown.
  - **Приёмка:** Нельзя перебрасывать результат загрузкой сейва; игрок видит причины отказа.

- [ ] `Opus / Astra` **B02.05 — Трудовой договор**
  - Хранить работодателя, дату, график, зарплату, испытательный срок и статус.
  - **Приёмка:** Принятие договора меняет состояние один раз; увольнение сохраняет навыки.

- [ ] `Sonnet / Sol` **B02.06 — Учёт работы**
  - Рабочие блоки закрывают норму часов, влияют на производительность и оценку.
  - **Приёмка:** Месячная зарплата не дублирует почасовую выплату за эти блоки.

- [ ] `Sonnet / Sol` **B02.07 — Повышение и увольнение**
  - Добавить правила оценки, испытательного срока, премии, расторжения и перехода.
  - **Приёмка:** Уволенный игрок может выполнять Classic-заказы и искать новое место.

- [ ] `Sonnet / Sol` **B02.08 — Экран карьеры**
  - Показать вакансии, фильтры, сравнение, договор, часы и следующую выплату.
  - **Приёмка:** Можно пройти цикл отклик → работа → зарплата → увольнение без debug-команд.


## B03 — Продвинутый фриланс

*B1   /   B03   /   PROGRAMMER • P1*

Вход:  B02  |  Область: Gameplay/Careers; Projects; Content

Результат эпика:  Контракты с дедлайнами и качеством сосуществуют со старыми заказами.

- [ ] `Opus / Astra` **B03.01 — Контрактная модель**
  - Хранить объём работ, бюджет, дедлайн, клиента, риск и качество.
  - **Приёмка:** Принятый контракт фиксирует параметры; смена каталога их не меняет.

- [ ] `Sonnet / Sol` **B03.02 — Генерация заказов**
  - Наполнить 100 шаблонов суммарно, включая 21 Classic; привязать к навыкам и спросу.
  - **Приёмка:** Есть 100 уникальных записей, минимум один заказ каждого уровня и направления.

- [ ] `Sonnet / Sol` **B03.03 — Принятие контракта**
  - Проверять требования и лимит активных заказов, показывать прогноз часов.
  - **Приёмка:** Принятый контракт появляется в списке, аванс при наличии начисляется однократно.

- [ ] `Sonnet / Sol` **B03.04 — Рабочие сессии**
  - Накопление прогресса, качество и расход времени от навыка, состояния, ПК.
  - **Приёмка:** Прогресс ограничен объёмом; одинаковые условия воспроизводимы.

- [ ] `Opus / Astra` **B03.05 — Сдача и дедлайн**
  - Рассчитать финальную оплату, штрафы и репутацию за результат/просрочку.
  - **Приёмка:** Просрочка определяется по игровому времени; сдача повторно не оплачивается.

- [ ] `Sonnet / Sol` **B03.06 — Отмена и риски клиента**
  - Реализовать отмену, спор и абстрактные случаи неоплаты с прозрачными условиями.
  - **Приёмка:** Нет отрицательного кошелька и бесконечного повторного принятия ради аванса.

- [ ] `Sonnet / Sol` **B03.07 — Экран заказов**
  - Разделить быстрые Classic-заказы, новые предложения и активные контракты.
  - **Приёмка:** Дедлайн, прогноз остатка, качество и причина блокировки видимы.

- [ ] `Sonnet / Sol` **B03.08 — Тест нескольких контрактов**
  - Проверить конкурирующие сроки, увольнение, reload и обновление рынка.
  - **Приёмка:** Активные контракты сохраняются, просрочки не пропускаются.


## B04 — Потребности, расписание, репутация

*B1   /   B04   /   PROGRAMMER • P1*

Вход:  B01; B03  |  Область: Gameplay/Characters; Simulation; Application

Результат эпика:  Больше глубины без обязательного микроменеджмента.

- [ ] `Opus / Astra` **B04.01 — Новые характеристики**
  - Добавить настроение, стресс, здоровье и правила диапазонов; мигрировать A.
  - **Приёмка:** Старый сейв получает безопасные значения; характеристики влияют на действия по конфигу.

- [ ] `Sonnet / Sol` **B04.02 — Модификаторы состояния**
  - Задать влияние стресса на дефекты, здоровья на доступность, настроения на учёбу.
  - **Приёмка:** Граничные тесты подтверждают понятные эффекты; бесплатное восстановление остаётся.

- [ ] `Sonnet / Sol` **B04.03 — Автоматическая еда**
  - Настроить триггер и бюджет, выбирать доступное блюдо; отключение игроком.
  - **Приёмка:** При нехватке денег нет отрицательного баланса и бесконечного повтора.

- [ ] `Opus / Astra` **B04.04 — Расписание**
  - Создать план дня/недели с работой, сном, учёбой и отдыхом в игровом времени.
  - **Приёмка:** План останавливается на событии, недостатке ресурсов или конфликте; в закрытой игре не выполняется.

- [ ] `Sonnet / Sol` **B04.05 — Репутация B**
  - Добавить деловую и общественную к IT и правовой; разделить модификаторы.
  - **Приёмка:** Каждый показатель имеет минимум один источник и одно последствие.

- [ ] `Sonnet / Sol` **B04.06 — Интерфейс автоматизации**
  - Показать предварительный план, лимиты, причины остановки и ручную паузу.
  - **Приёмка:** Отмена плана сохраняет уже совершённые действия; дальнейшие не выполняются.

- [ ] `Sonnet / Sol` **B04.07 — Тест рутины**
  - Сравнить число кликов до заданной цели вручную и по расписанию.
  - **Приёмка:** Автоматизация сокращает рутину, не выдавая бесплатный доход или XP.


## B05 — Собственные продукты

*B2   /   B05   /   PROGRAMMER • P1*

Вход:  B03; B04  |  Область: Gameplay/Projects; Economy; Content

Результат эпика:  Игрок выпускает продукт, поддерживает его и получает доход.

- [ ] `Sonnet / Sol` **B05.01 — Типы продуктов**
  - Внести 10 типов GDD §9: сайт, приложение, игра, плагин, ассет, библиотека, SaaS, AI-сервис, курс, инструмент.
  - **Приёмка:** Каждый тип имеет требования, объём, цену и отличимый способ монетизации.

- [ ] `Opus / Astra` **B05.02 — Создание проекта**
  - Выбор идеи, платформы, масштаба и бюджета; зафиксировать оценку трудозатрат.
  - **Приёмка:** Создание невозможно при недостатке денег/навыков; повтор не списывает бюджет.

- [ ] `Sonnet / Sol` **B05.03 — Разработка**
  - Учитывать часы, навыки, оборудование и приоритет скорости/качества.
  - **Приёмка:** Прогресс не превышает объём; ускорение отражается в дефектах или расходах.

- [ ] `Sonnet / Sol` **B05.04 — Тестирование**
  - Моделировать дефекты и технический долг, исправление и итоговую оценку качества.
  - **Приёмка:** Дополнительное тестирование снижает дефекты с ограничением; показатели не отрицательны.

- [ ] `Sonnet / Sol` **B05.05 — Публикация**
  - Проверять минимальную готовность, издержки и канал продаж; записать дату выхода.
  - **Приёмка:** Продукт нельзя публиковать дважды; доход до выхода отсутствует.

- [ ] `Opus / Astra` **B05.06 — Продажи и пользователи**
  - Рассчитывать спрос, качество, маркетинг, удержание и затраты по периоду.
  - **Приёмка:** При равном seed доход воспроизводим; расходы видны в финансовом журнале.

- [ ] `Sonnet / Sol` **B05.07 — Отзывы и обновления**
  - Генерировать оценки от качества/поддержки, добавить выпуск патчей и прекращение поддержки.
  - **Приёмка:** Патч расходует время и влияет на показатели; снятие с продажи прекращает новые продажи.

- [ ] `Sonnet / Sol` **B05.08 — Экран проектов**
  - Показать стадию, часы, качество, бюджет, продажи и историю обновлений.
  - **Приёмка:** Полный путь идея → релиз → доход → обновление проходится без редактора Unity.


## B06 — Рынок, новости и игровые технологии

*B2   /   B06   /   PROGRAMMER • P1*

Вход:  B05  |  Область: Gameplay/Simulation; Economy; Events; Content

Результат эпика:  Рынок изменяет возможности и объясняет изменения игроку.

- [ ] `Opus / Astra` **B06.01 — Рыночные показатели**
  - Хранить спрос по направлениям в диапазоне 0,7–1,4, состояние экономики и seed.
  - **Приёмка:** Все обновления ограничены диапазоном, данные сохраняются.

- [ ] `Opus / Astra` **B06.02 — Недельное обновление**
  - Рассчитывать тренды на границе недели; применять их к вакансиям, заказам и продажам.
  - **Приёмка:** Пересечение нескольких недель обрабатывается по порядку; reload не меняет результат.

- [ ] `Sonnet / Sol` **B06.03 — Новости**
  - Генерировать текст из реальных изменений рынка и событий; локализовать шаблоны.
  - **Приёмка:** Сообщение о росте спроса соответствует фактическому модификатору, а не случайной строке.

- [ ] `Sonnet / Sol` **B06.04 — Лицензии AI**
  - Добавить игровые инструменты ускорения и тестирования с подпиской и риском дефектов.
  - **Приёмка:** Лицензия действует только при оплате; реальных LLM API и ключей нет.

- [ ] `Sonnet / Sol` **B06.05 — Технологические требования**
  - Связать продвинутые задачи с оборудованием, навыками и инструментами.
  - **Приёмка:** Недоступность объяснима; AI не является обязательной покупкой за реальные деньги.

- [ ] `Sonnet / Sol` **B06.06 — Экран рынка**
  - Показать тренды, изменения за неделю, объяснение и связанные вакансии.
  - **Приёмка:** UI читает актуальный snapshot и не рассчитывает собственный спрос.

- [ ] `Sonnet / Sol` **B06.07 — Тест кризиса**
  - Прогнать падение/рост спроса и восстановление при фиксированных seed.
  - **Приёмка:** Даже при минимальном спросе доступны базовые способы заработка.


## B07 — События и цепочки решений

*B2   /   B07   /   PROGRAMMER • P1*

Вход:  B06  |  Область: Gameplay/Events; Content; Screens

Результат эпика:  События реагируют на состояние, не дублируются и имеют последствия.

- [ ] `Opus / Astra` **B07.01 — Определение события**
  - Задать ID, условия, вес, cooldown, варианты, эффекты и приоритет.
  - **Приёмка:** Валидатор ловит отсутствующие эффекты, ссылки и варианты без текста.

- [ ] `Sonnet / Sol` **B07.02 — Выбор события**
  - Использовать seed и контекст персонажа; максимум одно блокирующее событие в день.
  - **Приёмка:** Безработный не получает повышение; игрок без продукта не получает его отзыв.

- [ ] `Sonnet / Sol` **B07.03 — Решения**
  - Применять эффект выбранного варианта атомарной командой.
  - **Приёмка:** Двойной выбор не выдаёт деньги повторно; reload сохраняет уже принятый ответ.

- [ ] `Opus / Astra` **B07.04 — Отложенные последствия**
  - Хранить будущий триггер и цепочку, обрабатывать по игровым часам.
  - **Приёмка:** Длинное действие не пропускает последствие; отменённая цепочка не срабатывает.

- [ ] `Sonnet / Sol` **B07.05 — Каталог событий**
  - Создать 120 событий суммарно: карьера, финансы, техника, рынок, быт, здоровье, бизнес, репутация.
  - **Приёмка:** Все 120 имеют валидные условия, минимум два осмысленных варианта для событий выбора.

- [ ] `Sonnet / Sol` **B07.06 — Интерфейс событий**
  - Модальное окно решения, последствия, история и неблокирующие уведомления.
  - **Приёмка:** Событие можно завершить одним выбором; после него фокус возвращается на экран.

- [ ] `Sonnet / Sol` **B07.07 — Тест частоты и разнообразия**
  - Прогнать разные состояния и seed, измерить повторы и долю недоступных событий.
  - **Приёмка:** Cooldown соблюдается; нет ежедневного навязчивого спама одним шаблоном.


## B08 — Студия и сотрудники

*B2   /   B08   /   PROGRAMMER • P1*

Вход:  B05; B07  |  Область: Gameplay/Business; Projects; Economy

Результат эпика:  Простое владение бизнесом A расширяется управлением студией.

- [ ] `Opus / Astra` **B08.01 — Модель компании**
  - Добавить студию, бюджет, владельца, задачи, расходы и сотрудников; мигрировать бизнес A.
  - **Приёмка:** Старые 9 бизнесов не теряются и сохраняют договорённые выплаты.

- [ ] `Sonnet / Sol` **B08.02 — Кандидаты**
  - Генерировать специалистов по ролям, навыкам, зарплате и доступности.
  - **Приёмка:** Seed стабилен; ни один кандидат не имеет невозможных параметров.

- [ ] `Sonnet / Sol` **B08.03 — Найм и увольнение**
  - Создать договор сотрудника, зарплату, состояние и дату начала/окончания.
  - **Приёмка:** Нанятый сотрудник получает оплату по периоду один раз; увольнение прекращает будущие начисления.

- [ ] `Sonnet / Sol` **B08.04 — Назначение задач**
  - Назначать задачи проекта по роли, навыкам и доступным часам.
  - **Приёмка:** Сотрудник не работает одновременно сверх установленной нормы.

- [ ] `Opus / Astra` **B08.05 — Симуляция команды**
  - Рассчитать прогресс, дефекты, эффективность и затраты по игровым периодам.
  - **Приёмка:** Делегированный проект завершается без ручных действий, но требует бюджета и управления.

- [ ] `Sonnet / Sol` **B08.06 — Офис и расходы**
  - Добавить место работы, аренду, оборудование и обязательные платежи.
  - **Приёмка:** Дефицит бюджета останавливает задачи или приводит к понятному последствию, не печатает деньги.

- [ ] `Sonnet / Sol` **B08.07 — Отчёт владельца**
  - Показать P&L, часы, задачи, команду и прогноз платежей.
  - **Приёмка:** Прибыль соответствует журналу; личные и корпоративные средства разделены правилами.

- [ ] `Opus / Astra` **B08.08 — Тест перехода к бизнесу**
  - Пройти найм, выпуск продукта командой, выплату зарплаты и ухудшение рынка.
  - **Приёмка:** Переход меняет игровой цикл, а не только умножает пассивный доход.


## B09 — Контент, достижения и релизный UX

*B3   /   B09   /   PROGRAMMER • P1*

Вход:  B08  |  Область: Content; Presentation; Gameplay

Результат эпика:  Версия 1.0 наполнена и готова к публичному тесту.

- [ ] `Sonnet / Sol` **B09.01 — Расширение магазина**
  - Довести каталог до 150 предметов суммарно; добавить оборудование и бытовые улучшения.
  - **Приёмка:** 150 уникальных предметов имеют цену, эффект, требования и локализацию.

- [ ] `Sonnet / Sol` **B09.02 — Достижения**
  - Создать систему триггеров и 80 достижений суммарно; хранить факт выдачи.
  - **Приёмка:** Перезапуск не дублирует достижение; ни одно не требует покупки рекламы.

- [ ] `Sonnet / Sol` **B09.03 — Статистика**
  - Собирать историю доходов, профессии, проектов и игровых дней с ограничением размера.
  - **Приёмка:** Графики соответствуют финансовому журналу; долгий сейв не растёт бесконечно.

- [ ] `Sonnet / Sol` **B09.04 — Новые экраны**
  - Выделить вакансии, фриланс, проекты, навыки, новости, компанию; сохранить быстрый доступ к Classic.
  - **Приёмка:** Неоткрытые функции скрыты либо объяснены; нет тупиков навигации.

- [ ] `Opus / Astra` **B09.05 — Визуальное наполнение**
  - Подготовить оригинальные иконки, аватары и иллюстрации; оптимизировать атласы.
  - **Приёмка:** Права отмечены в реестре; отсутствуют чужие игровые материалы и отсутствующие спрайты.

- [ ] `Sonnet / Sol` **B09.06 — Обучение B**
  - Добавить контекстные подсказки для вакансии, контракта, продукта и команды.
  - **Приёмка:** Игрок из сейва A получает только новые подсказки, а не повтор всего обучения.

- [ ] `Sonnet / Sol` **B09.07 — Аудит контента B**
  - Проверить 5 специализаций, 30 навыков, 40 перков, 60 вакансий, 100 заказов, 150 предметов, 120 событий, 10 продуктов, 80 достижений.
  - **Приёмка:** Отчёт содержит фактические числа и все ссылки на каталоги; отсутствуют пустые карточки.

- [ ] `Opus / Astra` **B09.08 — Баланс B**
  - Сравнить найм, фриланс, соло-продукты и студию; проверить переходы A → B.
  - **Приёмка:** Есть четыре измеренных стратегии, нет обязательного доминирующего пути; критические дефекты устранены.


## B10 — Монетизация и аналитика

*B3   /   B10   /   PROGRAMMER • P1*

Вход:  B09  |  Область: Infrastructure/Advertising; Purchases; Analytics

Результат эпика:  Платформенные сервисы не меняют ядро и не блокируют офлайн-игру.

- [ ] `Sonnet / Sol` **B10.01 — Порты платформы**
  - Определить IAds, IPurchases, IAnalytics и null-адаптеры через Application/Ports.
  - **Приёмка:** Gameplay не содержит SDK; недоступность сервисов не мешает действиям.

- [ ] `Sonnet / Sol` **B10.02 — Rewarded-реклама**
  - В B подключить добровольную награду с лимитом 3 в игровой день или явно согласованным реальным периодом.
  - **Приёмка:** Награда выдана только по успешному callback; повтор callback и отмена не начисляют бонус.

- [ ] `Sonnet / Sol` **B10.03 — Google Play-реклама**
  - Подключить выбранный SDK в Android edition и тестовые объявления; проверить consent.
  - **Приёмка:** Тестовый показ/отказ/отсутствие сети работают; релиз не использует тестовые ID.

- [ ] `Sonnet / Sol` **B10.04 — Web-реклама**
  - Подключить адаптер портала только после проверки SDK и условий доступа.
  - **Приёмка:** Локальная Web-сборка без SDK запускается; ошибка рекламы не замораживает игру.

- [ ] `Opus / Astra` **B10.05 — Покупки**
  - Подготовить Remove Ads и Supporter; разделить entitlement и игровые деньги.
  - **Приёмка:** Restore purchase восстанавливает право; покупка не меняет баланс персонажа произвольно.

- [ ] `Sonnet / Sol` **B10.06 — Windows edition**
  - Собрать бесплатную/премиальную конфигурацию без рекламных зависимостей.
  - **Приёмка:** Premium не инициализирует рекламный SDK, сохраняет общий игровой контент.

- [ ] `Sonnet / Sol` **B10.07 — Аналитика**
  - События first_action, first_upgrade, rank_up, product_release, session и ошибки; минимизация данных.
  - **Приёмка:** Данные отправляются согласно согласию/правилам площадки; нет содержимого сейва или лишних идентификаторов.

- [ ] `Opus / Astra` **B10.08 — Политики и доход**
  - Проверить актуальные условия магазинов, украинские выплаты, налоги и лицензии до запуска.
  - **Приёмка:** Есть список подтверждённых условий и блокеров; доход не обещан, пока выплаты не проверены.
  - **Решение (23.12.2026):** агент сверяет условия по официальным страницам и пишет список с датами и ссылками. За владельцем только подтверждение выплат и налогов в B11.09.

- [ ] `Sonnet / Sol` **B10.09 — AdMob SDK и адаптер Android**
  - SDK Google Mobile Ads Unity 11.7.0 и External Dependency Manager 2.2.0 подключены 16.12.2026 по запросу владельца до gate A4: адаптер `AdMobAdvertising` (только `UNITY_ANDROID`) за портом `IAdvertisingPort`, UMP, rewarded, параметры конфиденциальности; Windows и Web используют `UnavailableAdvertising`. Вызова `Initialize` из игры пока нет. Остаётся: вызвать `Initialize` после первого экрана и проверить на устройстве.
  - **Приёмка:** Development-сборка на Android показывает тестовое rewarded; отказ, закрытие без награды и отсутствие сети не начисляют награду и не блокируют игру; Windows-сборка не содержит библиотек GoogleMobileAds; тесты `UnavailableAdvertising` проходят.

- [ ] `Sonnet / Sol` **B10.10 — Рекламные места Android**
  - Реализовать `shift_bonus`, `energy_boost`, `gig_refresh`, `payout_bonus` по GDD §14 (раздел «Реклама на Android»): лимит 3 в сутки UTC в сейве, заявка с идентификатором, награда после `Earned`, запреты на показ.
  - 23.12.2026: сделаны лимит и сейв (схема 19), `energy_boost`, `shift_bonus`; остаются `gig_refresh` и `payout_bonus`, проверка на устройстве.
  - **Приёмка:** Тесты: повторный callback платит один раз; `Dismissed`, `Failed`, `Unavailable` не платят; четвёртый показ за сутки отклонён; граница полуночи UTC; перевод часов назад не сбрасывает лимит; сейв после выдачи; без рекламы все действия остаются доступны.

- [ ] `Владелец` **B10.11 — AdMob: консоль и релиз Android**
  - Создать приложение и rewarded unit в AdMob, внести App ID в `GoogleMobileAdsSettings` и release unit в `AdMobUnitIds`, опубликовать сообщение UMP; в Google Play Console указать рекламу, Data safety и рекламный идентификатор. Не использовать ID Planet_IO.
  - **Приёмка:** Тест релизной готовности: App ID не тестовый Google, release unit не пуст и не тестовый; релизная сборка на закрытой дорожке показывает форму согласия и реальный rewarded; interstitial выключен.


## B11 — Публикация и решение по Steam

*B3   /   B11   /   PROGRAMMER • P1*

Вход:  B10  |  Область: Build; Infrastructure/Platform; Docs

Результат эпика:  Релиз платформенно проверен; Steam не оплачивается автоматически.

- [ ] `Opus / Astra` **B11.01 — Android-релиз**
  - Настроить application ID, signing, AAB, версионирование, store assets; проверить текущие требования Play.
  - **Приёмка:** Подписанная тестовая сборка устанавливается; ключи не попали в репозиторий.
  - **Решение (23.12.2026):** агент готовит и проверяет сборку и материалы; отправка в магазин — B11.09.

- [ ] `Opus / Astra` **B11.02 — Web-релиз**
  - Настроить загрузку, сжатие, размер билда, фокус, браузерное сохранение и интеграцию портала.
  - **Приёмка:** Запуск на целевых браузерах и reload работают; требования площадки сверены.
  - **Решение (23.12.2026):** агент готовит и проверяет сборку и материалы; отправка в магазин — B11.09.

- [ ] `Opus / Astra` **B11.03 — Microsoft Store**
  - Подготовить подходящий формат пакета, подпись, иконки, политику приватности и описания.
  - **Приёмка:** Пройдена локальная проверка пакета и запуск на чистой Windows; правила аккаунта подтверждены.
  - **Решение (23.12.2026):** агент готовит и проверяет сборку и материалы; отправка в магазин — B11.09.

- [ ] `Sonnet / Sol` **B11.04 — Проверка itch.io**
  - При необходимости подготовить zip/Web и проверить способ получения выплат.
  - **Приёмка:** Страница тестируется до публикации; неизвестные условия не считаются подтверждёнными.

- [ ] `Sonnet / Sol` **B11.05 — Релизный комплект**
  - Подготовить EN/UK/RU тексты, скриншоты, трейлер при необходимости, privacy policy, changelog.
  - **Приёмка:** Материалы соответствуют фактическим функциям и используемым SDK.

- [ ] `Sonnet / Sol` **B11.06 — Регрессия и производительность**
  - Проверить долгие сессии, большое число событий, слабые устройства, память и сохранение.
  - **Приёмка:** Нет P0/P1; метрики замерены на перечисленных устройствах и браузерах.

- [ ] `Opus / Astra` **B11.07 — Метрики и обратная связь**
  - Собирать D1/D7, прохождение первых целей, отзывы и ошибки с размером выборки.
  - **Приёмка:** Отчёт различает активных пользователей, возвраты и малую выборку.
  - **Решение (23.12.2026):** собирать только данные консолей магазинов и отзывы; при малой выборке писать «данных мало» и выводов не делать.

- [ ] `Opus / Astra` **B11.08 — Steam go/no-go**
  - Проверить ориентиры GDD: 100 отзывов/ответов, D1 ≥25%, D7 ≥8%, 5+ ч разнообразного контента; актуальную цену и правила.
  - **Приёмка:** Зафиксировано решение с данными и бюджетом; взнос только после отдельного согласования.
  - **Решение (23.12.2026):** по умолчанию «нет», пока ориентиры не выполнены. Агент готовит расчёт; взнос платит только владелец.

- [ ] `Владелец` **B11.09 — Публикация**
  - Отправить готовую сборку в магазин, подтвердить выплаты и налоги, оплатить взносы, пригласить 3–5 тестеров в закрытый тест.
  - **Приёмка:** Агент заранее дал сборку, тексты и список шагов; владелец нажал кнопки сам; отзывы тестеров заведены задачами.


## C01 — Общая модель профессий и миграция

*C1   /   C01   /   LIFE • P2*

Вход:  B11  |  Область: Gameplay/Careers; Skills; Projects; Content

Результат эпика:  Вторая профессия подключается без переписывания ядра.

- [ ] `Opus / Astra` **C01.01 — ProfessionDefinition**
  - Описать навыки, специализации, действия, ранги, продукты и уникальный обработчик профессии.
  - **Приёмка:** Programmer использует общую модель, нет проверок на IT во всех слоях.

- [ ] `Opus / Astra` **C01.02 — Смена профессии**
  - Разделить общие навыки и специфические, хранить историю карьер.
  - **Приёмка:** При смене сохраняются деньги, имущество, общие навыки и продукты.

- [ ] `Sonnet / Sol` **C01.03 — Контентные пакеты**
  - Разделить базовые и профессиональные каталоги; стабильные ID с namespace.
  - **Приёмка:** Добавление пакета не конфликтует со старыми ID; отключение имеет явную политику.

- [ ] `Sonnet / Sol` **C01.04 — Выбор профессии**
  - Добавить общий экран работы и профессий внутри жизни при наличии двух направлений; требования, свободные предложения и прогноз перехода. Не делать профессию необратимым классом.
  - **Приёмка:** Игрок может искать работу другой профессии без перезапуска; смена не ломает активные контракты.

- [ ] `Sonnet / Sol` **C01.05 — Общие интерфейсы**
  - Переиспользовать работу, магазин, проекты, расписание, события, репутацию и финансы.
  - **Приёмка:** Тестовая профессия использует общие механики без изменения существующих обработчиков.

- [ ] `Opus / Astra` **C01.06 — Миграция B → C**
  - Перенести старые поля карьеры в историю профессий, проверить сейвы разных версий.
  - **Приёмка:** Сейвы A и B проходят цепочку миграций с сохранением ключевых ресурсов.

- [ ] `Sonnet / Sol` **C01.07 — Критерий профессии**
  - Создать шаблон добавления профессии: уникальный цикл, контент, UI, тесты, баланс.
  - **Приёмка:** Каждый новый пакет имеет измеримый отличительный цикл, а не только новые названия.


- [ ] `Opus / Astra` **C01.08 — Разделить профессию, квалификацию и занятость**
  - Ввести CareerHistory и EngagementState отдельно от ProfessionDefinition; хранить несколько квалификаций и один основной договор.
  - **Приёмка:** Увольнение не удаляет навыки; смена работодателя не создаёт новую профессию.

- [ ] `Sonnet / Sol` **C01.09 — Поставщики работы**
  - Определить WorkProviderDefinition и WorkOfferDefinition с professionId, требованиями, типом занятости, оплатой, сроком действия и графиком. Переиспользовать B02.
  - **Приёмка:** Один работодатель предлагает разные профессии; старая IT-вакансия мигрирует без потери условий.

- [ ] `Opus / Astra` **C01.10 — Общий рынок труда**
  - Генерировать и обновлять предложения всех выпущенных профессий по спросу, региону и seed, а не по текущей профессии.
  - **Приёмка:** Программист видит работу повара и курьера; безработный видит доступные предложения и недостающие требования.

- [ ] `Sonnet / Sol` **C01.11 — Отклик и оценка по профессии**
  - Ввести общую команду отклика и оценку релевантных навыков, без обязательного IT XP.
  - **Приёмка:** Отказ содержит причину и путь обучения; повтор загрузки не меняет результат.

- [ ] `Opus / Astra` **C01.12 — Приём, увольнение и смена работодателя**
  - Атомарно принять предложение, проверить конфликт графика и подтвердить расторжение старого основного договора; учесть накопленную оплату.
  - **Приёмка:** Можно откликнуться без увольнения, принять новый договор, отменить без изменений; нет двойной выплаты.

- [ ] `Sonnet / Sol` **C01.13 — Переобучение и возврат**
  - Разрешить учиться и подавать заявки в другие профессии, сохранять ранги и историю всех направлений, не выдавать повторный бонус.
  - **Приёмка:** IT → не-IT → IT работает в одном сейве, с сохранёнными активами и квалификацией.

- [ ] `Sonnet / Sol` **C01.14 — UI всех профессий**
  - Экран работы с текущей должностью, фильтрами, условиями, причинами отказа, обучением, увольнением и историей.
  - **Приёмка:** Игрок может сменить профессию без меню новой жизни и debug-команд; локализованы все состояния.

- [ ] `Opus / Astra` **C01.15 — Сквозные проверки занятости**
  - Пройти безработица → работа → подработка → переобучение → работа другой профессии → возврат; проверить миграцию B и reload.
  - **Приёмка:** Сейв, сроки, выплаты, навыки и рабочие часы согласованы, Classic не изменён.


## C02 — Creator Update

*C1   /   C02   /   LIFE • P2*

Вход:  C01  |  Область: Gameplay/Projects; Events; Content

Результат эпика:  Создатель контента имеет собственную аудиторию и экономику.

- [ ] `Sonnet / Sol` **C02.01 — Навыки Creator**
  - Добавить съёмку, монтаж, сценарий, коммуникацию и продвижение; собственные ранги.
  - **Приёмка:** Каждый навык меняет качество, время или охват; общие навыки переиспользуются.

- [ ] `Sonnet / Sol` **C02.02 — Создание видео**
  - Идея, формат, сценарий, производство, публикация; расход времени и бюджета.
  - **Приёмка:** Выпуск требует прогресса; видеоролик не получает повторный релизный бонус.

- [ ] `Sonnet / Sol` **C02.03 — Аудитория**
  - Моделировать просмотры, подписчиков, удержание и изменения интереса.
  - **Приёмка:** Рост зависит от контента и рынка, числа ограничены и не отрицательны.

- [ ] `Sonnet / Sol` **C02.04 — Спонсоры**
  - Добавить предложения, требования к аудитории, обязательства и репутацию.
  - **Приёмка:** Контракт оплачивается за выполненную интеграцию; просрочка имеет последствия.

- [ ] `Sonnet / Sol` **C02.05 — Стримы и реклама**
  - Добавить эфиры как действия, игровые рекламные доходы и расходы на оборудование.
  - **Приёмка:** Игровая реклама не вызывает реальный рекламный SDK; доход по периоду один раз.

- [ ] `Sonnet / Sol` **C02.06 — Каталог Creator**
  - Создать форматы видео, оборудование, контракты и события с оригинальным текстом.
  - **Приёмка:** В новой жизни доступен путь от первого ролика до устойчивого дохода.

- [ ] `Opus / Astra` **C02.07 — Экран Creator и баланс**
  - Показать аудиторию, контент, спонсоров, показатели и прогноз.
  - **Приёмка:** Профессия проходится с нуля и при смене из IT; измерены темп и доход.


## C03 — Design Update

*C2   /   C03   /   LIFE • P2*

Вход:  C02  |  Область: Gameplay/Projects; Careers; Content

Результат эпика:  Дизайнер зарабатывает портфолио, брифами и продажей ассетов.

- [ ] `Sonnet / Sol` **C03.01 — Навыки и ранги**
  - Добавить типографику, композицию, UI/UX, иллюстрацию и работу с клиентом.
  - **Приёмка:** Уровни влияют на конкретные типы заказов и оценку качества.

- [ ] `Sonnet / Sol` **C03.02 — Портфолио**
  - Хранить завершённые работы с качеством, специализацией и репутацией.
  - **Приёмка:** Портфолио открывает заказы; повторный просмотр не добавляет опыт.

- [ ] `Sonnet / Sol` **C03.03 — Клиентский бриф**
  - Реализовать требования стиля, сроки, бюджет, правки и согласование.
  - **Приёмка:** Несоответствие брифу влияет на оплату/правки; сдача идемпотентна.

- [ ] `Sonnet / Sol` **C03.04 — Продажа ассетов**
  - Добавить наборы иконок, UI, иллюстрации, шаблоны; публикацию и продажи.
  - **Приёмка:** Активы имеют качество, поддержку и периодические доходы.

- [ ] `Sonnet / Sol` **C03.05 — Оборудование и ПО**
  - Добавить игровые инструменты, планшеты, мониторы; связать с задачами.
  - **Приёмка:** Бонусы не дублируют общие ПК-слоты и лицензии.

- [ ] `Sonnet / Sol` **C03.06 — Контент и UI**
  - Наполнить заказы, навыки, предметы и события; экран портфолио и правок.
  - **Приёмка:** Игрок выполняет первый бриф, публикует ассет и получает повторный заказ.

- [ ] `Opus / Astra` **C03.07 — Проверка профессии**
  - Сравнить развитие дизайнера и IT по времени, затратам, рутине и доходу.
  - **Приёмка:** Уникальный цикл не сводится к переименованию программных заказов.


## C04 — Смежные IT и AI

*C3   /   C04   /   LIFE • P2*

Вход:  C03  |  Область: Gameplay/Careers; Projects; Content

Результат эпика:  QA, DevOps и AI получают различимые карьерные циклы.

- [ ] `Sonnet / Sol` **C04.01 — QA — дефекты**
  - Создать цикл тест-план → тестирование → отчёт → проверка исправлений.
  - **Приёмка:** Качество отчёта и найденные дефекты определяют результат, не только часы.

- [ ] `Sonnet / Sol` **C04.02 — QA — контент**
  - Добавить специализации ручного/автоматизированного тестирования, вакансии и контракты.
  - **Приёмка:** Есть ранние и поздние задания, инструменты и событийные последствия.

- [ ] `Sonnet / Sol` **C04.03 — DevOps — инфраструктура**
  - Добавить абстрактную надёжность, развёртывание, мониторинг и инциденты.
  - **Приёмка:** Решения влияют на uptime и расходы; нет зависимости от реальных серверов.

- [ ] `Sonnet / Sol` **C04.04 — DevOps — контент**
  - Подготовить проекты инфраструктуры, оборудование, вакансии, события.
  - **Приёмка:** Путь от простых задач до ответственных систем проходит без UI-заглушек.

- [ ] `Sonnet / Sol` **C04.05 — AI Developer — проекты**
  - Разделить данные, вычисления, оценку модели и стоимость эксплуатации в игровом виде.
  - **Приёмка:** Проект зависит от бюджета, качества данных и навыка; никаких платных внешних API.

- [ ] `Sonnet / Sol` **C04.06 — AI Developer — контент**
  - Добавить инструменты, вычислительные апгрейды и AI-продукты с рыночными требованиями.
  - **Приёмка:** Уникальные проекты отличаются от обычной разработки; расходы отображаются.

- [ ] `Sonnet / Sol` **C04.07 — Интеграция смежных ролей**
  - Разрешить переходы между направлениями и роли в студии; использовать общие навыки.
  - **Приёмка:** Смена роли не уничтожает компанию; каждый новый цикл имеет тест end-to-end.


## C05 — Профессии вне IT

*C4   /   C05   /   LIFE • P2*

Вход:  C04  |  Область: Gameplay; Content; Presentation

Результат эпика:  Каждая профессия поставляется отдельным вертикальным срезом.

- [ ] `Sonnet / Sol` **C05.01 — Писатель — рукописи**
  - Добавить написание, редактуру, издателя, публикацию и роялти; свои навыки и контент.
  - **Приёмка:** Игрок заканчивает книгу, выбирает издание, получает доход и отзыв.

- [ ] `Sonnet / Sol` **C05.02 — Музыкант — музыка и выступления**
  - Добавить создание записей, репетиции, аудиторию, концерты, расходы и стриминг.
  - **Приёмка:** Запись и выступление имеют разные требования и источники дохода.

- [ ] `Sonnet / Sol` **C05.03 — Инженер — проектирование**
  - Добавить требования к проекту, расчёт качества, испытания и производство в абстрактной форме.
  - **Приёмка:** Качество и затраты определяют сдачу, ошибки требуют доработки.

- [ ] `Sonnet / Sol` **C05.04 — Повар — рецепты**
  - Добавить ингредиенты, рецепты, приготовление, качество, клиентов и расход ресурсов.
  - **Приёмка:** Серия заказов уменьшает запас; доход зависит от качества и затрат.

- [ ] `Sonnet / Sol` **C05.05 — Ресторанный бизнес**
  - Связать повара с поставщиками, меню, сотрудниками, спросом и расходами.
  - **Приёмка:** Ресторан имеет прибыль/убыток; найм и закупки не генерируют бесплатные ресурсы.

- [ ] `Sonnet / Sol` **C05.06 — Предприниматель — портфель**
  - Добавить оценку бизнеса, партнёров, капитал и делегирование управления.
  - **Приёмка:** Портфель имеет отдельную отчётность и измеримые риски; деньги не дублируются.

- [ ] `Sonnet / Sol` **C05.07 — Контентные пакеты**
  - Для каждого направления создать уникальные ранги, навыки, вакансии/занятия, работодателей, заказы, продукты, предметы и события.
  - **Приёмка:** Каждый пакет проходит критерий C01 и отдельное тестирование до выпуска.


- [ ] `Sonnet / Sol` **C05.08 — Массовые профессии вне IT**
  - Добавить продавца/логиста, водителя/курьера, администратора услуг: действия, навыки, найм, рабочие смены, инструменты и рост.
  - **Приёмка:** Не менее трёх новых направлений доступны без IT XP; каждая имеет начальную и продвинутую работу.

- [ ] `Sonnet / Sol` **C05.09 — Найм во всех современных направлениях**
  - Создать работодателей и предложения для каждого выпущенного направления C, включая повара, инженера, творческие и сервисные профессии. Для самозанятых добавить заказы или долгосрочные соглашения.
  - **Приёмка:** В каждой профессии есть доступный путь к оплате, в нескольких не-IT сферах — полноценный найм; переход IT ↔ не-IT проходит общий UI.


## C06 — Новая жизнь и метапрогрессия

*C5   /   C06   /   LIFE • P2*

Вход:  C01; C02  |  Область: Gameplay/Simulation; Application/Sessions; Persistence

Результат эпика:  Новые прохождения отличаются условиями, но не ломают баланс.

- [ ] `Opus / Astra` **C06.01 — Модель сценария**
  - Добавить стартовые ресурсы, навыки, имущество, обязательства, seed и цель.
  - **Приёмка:** Все стартовые сценарии валидируются и не начинают игру в тупике.

- [ ] `Sonnet / Sol` **C06.02 — Шесть сценариев**
  - Создать студента, безработного специалиста, самоучку, выпускника, смену профессии, разорившегося бизнесмена.
  - **Приёмка:** Каждый сценарий имеет отличимый старт и проверенный путь к устойчивому доходу.

- [ ] `Sonnet / Sol` **C06.03 — Несколько слотов**
  - Добавить сохранения с независимыми seed, именами, датами и резервами.
  - **Приёмка:** Переключение слотов не переносит деньги и состояние; удаление требует подтверждения.

- [ ] `Sonnet / Sol` **C06.04 — Метапрофиль**
  - Отделить коллекцию достижений, сценарии и косметику от сейва жизни.
  - **Приёмка:** Новая игра сохраняет коллекцию, но не переносит игровое богатство.

- [ ] `Sonnet / Sol` **C06.05 — Глобальные испытания**
  - Добавить ограничения прохождения и условия завершения, например бизнес без найма.
  - **Приёмка:** Нарушение условия фиксируется честно; испытание не блокирует обычную игру.

- [ ] `Sonnet / Sol` **C06.06 — Интерфейс новой жизни**
  - Выбор сценария, сложности/цели, preview стартовых условий и слота.
  - **Приёмка:** Перед созданием видно последствия; старый слот не перезаписывается без подтверждения.

- [ ] `Opus / Astra` **C06.07 — Тест реиграбельности**
  - Сравнить несколько seed и сценариев на первых и поздних целях.
  - **Приёмка:** Есть разнообразные маршруты, не только разница начальной суммы.


## C07 — Социальные связи и мир

*C5   /   C07   /   LIFE • P2*

Вход:  C06  |  Область: Gameplay/Events; Characters; Content

Результат эпика:  Социальная жизнь влияет на карьеру и быт без 3D-мира.

- [ ] `Opus / Astra` **C07.01 — NPC и отношения**
  - Создать идентификаторы, роли, уровень связи и историю контакта.
  - **Приёмка:** Один NPC не дублируется при загрузке; связи имеют диапазоны и причины изменения.

- [ ] `Sonnet / Sol` **C07.02 — Знакомства и друзья**
  - Добавить действия общения, встречи, поддержку, приглашения и расход времени.
  - **Приёмка:** Отношения влияют на реальные возможности; повтор взаимодействия ограничен.

- [ ] `Sonnet / Sol` **C07.03 — Семья и бытовые события**
  - Добавить добровольные семейные сценарии и связанные расходы/обязанности.
  - **Приёмка:** Механика не обязательна для карьеры; отказ не завершает игру.

- [ ] `Sonnet / Sol` **C07.04 — Деловые контакты**
  - Добавить рекомендации, партнёрства, знакомства с клиентами и инвесторами.
  - **Приёмка:** Репутация и контакты открывают предложения, но не гарантируют успех.

- [ ] `Sonnet / Sol` **C07.05 — Город карточками**
  - Представить районы, услуги, стоимость жилья и транспортные ограничения без 3D.
  - **Приёмка:** Переезд меняет услуги и расходы, а не только фон экрана.

- [ ] `Sonnet / Sol` **C07.06 — Цепочки личных событий**
  - Связать отношения с условиями, последствиями и новостями.
  - **Приёмка:** Выбор сохраняется; NPC не реагирует на событие, которого не было.

- [ ] `Opus / Astra` **C07.07 — UI и баланс социальных систем**
  - Показать отношения, историю, время и прогноз расходов; проверить необязательность.
  - **Приёмка:** Игрок может игнорировать социальную систему и продолжить карьеру.


## C08 — Расширенная экономика и долгосрочная поддержка

*C6   /   C08   /   LIFE • P2*

Вход:  C05; C07  |  Область: Gameplay/Economy; Business; Infrastructure

Результат эпика:  Поздняя игра даёт новые решения, а обновления не разрушают сейвы.

- [ ] `Opus / Astra` **C08.01 — Кредиты**
  - Ввести основной долг, процент, график, лимиты и просрочку; значения согласовать перед кодом.
  - **Приёмка:** Погашение уменьшает долг, проценты не начисляются дважды; отказ не ломает базовый цикл.

- [ ] `Opus / Astra` **C08.02 — Инвестиции**
  - Добавить вымышленные активы и сценарный риск; отделить кошелёк, портфель и стоимость.
  - **Приёмка:** Доход не гарантирован; покупка/продажа не создаёт арбитража.

- [ ] `Opus / Astra` **C08.03 — Расширенные компании**
  - Добавить типы бизнеса, роли руководителей, партнёров и доли владения.
  - **Приёмка:** Доля и прибыль отражаются в отчёте; нельзя продать одну долю повторно.

- [ ] `Sonnet / Sol` **C08.04 — Долгосрочные цели**
  - Добавить финансовую свободу, карьерные вершины и наследие без принудительного конца.
  - **Приёмка:** После выполнения цели можно продолжать жизнь или выбрать новое прохождение.

- [ ] `Sonnet / Sol` **C08.05 — Обновления контента**
  - Создать процесс версионирования, миграций, регрессионных фикстур и отката релизов.
  - **Приёмка:** Старые сейвы читаются; удалённые ID имеют явную замену или поддержку.

- [ ] `Sonnet / Sol` **C08.06 — Проверка новых профессий**
  - Автоматизировать smoke-тест каждого пакета, ссылки, локализацию и основные циклы.
  - **Приёмка:** Добавление профессии не ломает предыдущие; сборка отклоняет битый контент.

- [ ] `Opus / Astra` **C08.07 — Цикл улучшений**
  - По данным тестирования выбирать следующие профессии, события и UX; проверить релизные показатели.
  - **Приёмка:** Приоритеты опираются на измерения, а не на обещание всех профессий в одном обновлении.


---

# Часть D — Ages

Новые задачи P3. Количественные минимумы и критерии D приведены в GDD §24. Не создавать пустые классы и каталоги до соответствующего этапа.

## D01 — Контракт эпох и режимов

*Этап D0 / Ages / P3*

**Вход:** C01, C06, C08; A4 и B3 завершены  
**Область:** `Gameplay/Eras; Application/Sessions; Content/Definitions`  
**Результат эпика:** Современность, Classic и будущие пакеты не изменяют правила друг друга.

- [ ] `Opus / Astra` **D01.01 — ADR по режимам**
  - Зафиксировать Classic, Modern Career, Era Sandbox (основная новая игра, случайная эпоха по умолчанию), Chronicle и Challenge, границы сессии и исключения фиксированных режимов.
  - **Приёмка:** ADR содержит таблицу правил, зависимостей и примеры старых сейвов.

- [ ] `Opus / Astra` **D01.02 — ModeId**
  - Ввести типизированные идентификаторы режима и feature capabilities; значения старых сейвов задавать явно.
  - **Приёмка:** Classic не получает вкладок, событий и правил Ages.

- [ ] `Opus / Astra` **D01.03 — EraDefinition**
  - Добавить ID эпохи, локализацию, календарь, экономику, регион, тему, стартовые сценарии и допустимые переходы.
  - **Приёмка:** Два разных определения загружаются без ветвления по локализованному названию.

- [ ] `Opus / Astra` **D01.04 — RegionDefinition**
  - Описать регион, набор ресурсных тегов, технологии и доступные каналы вестей.
  - **Приёмка:** Один и тот же товар может быть доступен в одном регионе и отсутствовать в другом.

- [ ] `Opus / Astra` **D01.05 — EraContext**
  - Передавать неизменяемый контекст эпохи и региона через Application session в правила.
  - **Приёмка:** Две тестовые сессии с разными эпохами не влияют друг на друга.

- [ ] `Sonnet / Sol` **D01.06 — Проверка доступности**
  - Проверять эпоху, регион, технологии и режим в обработчике команд, а не только UI.
  - **Приёмка:** Прямой вызов команды покупки ПК в каменном веке не меняет состояние.

- [ ] `Opus / Astra` **D01.07 — Сценарий новой жизни**
  - Расширить ScenarioDefinition эпохой, регионом, датой, стартовыми активами, целями и eligibleForRandomStart; обычный старт не фиксирует профессию навсегда.
  - **Приёмка:** Стартовая жизнь создаётся по одному сценарию; повтор с тем же seed воспроизводим.

- [ ] `Sonnet / Sol` **D01.08 — Современный пакет**
  - Обернуть контент B/C в modern без смены формул и ID.
  - **Приёмка:** Golden fixtures A/B/C до и после рефакторинга совпадают по игровым результатам.

- [ ] `Sonnet / Sol` **D01.09 — Публичные запросы**
  - Добавить запросы списка эпох, регионов, сценариев и причин недоступности.
  - **Приёмка:** UI получает готовую модель и не обращается к сырым каталогам.

- [ ] `Opus / Astra` **D01.10 — Контракт расширения**
  - Обновить ERAS.md и PROJECT_STRUCTURE.md с примерами регистрации новой эпохи.
  - **Приёмка:** Добавление тестового пакета не требует правки Classic и верхнего дерева слоёв.


## D02 — Контент-пакеты и валидаторы

*Этап D0 / Ages / P3*

**Вход:** D01  
**Область:** `Infrastructure/Content; Content/Eras; Editor`  
**Результат эпика:** Пакеты добавляются независимо, проверяются до сборки.

- [ ] `Opus / Astra` **D02.01 — Манифест пакета**
  - Определить EraManifest с версией, зависимостями, каталогами, asset refs и минимальной схемой сейва.
  - **Приёмка:** Отсутствующая зависимость приводит к понятной ошибке, не к частичной загрузке.

- [ ] `Sonnet / Sol` **D02.02 — Пространства ID**
  - Зафиксировать префиксы эпох и общих определений; сохранить исходные modern ID через алиасы.
  - **Приёмка:** Валидатор отклоняет коллизии и не требует переименования действующих ID.

- [ ] `Sonnet / Sol` **D02.03 — Импорт каталогов**
  - Расширить CSV/JSON импорт для эпох, регионов, технологий, сценариев и новостей.
  - **Приёмка:** Пакет импортируется повторно без дублирования записей.

- [ ] `Opus / Astra` **D02.04 — Типизированный snapshot**
  - Собирать immutable каталог активной сессии с фильтрами EraContext.
  - **Приёмка:** Модификация внешнего файла не меняет уже загруженные runtime-объекты.

- [ ] `Sonnet / Sol` **D02.05 — Проверка ссылок**
  - Проверять профессии, ресурсы, инструменты, эффекты, сценарии, локализацию и темы.
  - **Приёмка:** Ошибка содержит файл, строку/ID и отсутствующую ссылку.

- [ ] `Opus / Astra` **D02.06 — Проверка графа**
  - Найти циклы prerequisites, отсутствующие корни и недостижимые цели.
  - **Приёмка:** Фикстура с циклом и недостижимой профессией отклоняется до сборки.

- [ ] `Sonnet / Sol` **D02.07 — Проверка анахронизмов**
  - Проверять пересечения тегов эпохи, региона и технологий для требований и наград.
  - **Приёмка:** Предмет будущего в обычном раннем сценарии отклоняется; явно фантастический сценарий допустим.

- [ ] `Sonnet / Sol` **D02.08 — Локализация**
  - Добавить шаблоны названий единиц, профессий, календарей и каналов EN/UK/RU.
  - **Приёмка:** Все обязательные ключи разрешаются; параметры шаблонов согласованы.

- [ ] `Sonnet / Sol` **D02.09 — Пакетный CLI**
  - Добавить editor/CI команду validate-all-eras с отчётом по пакетам.
  - **Приёмка:** Неуспешная валидация возвращает ненулевой код завершения.

- [ ] `Sonnet / Sol` **D02.10 — Версии контента**
  - Поддержать явное сопоставление удалённых и переименованных ID.
  - **Приёмка:** Старый тестовый слот загружается либо получает диагностируемый статус без потери данных.


## D03 — Календарь, мир и ресурсы

*Этап D0 / Ages / P3*

**Вход:** D01, D02  
**Область:** `Gameplay/Time; World; Simulation`  
**Результат эпика:** Время и контекст мира едины для всех систем.

- [ ] `Opus / Astra` **D03.01 — CalendarDefinition**
  - Добавить параметры отображения дней, сезонов и годов; сохранять исходное игровое время в минутах.
  - **Приёмка:** Формат эпохи не меняет порядок расчётных границ.

- [ ] `Opus / Astra` **D03.02 — WorldState**
  - Хранить сезон, ресурсы региона, спрос, технологии, инфраструктуру и активные модификаторы.
  - **Приёмка:** Round-trip сохраняет состояние и не применяет модификаторы второй раз.

- [ ] `Sonnet / Sol` **D03.03 — Ресурсные профили**
  - Задать минимумы, максимумы, восполнение и сезонные коэффициенты запасов.
  - **Приёмка:** Запас не уходит ниже нуля при одновременных действиях.

- [ ] `Opus / Astra` **D03.04 — Порядок тиков**
  - Зафиксировать порядок календарных границ, обновлений ресурсов, рынка и событий.
  - **Приёмка:** Прогон 30 дней по одному и одним длинным действием даёт одинаковые периодические результаты без выбора игрока.

- [ ] `Opus / Astra` **D03.05 — Длинные действия**
  - Ввести пропуск игровых дней с остановкой на блокирующих событиях и завершением частичного прогресса.
  - **Приёмка:** После решения действие продолжимо; время и ресурсы не списаны дважды.

- [ ] `Sonnet / Sol` **D03.06 — Сезонность**
  - Добавить применение сезонных множителей к доступности и урожаю.
  - **Приёмка:** Переход сезона меняет только предназначенные параметры, не базовый XP.

- [ ] `Sonnet / Sol` **D03.07 — Региональные ограничения**
  - Фильтровать доступность сырья, технологий и рынков по региону.
  - **Приёмка:** Сценарий без руды не генерирует обычную добычу руды.

- [ ] `Sonnet / Sol` **D03.08 — Мировые модификаторы**
  - Ввести длительность, приоритет, правила суммирования и восстановление после окончания.
  - **Приёмка:** Два события не дают бесконечного множителя; истёкший эффект удаляется ровно один раз.

- [ ] `Opus / Astra` **D03.09 — Детерминизм**
  - Разделить seed/RNG для мира, рынка и личных событий либо документировать единую последовательность.
  - **Приёмка:** Повторный прогон и reload воспроизводят одинаковую историю команд.

- [ ] `Sonnet / Sol` **D03.10 — Производительность**
  - Замерить ускоренный прогон игрового года на целевых сборках; исключить цикл по каждой минуте.
  - **Приёмка:** Отчёт показывает время, память и отсутствие зависания UI; порог согласован по профилированию.


## D04 — Экономические модели и быт

*Этап D0 / Ages / P3*

**Вход:** D02, D03  
**Область:** `Gameplay/Economy; Inventory; Equipment; Characters`  
**Результат эпика:** Ресурсный обмен, локальные деньги и современные расчёты работают на общем ядре.

- [ ] `Opus / Astra` **D04.01 — Типизированные количества**
  - Определить AssetId, UnitId, целочисленное количество и безопасную арифметику.
  - **Приёмка:** Нельзя сложить пищу с кредитами или получить отрицательное количество при переполнении.

- [ ] `Opus / Astra` **D04.02 — EconomyModel**
  - Ввести capabilities для обмена, кошелька, зарплаты, банка и квот.
  - **Приёмка:** Classic сохраняет исходный Wallet; ранняя эпоха может не иметь банка.

- [ ] `Sonnet / Sol` **D04.03 — Ресурсный инвентарь**
  - Хранить стеки ресурсов, единицы, доступные и зарезервированные количества.
  - **Приёмка:** Нельзя потратить зарезервированные или отсутствующие ресурсы.

- [ ] `Opus / Astra` **D04.04 — Атомарный обмен**
  - Реализовать двустороннюю сделку с проверкой, списанием и зачислением в одной транзакции.
  - **Приёмка:** Нехватка ресурса любой стороны не меняет остатки; повтор команды не создаёт товары.

- [ ] `Sonnet / Sol` **D04.05 — Производственный рецепт**
  - Ввести входные ресурсы, выход, время, инструмент, требования и качество.
  - **Приёмка:** Недостаточные материалы не расходуются; выход соответствует рецепту и ограничениям.

- [ ] `Sonnet / Sol` **D04.06 — Износ инструментов**
  - Добавить настройку ресурса инструмента, ремонта и замены по эпохам.
  - **Приёмка:** При износе действие останавливается предсказуемо; бесплатный базовый путь не блокируется.

- [ ] `Sonnet / Sol` **D04.07 — Хранение и порча**
  - Включать сроки хранения ресурсов только для нужных эпох, обрабатывать границы дней.
  - **Приёмка:** Одинаковая партия портится один раз, не после каждой загрузки.

- [ ] `Sonnet / Sol` **D04.08 — Потребности эпохи**
  - Конфигурировать максимум две дополнительные потребности в первой версии пакета.
  - **Приёмка:** Неактивная потребность не расходуется и не отображается.

- [ ] `Sonnet / Sol` **D04.09 — Базовое восстановление**
  - Определить доступный низкорисковый способ еды/отдыха и заработка для каждого пакета.
  - **Приёмка:** Автотест восстанавливает персонажа с нулевым капиталом и сломанным инструментом.

- [ ] `Opus / Astra` **D04.10 — Балансовый журнал**
  - Расширить журнал типами активов и причинами изменений; не суммировать несопоставимые валюты.
  - **Приёмка:** Каждая сделка прослеживается; отчёт показывает локальные единицы.


## D05 — Технологии и эволюция профессий

*Этап D0 / Ages / P3*

**Вход:** D02, D03, D04, C01  
**Область:** `Gameplay/Technology; Careers; Skills`  
**Результат эпика:** Профессии открываются, меняются и теряют спрос вслед за технологиями.

- [ ] `Opus / Astra` **D05.01 — TechnologyDefinition**
  - Задать условия, prereq, региональные ограничения, окно доступности и эффекты.
  - **Приёмка:** Недоступное окно или отсутствующая предпосылка блокируют открытие.

- [ ] `Opus / Astra` **D05.02 — Граф технологий**
  - Реализовать доступные, изучаемые, открытые и распространённые технологии.
  - **Приёмка:** Нельзя открыть дочерний метод до родительского.

- [ ] `Opus / Astra` **D05.03 — Распространение**
  - Ввести задержку освоения по региону и событиям, без реального времени.
  - **Приёмка:** Технология может быть открыта в одном регионе и ещё недоступна в другом.

- [ ] `Sonnet / Sol` **D05.04 — Влияние на рынок**
  - Добавить bounded-модификаторы спроса, производства и требований профессий.
  - **Приёмка:** Технология меняет только объявленные показатели и не обнуляет рынок.

- [ ] `Sonnet / Sol` **D05.05 — Доступность профессий**
  - Фильтровать профессии, ранги, действия и товары по активным технологиям.
  - **Приёмка:** Роль механика открывается после нужного метода; старые профессии не исчезают из истории.

- [ ] `Sonnet / Sol` **D05.06 — Таблица родственных навыков**
  - Задать переносимый XP и коэффициенты совместимости по переходам.
  - **Приёмка:** Перенос учитывает максимальный уровень, не создаёт бесконечный XP.

- [ ] `Opus / Astra` **D05.07 — Переобучение**
  - Реализовать команду перехода с затратами, временем и закрытием обязательств.
  - **Приёмка:** Переход недоступен до выполнения требований; история прежней профессии сохранена.

- [ ] `Opus / Astra` **D05.08 — Защита от фарма переходов**
  - Записывать одноразовый зачёт квалификации по целевому навыку и источнику.
  - **Приёмка:** Цикл A→B→A→B не повторяет награду за тот же XP.

- [ ] `Sonnet / Sol` **D05.09 — Устаревание**
  - Добавить снижение спроса, альтернативные ниши и рекомендации переобучения.
  - **Приёмка:** После автоматизации прежняя профессия остаётся доступной хотя бы в базовой форме либо есть безопасная альтернатива.

- [ ] `Opus / Astra` **D05.10 — Тест эволюции**
  - Создать сценарий технологического рубежа с тремя маршрутами игрока.
  - **Приёмка:** На фиксированном seed видны разные последствия сохранения ремесла, переобучения и инвестиции.


- [ ] `Opus / Astra` **D05.11 — Исторические типы занятости**
  - Расширить модель C01: роль общины, ученичество, мастерская, поручение, наём, самостоятельное занятие, ресурсное соглашение; не навязывать HR и зарплату ранним эпохам.
  - **Приёмка:** Один жизненный цикл поддерживает общину и современный договор; UI и выплаты соответствуют эпохе.

- [ ] `Opus / Astra` **D05.12 — Локальный рынок занятий**
  - Генерировать предложения по эпохе, региону, технологиям, спросу и новостям с разными профессиями, работодателями и самостоятельными занятиями.
  - **Приёмка:** Нет анахронизмов; изменение спроса меняет набор предложений; текущая профессия не ограничивает список.

- [ ] `Sonnet / Sol` **D05.13 — Смена работы во всех эпохах**
  - Переиспользовать найм, прекращение обязательств и историю C01; адаптировать проверку требований и оплату в натуре, монетах, кредитах/квотах.
  - **Приёмка:** Смена профессии в одном слоте сохраняет ресурсы и навыки, оплачивает выполненную работу один раз.

- [ ] `Sonnet / Sol` **D05.14 — Валидатор доступности труда**
  - Проверять минимум два стартовых предложения/занятия разных профессий, два источника труда, достижимый двусторонний переход и безопасный выход из безработицы в каждом обычном сценарии.
  - **Приёмка:** Пакет без альтернативной профессии или с недостижимым переходом не допускается к выпуску.


## D06 — Мировые события и новости эпох

*Этап D0 / Ages / P3*

**Вход:** D03, D04, D05, B07  
**Область:** `Gameplay/Events; World; Application/Queries; Content`  
**Результат эпика:** Вести отражают реальные изменения симуляции, а не случайные тексты.

- [ ] `Opus / Astra` **D06.01 — WorldEventDefinition**
  - Добавить scope, условия, временное окно, длительность, вес, cooldown, эффекты и шаблон вести.
  - **Приёмка:** Некорректный диапазон или отсутствующий шаблон отклонён.

- [ ] `Sonnet / Sol` **D06.02 — Фильтр событий**
  - Проверять эпоху, регион, сезон, технологии и состояние мира.
  - **Приёмка:** В каменном веке не возникают новости о фондовом рынке или интернет-платформе.

- [ ] `Opus / Astra` **D06.03 — Выбор события**
  - Определить детерминированную выборку и приоритет уникальных событий.
  - **Приёмка:** Повтор reload не выбирает новый исход уже обработанного дня.

- [ ] `Opus / Astra` **D06.04 — Атомарное применение**
  - Связать событие и транзакцию изменения мира стабильным eventInstanceId.
  - **Приёмка:** Двойной вызов не повторяет падение спроса или выдачу ресурсов.

- [ ] `Opus / Astra` **D06.05 — Длительность эффекта**
  - Планировать снятие временного модификатора и обрабатывать его на временной границе.
  - **Приёмка:** После окончания ярмарки цена возвращается к базовой с учётом прочих факторов.

- [ ] `Sonnet / Sol` **D06.06 — NewsEntry**
  - Хранить ссылку на событие, timestamp, канал, параметры и область действия.
  - **Приёмка:** Запись соответствует фактическому модификатору и доступна после reload.

- [ ] `Sonnet / Sol` **D06.07 — Каналы информации**
  - Реализовать устные вести, объявления, газету, радио и цифровую ленту через определения.
  - **Приёмка:** Интерфейс не показывает современный канал в несовместимой эпохе.

- [ ] `Sonnet / Sol` **D06.08 — Задержка доставки**
  - Хранить момент события и момент появления новости независимо.
  - **Приёмка:** Новость приходит в срок; изменение мира не применяется второй раз.

- [ ] `Sonnet / Sol` **D06.09 — Личные решения**
  - Подключить события выбора B07 к мировым условиям, отделить неблокирующую ленту.
  - **Приёмка:** Непрочитанная новость не останавливает действия; выбор сохраняется.

- [ ] `Sonnet / Sol` **D06.10 — История и фильтры**
  - Добавить категории, прочитано/непрочитано и ограничение размера архива без удаления ключевых событий.
  - **Приёмка:** Можно найти технологический рубеж и его последствия после перехода главы.

- [ ] `Sonnet / Sol` **D06.11 — Достоверность и редактура**
  - Ввести факт/вымысел, source note для фактов и редакторскую проверку чувствительных тем.
  - **Приёмка:** Непроверенное историческое событие не маркируется фактом; будущие сценарии обозначены как вымысел.

- [ ] `Sonnet / Sol` **D06.12 — Регресс частоты**
  - Прогнать разные seed, регионы и состояния, измерить повторы и последствия.
  - **Приёмка:** Ни одно блокирующее событие не нарушает лимит; уникальные не повторяются.


## D07 — Сохранения, выбор эпохи и UI

*Этап D0 / Ages / P3*

**Вход:** D01–D06, C06  
**Область:** `Infrastructure/Persistence; Presentation; Application/Sessions`  
**Результат эпика:** Новые эпохи доступны из меню, старые жизни остаются совместимыми.

- [ ] `Opus / Astra` **D07.01 — Расширение SaveData**
  - Добавить modeId, eraId, regionId, scenarioId, WorldState, TechnologyState, версии контента, seed, selectionMode, generatorVersion и requestId стартового плана; сохранить занятость и историю профессий.
  - **Приёмка:** Новые поля сериализуются и читаются без потерь.

- [ ] `Opus / Astra` **D07.02 — Миграция A/B/C**
  - Сопоставить старые сейвы с modern и исходным режимом; заполнить только необходимые defaults.
  - **Приёмка:** Фикстуры A/B/C открываются с теми же деньгами, XP, предметами и обязательствами.

- [ ] `Sonnet / Sol` **D07.03 — Отсутствующий пакет**
  - Возвращать диагностируемый статус недоступной эпохи и сохранять исходный файл.
  - **Приёмка:** Загрузка не подменяет эпоху, не удаляет предметы и не перезаписывает слот.

- [ ] `Sonnet / Sol` **D07.04 — Экран выбора режима**
  - В Ages основная кнопка «Новая игра» запускает Era Sandbox; Classic, Modern, Chronicle и Challenge доступны отдельными пунктами.
  - **Приёмка:** Classic запускается прежним маршрутом; основная кнопка не заставляет выбирать режим или эпоху при включённой случайности.

- [ ] `Sonnet / Sol` **D07.05 — Карточки эпох**
  - В ручном режиме отображать регион, профессии, основные механики, цели и статус пакета.
  - **Приёмка:** Доступная эпоха выбирается напрямую при отключённой галочке; случайный старт обходит экран выбора.

- [ ] `Sonnet / Sol` **D07.06 — Старт сценария**
  - Создавать новый слот по валидированному стартовому плану: случайная эпоха/регион/сценарий либо ручной выбор эпохи и необязательный выбор остальных параметров. Профессию можно освоить и сменить после старта.
  - **Приёмка:** Отмена не создаёт частичный сейв и не меняет текущую жизнь; случайная эпоха не требует выбора профессии.

- [ ] `Sonnet / Sol` **D07.07 — Навигация по capabilities**
  - Формировать вкладки из доступных систем с устойчивыми route ID.
  - **Приёмка:** У каменного века нет банка/ПО; modern UI сохраняет свои вкладки.

- [ ] `Sonnet / Sol` **D07.08 — Тематизация**
  - Подключить палитру, иконки и терминологию через ThemeDefinition, не дублировать экраны.
  - **Приёмка:** Смена пакета обновляет оформление без утечки ассетов между сессиями.

- [ ] `Sonnet / Sol` **D07.09 — Лента вестей**
  - Реализовать карточки новостей, время события, эффект, фильтры и переход к затронутой системе.
  - **Приёмка:** Весть об изменении спроса открывает соответствующие профессии/рынок.

- [ ] `Sonnet / Sol` **D07.10 — Адаптивность и локализация**
  - Проверить portrait, wide layout, клавиатуру, touch, длинные строки, локальные единицы и календарь.
  - **Приёмка:** Нет обрезания критичных данных на целевых размерах; EN/UK/RU работают.

- [ ] `Sonnet / Sol` **D07.12 — Настройка случайной эпохи**
  - Добавить в профиль GameplaySettings.randomEraOnNewGame = true и галочку «Случайная эпоха при новой игре», подсказку, сохранение и сброс.
  - **Приёмка:** Чистая установка, миграция отсутствующего поля и сброс дают true; выключенное значение переживает перезапуск.

- [ ] `Sonnet / Sol` **D07.13 — Каталог кандидатов случайного старта**
  - Фильтровать выпущенные, валидные, совместимые и доступные по правам пакеты с безопасным обычным сценарием.
  - **Приёмка:** Тестовые, повреждённые, недоступные DLC и эпохи без сценария исключены; при нуле кандидатов сейв не создаётся.

- [ ] `Opus / Astra` **D07.14 — Детерминированный выбор эпохи**
  - Выбирать равновероятно эпоху, затем совместимый регион/сценарий; выделить независимый поток RNG, новый seed для новой жизни.
  - **Приёмка:** Фиксированный seed воспроизводит выбор; число сценариев не меняет вес эпохи; повторы допустимы; одна эпоха работает.

- [ ] `Sonnet / Sol` **D07.15 — Единый маршрут новой игры**
  - При true основной старт пропускает выбор эпохи; при false открывает ручной выбор; режимы Classic/Modern/Chronicle/Challenge сохраняют фиксированные правила.
  - **Приёмка:** Оба пути создают валидный стартовый план; настройка не влияет на Continue или фиксированный сценарий.

- [ ] `Sonnet / Sol` **D07.16 — Карточка прибытия**
  - После случайного старта показать эпоху, дату/сезон, регион, ресурсы, доступные профессии и переход на рынок труда.
  - **Приёмка:** Игрок попадает в жизнь без выбора обязательной профессии и понимает, где искать работу.

- [ ] `Opus / Astra` **D07.17 — Атомарное создание слота**
  - Проверять NewLifeStartPlan, фиксировать seed, эпоху и requestId; блокировать повтор, отменять частичную запись при сбое.
  - **Приёмка:** Двойной клик, повтор команды и сбой записи не создают дубликат; существующий слот не повреждён.

- [ ] `Sonnet / Sol` **D07.18 — Не рандомизировать загрузку**
  - Загрузка использует сохранённый eraId и план старта, а не текущий пул; смена галочки и установка нового пакета не меняют мир.
  - **Приёмка:** Сейв возвращается в ту же эпоху, с той же работой, ресурсами и новостями.

- [ ] `Sonnet / Sol` **D07.19 — Тесты распределения и крайних случаев**
  - Проверить все доступные эпохи на серии фиксированных seed, равный вес по эпохам, одну/ноль эпох, удаление пакета, DLC и миграции.
  - **Приёмка:** Детерминированные тесты и отчёт о распределении проходят без зависимости от текущего времени.

- [ ] `Sonnet / Sol` **D07.20 — Сквозной UX настроек**
  - Пройти свежая установка → случайная новая игра → Continue → выключить галочку → ручной старт → перезапуск → сброс настроек.
  - **Приёмка:** На Android/Web/Windows оба маршрута работают, сохранённые жизни неизменны, тексты локализованы.

- [ ] `Opus / Astra` **D07.11 — Gate D0**
  - Запустить миграции, детерминированный прогон, проверки контента и сборки.
  - **Приёмка:** Classic и modern проходят прежние тесты, тестовый второй пакет не нарушает ядро.


## D08 — Каменный век — пилот Ages

*Этап D1 / Ages / P3*

**Вход:** D07  
**Область:** `Content/Eras/stone_age; Gameplay/Actions; Presentation`  
**Результат эпика:** Отдельная завершённая жизнь с добычей, ремеслом, обменом и вестями.

- [ ] `Sonnet / Sol` **D08.01 — Профессии и ранги**
  - Добавить собирателя, следопыта, изготовителя орудий; по 4 ранга минимум.
  - **Приёмка:** Каждая профессия имеет собственные навыки и путь к высшему рангу.

- [ ] `Sonnet / Sol` **D08.02 — Добыча и поиск**
  - Добавить сбор пищи и сырья, исследование доступных мест, сезонные результаты.
  - **Приёмка:** Сбор учитывает запас региона, инструмент, время и навык.

- [ ] `Sonnet / Sol` **D08.03 — Ремесло**
  - Добавить обработку камня/дерева и изготовление инструментов через рецепты.
  - **Приёмка:** Улучшение инструмента меняет эффективность; входные материалы расходуются один раз.

- [ ] `Sonnet / Sol` **D08.04 — Обмен и община**
  - Реализовать обмен ресурсами, вклад в общину и репутацию без обязательного кошелька.
  - **Приёмка:** Сделка и помощь имеют различимые последствия; при нулевом запасе есть путь восстановления.

- [ ] `Sonnet / Sol` **D08.05 — Укрытие и быт**
  - Добавить базовое укрытие, отдых, запас пищи и сезонные условия.
  - **Приёмка:** Комфорт и сохранность запасов влияют на выживание без постоянной микрорутины.

- [ ] `Sonnet / Sol` **D08.06 — Методы и знания**
  - Добавить минимум 8 методов с предпосылками и обучением у наставника.
  - **Приёмка:** Каждый метод открывает действие, инструмент или полезное улучшение.

- [ ] `Sonnet / Sol` **D08.07 — Вести и события**
  - Создать 20 событий и 12 шаблонов вестей: сезоны, ресурсы, ремесло, община.
  - **Приёмка:** Каждая весть связана с изменением; события не содержат современных институтов.

- [ ] `Sonnet / Sol` **D08.08 — Стартовые сценарии**
  - Сделать 2 сценария с разными запасами и специализацией; цели по каждой профессии.
  - **Приёмка:** Оба сценария можно закончить без современных механик.

- [ ] `Sonnet / Sol` **D08.09 — Контентный минимум**
  - Довести каталог до 15 действий, 20 предметов/ресурсов, 3 профессий и валидной локализации.
  - **Приёмка:** Валидатор подтверждает минимум и достижимость всех целей.

- [ ] `Opus / Astra` **D08.10 — Баланс и уникальный UI**
  - Настроить понятные ресурсы, подсказки обмена, вестей и инструментов.
  - **Приёмка:** Playtest проходит первые 10 минут и значимую цель; нет банка, ПО и вакансий modern; локальные занятия в общине доступны.

- [ ] `Sonnet / Sol` **D08.12 — Занятия в общине и смена ремесла**
  - Добавить поручения общины, ученичество и самостоятельный сбор/ремесло; оплата долей продукта или ресурсами; минимум два разных доступных занятия.
  - **Приёмка:** В одной жизни игрок переходит собиратель → изготовитель орудий → следопыт и обратно без современных вакансий и утраты навыков.

- [ ] `Opus / Astra` **D08.11 — Gate D1**
  - Собрать Android/Web/Windows и пройти Classic, modern и stone_age.
  - **Приёмка:** Обе эпохи доступны случайно по умолчанию и вручную через настройки; можно устроиться и сменить занятие внутри каждой жизни, сохранять/возобновлять обе, завершить цели пилота.


## D09 — Раннее земледелие

*Этап D2 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/neolithic; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха neolithic с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D09.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities neolithic; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D09.02 — Профессии**
  - Добавить Земледелец, пастух, гончар; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D09.03 — Основной цикл**
  - Реализовать посев, рост, урожай и хранение; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D09.04 — Второй цикл**
  - Реализовать пастбище и сезонный уход, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D09.05 — Третий цикл**
  - Реализовать гончарные изделия и обмен запасами, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D09.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: полив и улучшение хранения; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D09.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: засуха, неурожай, новый способ полива.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D09.08 — Сценарии и цели**
  - Сделать 2 старта (выжить с малым участком; развить ремесленное хозяйство), цели (хозяйство с устойчивым запасом; мастерство гончара) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D09.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D09.11 — Рынок труда и переходы профессий**
  - Земледелец, пастух, гончар: хозяйства, поручения поселения и самостоятельное ремесло. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D09.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D10 — Ранние металлы и города

*Этап D2 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/early_metals; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха early_metals с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D10.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities early_metals; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D10.02 — Профессии**
  - Добавить Рудокоп, кузнец, перевозчик; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D10.03 — Основной цикл**
  - Реализовать добыча руды, топливо и выплавка; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D10.04 — Второй цикл**
  - Реализовать обработка металла и качество изделий, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D10.05 — Третий цикл**
  - Реализовать перевозка сырья и торговые заказы, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D10.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: металлические инструменты и производственные методы; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D10.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: дефицит топлива, открытие месторождения, спрос на стройку.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D10.08 — Сценарии и цели**
  - Сделать 2 старта (начинающий мастер; перевозчик с ограниченным капиталом), цели (мастерская с устойчивым снабжением; торговая сеть) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D10.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D10.11 — Рынок труда и переходы профессий**
  - Рудокоп, перевозчик, кузнец: рудники, мастерские и торговые поручения. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D10.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D11 — Античный городской мир

*Этап D2 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/classical; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха classical с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D11.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities classical; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D11.02 — Профессии**
  - Добавить Писец, земледелец, ремесленник; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D11.03 — Основной цикл**
  - Реализовать учёт заказов и работа писца; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D11.04 — Второй цикл**
  - Реализовать ремесленная мастерская и ученичество, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D11.05 — Третий цикл**
  - Реализовать общественные заказы и городской рынок, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D11.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: строительные и учётные методы; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D11.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: строительный заказ, перебои поставок, местные правила.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D11.08 — Сценарии и цели**
  - Сделать 2 старта (ученик ремесленника; городской работник), цели (собственная мастерская; выполненный городской проект) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D11.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D11.11 — Рынок труда и переходы профессий**
  - Земледелец, ремесленник, писец: хозяйства, мастерские и местные заказы. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D11.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D12 — Средневековый мир

*Этап D2 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/medieval; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха medieval с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D12.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities medieval; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D12.02 — Профессии**
  - Добавить Подмастерье, пекарь, ткач; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D12.03 — Основной цикл**
  - Реализовать долгое ученичество и экзамен мастера; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D12.04 — Второй цикл**
  - Реализовать ремесленные рецепты и качество партии, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D12.05 — Третий цикл**
  - Реализовать ярмарки, цеховые правила и клиентские заказы, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D12.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: улучшение инструментов, ремесленных методов и логистики; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D12.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: ярмарка, дефицит сырья, изменение правил цеха.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D12.08 — Сценарии и цели**
  - Сделать 2 старта (подмастерье; начинающий торговец), цели (статус мастера; самостоятельная мастерская) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D12.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D12.11 — Рынок труда и переходы профессий**
  - Подмастерье, пекарь, ткач: цехи, мастера, ярмарки и торговые поручения. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D12.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D13 — Раннее Новое время

*Этап D3 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/early_modern; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха early_modern с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D13.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities early_modern; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D13.02 — Профессии**
  - Добавить Печатник, картограф, корабельный ремесленник; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D13.03 — Основной цикл**
  - Реализовать печать тиражей, материалы и сбыт; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D13.04 — Второй цикл**
  - Реализовать картографические заказы и исследование маршрута, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D13.05 — Третий цикл**
  - Реализовать торговые отправки, сроки и потери груза, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D13.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: улучшение печати, навигации и учёта; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D13.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: рост спроса на издания, задержка доставки, новые правила рынка.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D13.08 — Сценарии и цели**
  - Сделать 2 старта (ученик печатника; торговый агент), цели (успешное издательство; устойчивый маршрут) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D13.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D13.11 — Рынок труда и переходы профессий**
  - Печатник, картограф, корабельный ремесленник: издатели, мастерские, торговые дома. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D13.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D14 — Индустриальная эпоха

*Этап D3 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/industrial; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха industrial с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D14.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities industrial; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D14.02 — Профессии**
  - Добавить Рабочий, механик, машинист; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D14.03 — Основной цикл**
  - Реализовать смены, норма выпуска и оплатa; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D14.04 — Второй цикл**
  - Реализовать станки, износ и ремонт оборудования, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D14.05 — Третий цикл**
  - Реализовать мастерская, массовое производство и транспорт, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D14.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: механизация и переход от ремесла к техническим профессиям; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D14.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: новый станок, поломка, изменение нормы качества.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D14.08 — Сценарии и цели**
  - Сделать 2 старта (рабочий с минимальным инструментом; механик), цели (начальник цеха; рентабельное производство) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D14.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D14.11 — Рынок труда и переходы профессий**
  - Рабочий, механик, машинист: фабрики, объявления и железная дорога. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D14.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D15 — Ранний XX век

*Этап D3 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/modern_early; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха modern_early с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D15.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities modern_early; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D15.02 — Профессии**
  - Добавить Электрик, журналист, радиотехник; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D15.03 — Основной цикл**
  - Реализовать электротехнические заказы и надёжность; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D15.04 — Второй цикл**
  - Реализовать издание газеты, аудитория и распространение, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D15.05 — Третий цикл**
  - Реализовать радиооборудование и техническое обслуживание, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D15.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: электрификация, стандартизация и связь; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D15.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: новый стандарт, рост тиража, перебои электричества.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D15.08 — Сценарии и цели**
  - Сделать 2 старта (ученик техника; редакционный работник), цели (техническая служба; устойчивое издание) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D15.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D15.11 — Рынок труда и переходы профессий**
  - Электрик, журналист, радиотехник: предприятия, редакции и службы. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D15.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D16 — Ранняя цифровая эпоха

*Этап D3 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/digital_dawn; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха digital_dawn с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D16.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities digital_dawn; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D16.02 — Профессии**
  - Добавить Оператор ПК, техник, программист; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D16.03 — Основной цикл**
  - Реализовать дорогое оборудование и вычислительные ограничения; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D16.04 — Второй цикл**
  - Реализовать разработка и распространение ПО на доступных носителях, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D16.05 — Третий цикл**
  - Реализовать обслуживание локальных сетей и лицензирование, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D16.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: новые поколения ПК, сети и инструменты разработки; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D16.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: выход платформы, падение цены памяти, рост спроса на сети.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D16.08 — Сценарии и цели**
  - Сделать 2 старта (владелец старого ПК; техник), цели (издатель ПО; сетевой специалист) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D16.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D16.11 — Рынок труда и переходы профессий**
  - Оператор ПК, техник, программист, продавец и механик: компьютерные компании, магазины, ремонтные мастерские. Добавить два не-IT пути со своими навыками, действиями, рангами и целями. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D16.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D17 — Ближнее будущее

*Этап D4 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/near_future; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха near_future с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D17.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities near_future; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D17.02 — Профессии**
  - Добавить Оператор роботов, специалист AI, техник энергии; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D17.03 — Основной цикл**
  - Реализовать управление роботизированной линией и обслуживание; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D17.04 — Второй цикл**
  - Реализовать обучение/развёртывание вымышленных AI-систем и лимиты вычислений, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D17.05 — Третий цикл**
  - Реализовать энергетические контракты и регулирование автономных систем, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D17.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: роботизация, энергоэффективность и автоматизация; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D17.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: дефицит энергии, изменение лицензии, технологический прорыв.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D17.08 — Сценарии и цели**
  - Сделать 2 старта (оператор с квотой; техник локальной энергии), цели (автономное производство; архитектура AI-системы) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D17.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D17.11 — Рынок труда и переходы профессий**
  - Оператор роботов, специалист AI, техник энергии, специалист услуг и логист: предприятия, службы, логистика. Добавить два самостоятельных нетехнических направления со своими рангами и целями. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D17.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D18 — Далёкое будущее

*Этап D4 / Ages / P3*

**Вход:** D08  
**Область:** `Content/Eras/far_future; Gameplay; Presentation`  
**Результат эпика:** Самостоятельная эпоха far_future с завершёнными профессиональными маршрутами.

- [ ] `Sonnet / Sol` **D18.01 — Манифест и рамки**
  - Описать регион, правила календаря, экономику, каналы вестей и capabilities far_future; задать факт/вымысел и ограничения.
  - **Приёмка:** Пакет загружается отдельно, рамки и редакторские источники записаны в ERAS.md.

- [ ] `Sonnet / Sol` **D18.02 — Профессии**
  - Добавить Техник среды обитания, оператор синтеза, пилот грузовых дронов; минимум 4 ранга на каждую и отдельные требования.
  - **Приёмка:** У каждой роли есть работа, обучение, инструменты и достижимый высший ранг.

- [ ] `Sonnet / Sol` **D18.03 — Основной цикл**
  - Реализовать поддержание среды обитания и замкнутых циклов ресурсов; переиспользовать общие действия и добавить обработчик только при необходимости.
  - **Приёмка:** Входы, время, выходы и отказы проверены тестами; цикл отличается от modern.

- [ ] `Sonnet / Sol` **D18.04 — Второй цикл**
  - Реализовать энергетические установки и лимиты мощности, включая необходимые предметы и навыки.
  - **Приёмка:** Улучшение навыка или инструмента меняет результат; отсутствуют бесконечные выплаты.

- [ ] `Sonnet / Sol` **D18.05 — Третий цикл**
  - Реализовать грузовые маршруты и автономные колониальные проекты, стоимость/ресурсы и риск по правилам эпохи.
  - **Приёмка:** Есть успешный и неуспешный сценарий; итог виден в журнале.

- [ ] `Sonnet / Sol` **D18.06 — Технологический рубеж**
  - Добавить минимум 8 методов/технологий: синтез, автономные системы и развитие инфраструктуры; связать открытие с доступностью работ.
  - **Приёмка:** Один рубеж меняет рынок и даёт путь переобучения; prerequisites проверены.

- [ ] `Sonnet / Sol` **D18.07 — События и вести**
  - Добавить минимум 20 событий и 12 шаблонов вестей: задержка груза, перебой среды, открытие технологии.
  - **Приёмка:** Системные эффекты отражены в ленте, условия и cooldown проходят тесты.

- [ ] `Sonnet / Sol` **D18.08 — Сценарии и цели**
  - Сделать 2 старта (техник жилого модуля; оператор установки), цели (устойчивая колониальная система; автономный комплекс) и минимум одну цель для каждой роли.
  - **Приёмка:** Стартовые условия различаются; пройти цели можно без недоступных активов.

- [ ] `Sonnet / Sol` **D18.09 — Наполнение и оформление**
  - Минимум 15 рабочих действий и 20 предметов/ресурсов; добавить тему, подсказки и EN/UK/RU.
  - **Приёмка:** Валидатор подтверждает объём, локализацию и отсутствие несовместимых технологий.

- [ ] `Sonnet / Sol` **D18.11 — Рынок труда и переходы профессий**
  - Техник среды, пилот дронов, оператор синтеза, координатор снабжения и специалист быта колонии: кооперативы, службы и ресурсные соглашения. Добавить два самостоятельных нетехнических направления со своими рангами и целями. Подключить местные предложения, требования, найм/соглашение, график, вознаграждение, увольнение и самостоятельные занятия.
  - **Приёмка:** Каждая профессия имеет путь к работе/оплате; обычный старт даёт минимум два доступных занятия разных профессий; в одном сейве можно перейти между двумя профессиями в обе стороны, пройти reload и получить оплату без дублей. Случайный и ручной старт пакета проверены.

- [ ] `Opus / Astra` **D18.10 — Gate пакета**
  - Прогнать старт, развитие каждой профессии, трудную ситуацию, смену профессии, reload и целевые сборки.
  - **Приёмка:** Нет блокирующих дефектов; базовый путь восстановления работает; пакет можно выпускать отдельно.


## D19 — Хроника, наследие и переход эпох

*Этап D5 / Ages / P3*

**Вход:** D08, D09–D18 (для полного релиза; разработка пилота после D08), C06  
**Область:** `Gameplay/Legacy; Application/Sessions; Infrastructure/Persistence`  
**Результат эпика:** Связанные жизни без переноса несовместимых активов и двойных наград.

- [ ] `Opus / Astra` **D19.01 — Модель хроники**
  - Ввести ChronicleId, ChapterId, activeSlotId, archiveSlotIds, достигнутые цели и историю переходов.
  - **Приёмка:** После reload активная глава единственна и архивы доступны для чтения.

- [ ] `Sonnet / Sol` **D19.02 — Отчёт жизни**
  - Сформировать статистику карьеры, навыков, локальных активов, целей и событий.
  - **Приёмка:** Результат не смешивает валюты и ресурсы разных эпох.

- [ ] `Sonnet / Sol` **D19.03 — Выбор завершения**
  - Добавить действия продолжить жизнь, завершить главу, начать другую.
  - **Приёмка:** Нельзя потерять сейв при отмене; достижение цели не завершает жизнь принудительно.

- [ ] `Sonnet / Sol` **D19.04 — Граф глав**
  - Использовать nextEraIds и фильтр установленных пакетов, разрешить пропуск промежуточных эпох.
  - **Приёмка:** Недоступный пакет не ломает хронику; sandbox позволяет выбор назад без изменения истории.

- [ ] `Opus / Astra` **D19.05 — LegacyDefinition**
  - Описать перенос достижений, записей, косметики и ограниченных сценарных бонусов.
  - **Приёмка:** Деньги, техника, компании и незавершённые контракты не переносятся по умолчанию.

- [ ] `Sonnet / Sol` **D19.06 — Совместимые активы**
  - Описать необязательную явную таблицу переноса только для близких эпох; не включать в пилот.
  - **Приёмка:** Без явного правила актив отклоняется; суммарные ограничения документированы.

- [ ] `Opus / Astra` **D19.07 — План перехода**
  - Создать preview нового слота, наследия и утрачиваемых локальных возможностей.
  - **Приёмка:** Preview не изменяет исходный слот и показывает локальный стартовый баланс.

- [ ] `Opus / Astra` **D19.08 — Транзакция перехода**
  - Сохранить новый слот и профиль по transitionId, архивировать прежний только после успешной записи.
  - **Приёмка:** Прерывание на каждой границе операции восстанавливает один согласованный результат.

- [ ] `Opus / Astra` **D19.09 — Защита от повторов**
  - Записывать применённые transitionId и одноразовые бонусы в профиль.
  - **Приёмка:** Повтор команды или двойной клик не выдаёт наследие второй раз.

- [ ] `Sonnet / Sol` **D19.10 — UI хроники**
  - Показать timeline глав, вехи, исторические новости, переход и продолжение жизни.
  - **Приёмка:** Можно открыть архив отчёта и вернуться к текущей главе без изменения состояния.

- [ ] `Sonnet / Sol` **D19.11 — Достижения эпох**
  - Добавить коллекцию освоенных профессий, целей и особых сценариев без увеличения стартового богатства.
  - **Приёмка:** Достижения переживают новую жизнь, но не нарушают баланс.

- [ ] `Sonnet / Sol` **D19.12 — Тест последовательности**
  - Пройти stone_age → modern → far_future в тестовой хронике и загрузить каждую главу.
  - **Приёмка:** Архивы сохранены; невозможные предметы и новости не появляются в новой главе.


## D20 — Интеграция, баланс и выпуск Ages

*Этап D5 / Ages / P3*

**Вход:** D08–D19  
**Область:** `Tests; Content; Editor; Platform; Docs`  
**Результат эпика:** Все 12 эпох доступны и проверены; релизы пакетов независимы.

- [ ] `Sonnet / Sol` **D20.01 — Матрица покрытия**
  - Создать ERAS.md с 12 ID, статусом пакета, профессиями, уникальным циклом и релизным gate.
  - **Приёмка:** Все определения GDD §18 сопоставлены задачам; modern не дублируется.

- [ ] `Sonnet / Sol` **D20.02 — Автотесты эпох**
  - Генерировать тесты стартов, доступности действий, технологий, событий, локализации и целей по каждому манифесту.
  - **Приёмка:** Новая эпоха включается в общий тест без ручной регистрации всех классов.

- [ ] `Sonnet / Sol` **D20.03 — Регресс Classic**
  - Прогнать golden fixtures, прохождение A4 и шесть вкладок после установки всех пакетов.
  - **Приёмка:** Classic не изменил формулы, доходы, содержание и порядок сохранения.

- [ ] `Opus / Astra` **D20.04 — Баланс стратегий**
  - Прогнать несколько seed и стратегий каждой эпохи, включая низкий капитал и кризис.
  - **Приёмка:** Отчёт измеряет число действий, время до цели, ресурсный баланс и тупики.

- [ ] `Opus / Astra` **D20.05 — Эксплойты**
  - Проверить торговый арбитраж, износ, повторы переходов, начисление бонусов, импорт и восстановление слотов.
  - **Приёмка:** Нельзя получить активы или XP из повторов команд; дефекты закрыты тестами.

- [ ] `Opus / Astra` **D20.06 — Историческая редактура**
  - Проверить источники, региональную применимость, локализацию и маркировку вымысла.
  - **Приёмка:** Реестр фиксирует происхождение фактов; непроверенное не выдаётся за историческую истину.

- [ ] `Sonnet / Sol` **D20.07 — Память и сборки**
  - Профилировать время старта, память и размер контент-пакетов Android/Web/Windows.
  - **Приёмка:** Отчёт содержит фактические измерения; критичные превышения согласованного бюджета устранены.

- [ ] `Sonnet / Sol` **D20.08 — Пакетная доставка**
  - Определить встроенные/опциональные пакеты и fallback при недоступности контента.
  - **Приёмка:** Удаление опционального пакета не уничтожает сейв и не ломает базовую игру.

- [ ] `Sonnet / Sol` **D20.09 — Монетизация эпох**
  - Реализовать entitlement только после утверждения платформенной модели; бесплатные modern и stone_age остаются полноценными.
  - **Приёмка:** Отмена покупки, offline и восстановление прав не блокируют бесплатный контент; нет платной энергии.

- [ ] `Sonnet / Sol` **D20.10 — Аналитика эпох**
  - Добавить обезличенные события выбора эпохи, целей, переходов и возвратов при разрешённой аналитике.
  - **Приёмка:** Нет отправки персональных данных или содержимого сейвов; отключение аналитики не меняет игру.

- [ ] `Opus / Astra` **D20.11 — Steam go/no-go**
  - Оценить интерес к Ages, готовность PC-версии, отзывы и экономику публикации.
  - **Приёмка:** Решение и основания записаны; взнос не платится автоматически.
  - **Решение (23.12.2026):** по умолчанию «нет», пока нет данных B11.08.

- [ ] `Sonnet / Sol` **D20.13 — Матрица карьерных переходов**
  - Для всех 12 эпох пройти найм/занятие, оплату, увольнение, переход в другую профессию и возврат; проверить современные не-IT пути и отсутствие анахронизмов.
  - **Приёмка:** Каждый пакет соответствует §10/19, история и имущество не теряются, нет обязательного программирования.

- [ ] `Sonnet / Sol` **D20.14 — Релизная проверка случайного старта**
  - Проверить default=true, оба пути новой игры, доступность всех выпущенных эпох, исключения режимов, настройки, сохранения и обновление каталога.
  - **Приёмка:** На трёх платформах обычная новая игра случайна по умолчанию, ручной выбор работает при снятой галочке; старые жизни и Classic неизменны.

- [ ] `Opus / Astra` **D20.12 — Gate D5**
  - Проверить релизный checklist, миграции, все установленные пакеты, локализацию и документацию.
  - **Приёмка:** Все 12 эпох проходят обязательные проверки; незакрытые критичные дефекты блокируют релиз.

## Финальный релизный контроль

- [ ] `Opus / Astra` A4: функциональность референса реализована и проверена отдельно; никаких обязательных Ages-механик.
- [ ] `Opus / Astra` B3: расширенный программистский симулятор готов; экономика, проекты, сохранения и платформы проверены.
- [ ] `Opus / Astra` C6: общая система профессий и новых жизней, найм в IT/не-IT, смена работы в том же сейве, современный контент, миграции.
- [ ] `Opus / Astra` D1: каменный век и современность — полноценные варианты; случайный старт по умолчанию, ручной выбор через настройки, локальная занятость и переходы профессий.
- [ ] `Opus / Astra` D5: все заявленные пакеты (12 эпох), рынок труда и смена профессий в каждом, случайный/ручной старт, хроника, новостные эффекты, совместимость и сборки.

Эти пять контрольных пунктов — агрегированные gates, не дополнительные задачи. Если выпуск ограничен частью эпох, честно назвать готовые пакеты и не считать D5 полностью закрытым.


---

# Career XP — UI Development Backlog

**Версия 1.0 · 16.12.2026 · 206 UI-задач · 36 эпиков**

Дополнение к [Career_XP_GDD.md](Career_XP_GDD.md) v2.1, [Tasks.md](Tasks.md) v2.1 и [Career_XP_UI_Specification.md](Career_XP_UI_Specification.md) v1.0. Сохраняет исходные 514 задач и ID. UI-задачи детализируют их представление и интеграцию; это не 206 полностью независимых дополнительных работ. Если часть уже выполнена в основном backlog, проверить критерии и отметить UI-ID после приёмки, не переписывать готовый код.

## Правила исполнения

- ID `UI-A01.01` и далее — отдельное пространство идентификаторов; все задачи TODO. Приоритет по этапам A=P0, B=P1, C=P2, D=P3 (это порядок roadmap, не severity багов). Входные ссылки на A00–D20 и Axx.yy–Dxx.yy относятся к исходному backlog; UI-ссылки — к данному файлу. Ссылки на A4/B3/C6/D1 — продуктовые gates.
- Вход основного эпика означает готовность конкретных используемых API/данных, а не ожидание закрытия всего эпика. UI-задачи, входящие в основной gate, выполняются до закрытия этого gate; не создавать циклическую зависимость с A16.08/B11/D20. Например, A06.01 и UI-A02 выполняются совместно. Для чистого layout разрешены фикстуры после аудита; закрывать интеграционные задачи только с реальными API.
- Один ID за раз: прочитать AGENTS.md, GDD, спецификацию и связанную основную задачу; проверить реальные файлы/пакеты, минимальный diff, реализовать критерии и тесты, записать изменения и команды проверки. Не изобретать доменную механику в UI, не добавлять SDK без согласования.
- A4 обязателен до B, B3 до C, C6 до D. В D сначала D0/D1 (stone_age + modern), затем D2–D4 пакетами; UI-D05–D14 независимы после пилота при готовности соответствующих основных задач; порядок выпусков следует GDD. Хронику можно прототипировать после D1, её полный gate — после всех заявленных пакетов. Новые эпохи не расширяют Classic.
- Общая DoD: компиляция, проверка локализации EN/UK/RU, позитивное/отрицательное/граничное состояние, touch/keyboard, соответствующий EditMode/PlayMode или документированный ручной тест, без новых ошибок Unity Console. Для визуальных задач приложить screenshot хотя бы compact и wide; для интеграционных — реальный результат команды, без fake data в релизе. Отметить `[x]` только после выполнения приёмки. Сборки и performance требуют фактических измерений.
- Папки: `Assets/_Project/Presentation/{UI,Screens,Widgets,ViewModels,Navigation,Audio}`, `Assets/_Project/UI/{Layouts,Components,Styles,Themes,PanelSettings}`, `Art/UI`, `Content/Localization`, `Tests/EditMode` и `Tests/PlayMode`. Не создавать новый верхний слой. Пути, версия Unity и доступность UnityTemplates проверяются до реализации. Технические порты и симуляция — основной backlog.

## Объём

| Этап | UI-задач | Приоритет | Цель |
|---|---:|---|---|
| A | 67 | P0 | 6 вкладок Classic и полный функциональный аналог |
| B | 31 | P1 | Вакансии, навыки, проекты, новости, бизнес |
| C | 18 | P2 | Все профессии, смена работы, уникальные экраны |
| D | 90 | P3 | Случайный старт, 12 эпох, хроника |
| **Всего** | **206** | | |

## Карта UI-эпиков

| ID | Gate | Эпик | Основные задачи / эпики | Количество |
|---|---|---|---|---:|
| UI-A01 | A0 | Аудит и прототип | A00,A01 | 5 |
| UI-A02 | A1 | Общие стили и компоненты | A01,A02,A06.01 | 6 |
| UI-A03 | A1 | Binding, транзакции и жизненный цикл | A03,A04,A05,A06.05 | 8 |
| UI-A04 | A2 | Shell и навигация | A06.02,A06.03 | 7 |
| UI-A05 | A2 | Меню, профиль, настройки и восстановление | A05,A06.04,A06.07,A06.08 | 6 |
| UI-A06 | A2 | Карьера и подработки Classic | A07 | 5 |
| UI-A07 | A2 | Компьютер, ПО и образование | A08,A09 | 6 |
| UI-A08 | A3 | Финансы и потребности Classic | A10,A11 | 5 |
| UI-A09 | A3 | Турниры, имущество, бизнес | A12,A13,A14 | 6 |
| UI-A10 | A4 | Полировка и арт Classic | A15,A16.01,A16.02,A16.05 | 6 |
| UI-A11 | A4 | QA и gate Classic | A16.03,A16.04,A16.06,A16.07,A16.08 | 7 |
| UI-B01 | B1 | Навыки и найм | B01,B02 | 6 |
| UI-B02 | B1 | Контракты и расписание | B03,B04 | 5 |
| UI-B03 | B2 | Проекты и продукты | B05 | 5 |
| UI-B04 | B2 | Новости, события и рынок | B06,B07 | 4 |
| UI-B05 | B2 | Студия и экономика | B08,B09 | 5 |
| UI-B06 | B3 | Оболочка, монетизация и выпуск B | B09,B10,B11 | 6 |
| UI-C01 | C1 | Единый рынок профессий | C01 | 6 |
| UI-C02 | C1–C4 | Уникальные рабочие экраны | C02,C03,C04,C05 | 6 |
| UI-C03 | C5–C6 | Социальная жизнь и слоты | C06,C07,C08 | 6 |
| UI-D01 | D0 | Тематическая архитектура | D01,D02,D07.07,D07.08 | 5 |
| UI-D02 | D0–D1 | Случайный старт и ручной выбор | D07.04,D07.05,D07.06,D07.12,D07.13,D07.14,D07.15,D07.16,D07.17,D07.18 | 8 |
| UI-D03 | D0–D1 | Работа, ресурсы, технологии и новости | D03,D04,D05,D06,D07.09 | 8 |
| UI-D04 | D1 | Пилот stone_age и modern | D08,D07.19,D07.20 | 6 |
| UI-D05 | D2 | Раннее земледелие — UI пакета | D09 | 5 |
| UI-D06 | D2 | Ранние металлы — UI пакета | D10 | 5 |
| UI-D07 | D2 | Античность — UI пакета | D11 | 5 |
| UI-D08 | D2 | Средневековье — UI пакета | D12 | 5 |
| UI-D09 | D3 | Раннее Новое время — UI пакета | D13 | 5 |
| UI-D10 | D3 | Индустриальная эпоха — UI пакета | D14 | 5 |
| UI-D11 | D3 | Ранний XX век — UI пакета | D15 | 5 |
| UI-D12 | D3 | Ранняя цифровая эпоха — UI пакета | D16 | 5 |
| UI-D13 | D4 | Ближнее будущее — UI пакета | D17 | 5 |
| UI-D14 | D4 | Далёкое будущее — UI пакета | D18 | 5 |
| UI-D15 | D5 | Хроника и наследие | D19 | 4 |
| UI-D16 | D5 | Интеграция и финальная приёмка | D20 | 9 |

---

## UI-A01 — Аудит и прототип

**Gate:** A0 · **Приоритет:** P0 · **Связь с основным backlog:** A00,A01  
**Вход UI:** —

- [x] **UI-A01.01 — Сверить референс**
  - Реализация: Зафиксировать шесть вкладок, порядок и доступные действия по скриншоту и REFERENCE.md; отметить предположения.
  - **Приёмка:** Матрица вкладок с подтверждёнными и неизвестными деталями, согласованная с A00.

- [x] **UI-A01.02 — Аудит UnityTemplates**
  - Реализация: Проверить UI, Localization, Input, Tween, Tutorial, Pause и Save/Load; указать реальные API и версии.
  - **Приёмка:** Отчёт о переиспользовании; нет дублирования существующих модулей.

- [ ] `Sonnet / Sol` **UI-A01.03 — Проверка UI Toolkit**
  - Реализация: Собрать минимальный UXML/USS экран с кнопкой, кириллицей, списком и resize для трёх платформ.
  - **Приёмка:** Android, Web, Windows открывают экран, ввод и текст работают; ограничения записаны.
  - **Решение (23.12.2026):** закрывается той же проверкой, что A01.07.

- [x] **UI-A01.04 — Wireframe Classic**
  - Реализация: Разложить профиль, работу, ПК и банк на 320/390/1280 логических единицах.
  - **Приёмка:** Есть схемы, читаемые суммы и 6 вкладок; работа достижима за 1–2 нажатия.

- [x] **UI-A01.05 — Утвердить визуальные токены**
  - Реализация: Сверить базовую палитру, размеры и шрифт со спецификацией; проверить контраст.
  - **Приёмка:** Токены, лицензия шрифта, контраст и принятые изменения записаны.


## UI-A02 — Общие стили и компоненты

**Gate:** A1 · **Приоритет:** P0 · **Связь с основным backlog:** A01,A02,A06.01  
**Вход UI:** UI-A01

- [x] **UI-A02.01 — Структура UI-ассетов**
  - Реализация: Создать только нужные Layouts/Components/Styles/PanelSettings в UI и код в Presentation.
  - **Приёмка:** Пути согласованы с GDD; зависимости не идут из Gameplay в Unity.

- [x] **UI-A02.02 — Базовый USS**
  - Реализация: Реализовать семантические классы текста, цвета, spacing, surface и layout.
  - **Приёмка:** Два тестовых экрана используют общие стили; нет копий palette в контроллерах.

- [x] **UI-A02.03 — Кнопки и фокус**
  - Реализация: Primary/secondary/destructive, disabled/busy, focus/pressed, touch targets.
  - **Приёмка:** Один Enter или tap вызывает один обработчик; disabled не активируется.

- [x] **UI-A02.04 — Карточки и заголовки**
  - Реализация: Создать базовую карточку, StatTile, секцию, separator, значок статуса.
  - **Приёмка:** Длинные EN/UK/RU строки и большие значения не обрезаны.

- [x] **UI-A02.05 — Иконки и fallback**
  - Реализация: Создать реестр иконок, fallback, единый размер и лицензионные сведения.
  - **Приёмка:** Отсутствующий asset не ломает карточку; ошибка диагностируется.

- [x] **UI-A02.06 — Шкалы потребностей**
  - Реализация: W04, label, value/max, статус и направление хорошего значения.
  - **Приёмка:** 0/100 и невалидное входное значение корректно отображаются; не менять доменные данные.


## UI-A03 — Binding, транзакции и жизненный цикл

**Gate:** A1 · **Приоритет:** P0 · **Связь с основным backlog:** A03,A04,A05,A06.05  
**Вход UI:** UI-A02

- [x] **UI-A03.01 — UI projection contract**
  - Реализация: Согласовать snapshot/revision, sessionId и DTO для header/профиля/действий.
  - **Приёмка:** Нет прямой записи Gameplay или SaveData из Presentation.

- [x] **UI-A03.02 — Lifecycle экрана**
  - Реализация: Attach/Bind/Detach, освобождение обработчиков и запросов.
  - **Приёмка:** После 50 переходов нет лишних подписок; поздний ответ другой жизни игнорируется.

- [x] **UI-A03.03 — Карточка действия W05**
  - Реализация: Вывести duration, reward, cost, effects и доступность из Query.
  - **Приёмка:** Все поля соответствуют данным и обновляются после commit.

- [x] **UI-A03.04 — Требования W06**
  - Реализация: Текущее/необходимое, причина и ссылка на доступное решение.
  - **Приёмка:** Заблокированная подработка показывает конкретный недостающий курс/ПК/состояние.

- [x] **UI-A03.05 — Командный busy**
  - Реализация: Уникальный requestId, блокировка конфликтующего повторного ввода, применение результата.
  - **Приёмка:** Двойной tap и Enter не дублируют выплату; UI возвращается к ready.

- [x] **UI-A03.06 — Результаты W14**
  - Реализация: Delta денег/XP, предупреждение, ошибка, очередность toast.
  - **Приёмка:** Отказ не рисует доход; header и профиль согласованы по revision.

- [x] **UI-A03.07 — Диалоги W15**
  - Реализация: Confirm/cancel, закрытие Back, восстановление фокуса, блокировка фона.
  - **Приёмка:** Отмена не продвигает время; повтор confirm не исполняет команду дважды.

- [x] **UI-A03.08 — Состояния W16/W23**
  - Реализация: Busy, empty, retry, stale, error, locked и пояснение.
  - **Приёмка:** Пустой каталог отличим от ошибки; retry не повторяет покупку автоматически.


## UI-A04 — Shell и навигация

**Gate:** A2 · **Приоритет:** P0 · **Связь с основным backlog:** A06.02,A06.03  
**Вход UI:** UI-A02,UI-A03

- [x] **UI-A04.01 — Корневой layout**
  - Реализация: Header, контентный scroll, шесть вкладок, modal host.
  - **Приёмка:** На 390×844 вкладки и header остаются видимыми.

- [x] **UI-A04.02 — Header W01**
  - Реализация: Деньги и время из snapshot; длинная сумма с доступным полным значением.
  - **Приёмка:** Время не меняется при навигации, значения совпадают с профилем.

- [x] **UI-A04.03 — Route registry Classic**
  - Реализация: Шесть устойчивых ID и дочерние страницы, NavItem active.
  - **Приёмка:** Все вкладки доступны, без заглушек будущих режимов.

- [x] **UI-A04.04 — История переходов**
  - Реализация: Back/Esc/Android Back, возврат к корню, закрытие диалога первым.
  - **Приёмка:** Нет циклического перехода, повторной команды и потери состояния.

- [x] **UI-A04.05 — Compact/medium/wide**
  - Реализация: Классы layout по доступной ширине, на wide вкладки сверху и контекстная панель справа вне профиля.
  - **Приёмка:** Resize сохраняет активный route и scroll, не пересоздаёт сессию.

- [ ] `Sonnet / Sol` **UI-A04.06 — Safe area и клавиатура**
  - Реализация: Учесть вырезы, системные панели и экранную клавиатуру.
  - **Приёмка:** Поле банка и confirm остаются достижимыми на мобильном.
  - Блокер: поле перевода и подтверждение появятся в UI-A08.02; повторить мобильную приёмку после реализации формы.

- [x] **UI-A04.07 — Состояние вкладок**
  - Реализация: Фильтр/scroll/selection по route и sessionId.
  - **Приёмка:** Переход туда-обратно сохраняет позицию, новая жизнь очищает её.


## UI-A05 — Меню, профиль, настройки и восстановление

**Gate:** A2 · **Приоритет:** P0 · **Связь с основным backlog:** A05,A06.04,A06.07,A06.08  
**Вход UI:** UI-A04

- [x] **UI-A05.01 — A-S01 главное меню**
  - Реализация: Continue, New Game, Settings, доступный выход платформы.
  - **Приёмка:** Без сейва Continue отключена; нет выбора эпохи в A.

- [x] **UI-A05.02 — A-S02 настройки**
  - Реализация: Язык, звук, вибрация, отдельный reset игры, масштаб текста по согласованию.
  - **Приёмка:** Настройки сохраняются, смена языка не сбрасывает игру.

- [x] **UI-A05.03 — A-S03 профиль**
  - Реализация: Ранг, IT XP, карма/статус, деньги, сытость и энергия.
  - **Приёмка:** Шкалы направлены 100=хорошо, значения из snapshot.

- [x] **UI-A05.04 — Быстрые действия профиля**
  - Реализация: Работа, обучение, еда, отдых и переход к требованиям.
  - **Приёмка:** Каждое основное действие доступно за 1–2 нажатия, отказ объясняется.

- [x] **UI-A05.05 — A-S19 восстановление**
  - Реализация: Показать повреждённый сейв, доступный резерв, retry, меню.
  - **Приёмка:** Оригинал не перезаписывается без подтверждённого решения.

- [x] **UI-A05.06 — Вертикальный срез**
  - Реализация: Пройти старт→работа→учёба→еда→сон→сохранение→Continue.
  - **Приёмка:** Итоговые ресурсы и время совпадают после перезапуска.


## UI-A06 — Карьера и подработки Classic

**Gate:** A2 · **Приоритет:** P0 · **Связь с основным backlog:** A07  
**Вход UI:** UI-A05

- [x] **UI-A06.01 — A-S04 лестница рангов**
  - Реализация: Отобразить 10 ступеней, текущий/следующий, пороги и условия.
  - **Приёмка:** Следующий ранг виден с причинами запрета; список из каталога.

- [x] **UI-A06.02 — Повышение ранга**
  - Реализация: Связать кнопку повышения с command и feedback.
  - **Приёмка:** Ранг меняется только после результата; отказ не тратит ресурсы.

- [x] **UI-A06.03 — Рабочие блоки**
  - Реализация: Выбор 1/2/4 ч, оценка оплаты и эффектов из Query.
  - **Приёмка:** Получение денег происходит сразу по правилам A, не месячная зарплата.

- [x] **UI-A06.04 — A-S05 каталог подработок**
  - Реализация: 21 запись, поиск/доступность, время, XP, деньги, требования.
  - **Приёмка:** Все 21 видны при снятых фильтрах; фильтр не ограничивает progression.

- [x] **UI-A06.05 — Переходы из требований**
  - Реализация: ПК, ПО, курс, восстановление; Back к исходной карточке.
  - **Приёмка:** После покупки/курса доступность обновляется без перезапуска.


## UI-A07 — Компьютер, ПО и образование

**Gate:** A2 · **Приоритет:** P0 · **Связь с основным backlog:** A08,A09  
**Вход UI:** UI-A06

- [x] **UI-A07.01 — A-S06 конфигурация ПК**
  - Реализация: Рейтинг, текущие слоты, пресеты, интернет, уровни.
  - **Приёмка:** Отображаются реальные значения без двойного бонуса пресета.

- [ ] `Sonnet / Sol` **UI-A07.02 — A-S07 сравнение апгрейда**
  - Реализация: Текущий/новый слот, цена, продажа, рейтинг, confirm.
  - **Приёмка:** При нехватке денег корректный отказ; отмена безопасна.

- [ ] `Sonnet / Sol` **UI-A07.03 — A-S08 программы**
  - Реализация: Вкладки owned/available/locked, описание, требования и связанные заказы.
  - **Приёмка:** Купленная лицензия не покупается повторно.

- [ ] `Sonnet / Sol` **UI-A07.04 — A-S09 образование**
  - Реализация: 4 уровня, требования, длительность, цена, эффекты.
  - **Приёмка:** Текущий уровень выделен, недоступный объяснён.

- [ ] `Sonnet / Sol` **UI-A07.05 — A-S10 курсы**
  - Реализация: Каталог, куплено/в процессе/завершено, прогресс.
  - **Приёмка:** Купленный курс продолжается без повторного списания.

- [ ] `Sonnet / Sol` **UI-A07.06 — Срез учёба→работа**
  - Реализация: Получить лицензию/курс/ПК и открыть требующий их заказ.
  - **Приёмка:** Экран работы обновлён без ручной подмены UI данных.


## UI-A08 — Финансы и потребности Classic

**Gate:** A3 · **Приоритет:** P0 · **Связь с основным backlog:** A10,A11  
**Вход UI:** UI-A07

- [ ] `Sonnet / Sol` **UI-A08.01 — A-S11 банковский обзор**
  - Реализация: Кошелёк, депозит, процент, лимит, следующий расчёт из данных.
  - **Приёмка:** Открытие экрана не начисляет проценты.

- [ ] `Sonnet / Sol` **UI-A08.02 — Форма перевода**
  - Реализация: Числовой ввод, Всё, preview, подтверждение в рамках правил банка.
  - **Приёмка:** 0, отрицательное, слишком большое и устаревший остаток не приводят к переводу.

- [ ] `Sonnet / Sol` **UI-A08.03 — A-S12 еда**
  - Реализация: 8 блюд, стоимость, время, восстановление; бесплатная помощь.
  - **Приёмка:** При нулевых деньгах доступен предусмотренный GDD путь.

- [ ] `Sonnet / Sol` **UI-A08.04 — A-S13 отдых**
  - Реализация: 6 вариантов, сон, развлечения, цена и время.
  - **Приёмка:** Бесплатный отдых доступен; сытость и энергия обновлены из результата.

- [ ] `Sonnet / Sol` **UI-A08.05 — Предупреждения о нуждах**
  - Реализация: Порог низкой сытости/энергии из Query, причина запрета и CTA.
  - **Приёмка:** Тяжёлая работа недоступна при соответствующих условиях; восстановление достижимо.


## UI-A09 — Турниры, имущество, бизнес

**Gate:** A3 · **Приоритет:** P0 · **Связь с основным backlog:** A12,A13,A14  
**Вход UI:** UI-A08

- [ ] `Sonnet / Sol` **UI-A09.01 — A-S14 турнир**
  - Реализация: Сложности, входные условия, cooldown, тренировка.
  - **Приёмка:** Недоступная награда объясняется, тренировка без выплаты.

- [ ] `Sonnet / Sol` **UI-A09.02 — Викторина и итог**
  - Реализация: 5 вопросов, шаг, ответы, финал, результат/награда.
  - **Приёмка:** Повтор отправки не начисляет XP/деньги дважды, reload соблюдает статус.

- [ ] `Sonnet / Sol` **UI-A09.03 — A-S15 жильё**
  - Реализация: 10 вариантов, текущий объект, стоимость, бонус, сравнение.
  - **Приёмка:** Все позиции из каталога; виден итог перед покупкой.

- [ ] `Sonnet / Sol` **UI-A09.04 — A-S16 транспорт**
  - Реализация: 10 вариантов, текущее владение, цена и эффекты.
  - **Приёмка:** Не купленный объект не отмечен активным; отказ безопасен.

- [ ] `Sonnet / Sol` **UI-A09.05 — A-S17 бизнес**
  - Реализация: 9 бизнесов, стоимость, требования, периодический доход.
  - **Приёмка:** Купленный бизнес отображается отдельно; открытие не платит деньги.

- [ ] `Sonnet / Sol` **UI-A09.06 — A-S18 корпорация**
  - Реализация: Список условий создания, результат и завершённая цель.
  - **Приёмка:** Повторное создание невозможно; игра не заканчивается принудительно.


## UI-R — Редизайн «Полночь и янтарь»

**Gate:** A4 · **Приоритет:** P0 · **Вход UI:** макеты одобрены пользователем

- [ ] `Opus / Astra` **UI-R01 — Основа: палитра, стили, шапка, навигация**
  - Реализация: Токены «Полночь и янтарь», чистые USS, навигация снизу на compact и сверху на wide, общие элементы: сцена, строка товара, подразделы, шкалы.
  - **Приёмка:** Нет правок поверх правок в одном файле; compact/medium/wide без перекрытий; PlayMode и EditMode проходят.

- [x] **UI-R02 — Профиль и Учёба / Работа**
  - Реализация: Сцена с одним главным действием; уровни образования крупными картинками; заказы строками.
  - **Приёмка:** Действия и отказы как раньше; скриншоты 390 и 1280 одобрены.

- [ ] `Opus / Astra` **UI-R03 — Отдых / Жизнь и Компьютер**
  - Реализация: Подразделы, строка на товар, шесть деталей ПК на одном экране.
  - **Приёмка:** Покупка и отказ видны в строке без раскрытия; скриншоты одобрены.

- [ ] `Opus / Astra` **UI-R04 — Программы, Финансы, меню и диалоги**
  - Реализация: Сначала макеты и выбор, затем перенос.
  - **Приёмка:** Все экраны используют общие элементы; скриншоты одобрены.

- [x] **UI-R07 — Комната: работа, еда, сон**
  - Реализация: Главный экран-комната, предметы вместо вкладок, выезжающая панель, рекомендуемое действие, выполнение отдельных заказов из панели, масштаб для низкого разрешения.
  - **Приёмка:** Действие выполняется не больше чем за два нажатия; отказ виден с причиной; старые вкладки доступны; 390×844, 360×640 и 1280×720 без перекрытий; тесты на рекомендацию и отказ; скриншоты одобрены.

- [x] **UI-R08 — Комната: учёба, ПК, программы**
  - Реализация: Панели со стола по одобренным макетам.
  - **Приёмка:** Все действия старых вкладок доступны; скриншоты одобрены.

- [x] **UI-R09 — Город: жильё, банк, бизнесы, транспорт**
  - Реализация: Улица со зданиями вместо вкладки «Финансы» по одобренным макетам.
  - **Приёмка:** Все действия старой вкладки доступны; скриншоты одобрены.

- [x] **UI-R10 — Меню и комната растут с карьерой**
  - Реализация: Три этапа комнаты и сцены меню по рангу (GDD «Визуальное направление»), кнопки меню в стиле комнаты.
  - **Приёмка:** Этап выбирается по рангу и не влияет на симуляцию; тест на границы; скриншоты одобрены.

- [ ] `Opus / Astra` **UI-R05 — Меняющиеся картинки**
  - Реализация: Выбор кадра по прогрессу, выбору, времени суток и игровому дню; fallback на имеющиеся.
  - **Приёмка:** Выбор детерминирован, не влияет на симуляцию и сохранение; тесты на границы и отсутствующий кадр.

- [ ] `Opus / Astra` **UI-R06 — Набор картинок**
  - Реализация: Описания для около 30 кадров 1920×1080, градация в палитру, запись в реестре ассетов.
  - **Приёмка:** Каждый кадр имеет источник и лицензию; кадрируется на 390×844 и 1280×860.

---

## UI-A10 — Полировка и арт Classic

**Gate:** A4 · **Приоритет:** P0 · **Связь с основным backlog:** A15,A16.01,A16.02,A16.05  
**Вход UI:** UI-A09

- [ ] `Opus / Astra` **UI-A10.01 — Арт шести вкладок и рангов**
  - Реализация: Оригинальные пиктограммы вкладок, статусов и рангов; fallback.
  - **Приёмка:** Семантика различима без текста на иконке; лицензии записаны.

- [ ] `Opus / Astra` **UI-A10.02 — Арт каталогов ПК и ПО**
  - Реализация: Иллюстрации слотов, программ, курсов, единый стиль.
  - **Приёмка:** Каждая запись имеет валидный assetRef или fallback.

- [ ] `Opus / Astra` **UI-A10.03 — Арт быта и имущества**
  - Реализация: Еда, отдых, жильё, транспорт, бизнес и турнир.
  - **Приёмка:** Нет чужих игровых изображений; контент идентифицируется визуально и текстом.

- [ ] `Sonnet / Sol` **UI-A10.04 — Локализация A**
  - Реализация: Все UI и content keys EN/UK/RU, ошибки, plurals, формат времени и валюты.
  - **Приёмка:** Нет ключей вместо текста, переключение языка без потери сессии.

- [ ] `Sonnet / Sol` **UI-A10.05 — A-S20 обучение**
  - Реализация: Работа, еда, сон, апгрейд, банк, пропуск и повтор.
  - **Приёмка:** Обучение не блокирует обычную игру и не выдаёт повторных наград.

- [ ] `Sonnet / Sol` **UI-A10.06 — Анимации и аудио**
  - Реализация: Короткая реакция на действие, delta, переключение вкладок, настройки.
  - **Приёмка:** При выключенном движении и звуке функциональность прежняя.


## UI-A11 — QA и gate Classic

**Gate:** A4 · **Приоритет:** P0 · **Связь с основным backlog:** A16.03,A16.04,A16.06,A16.07,A16.08  
**Вход UI:** UI-A10

- [ ] `Sonnet / Sol` **UI-A11.01 — Матрица размеров**
  - Реализация: Проверить 320/360/390/430/768/1024/1280/1920 и resize.
  - **Приёмка:** Ни одна критическая кнопка/сумма не перекрыта; отчёт со скриншотами.

- [ ] `Sonnet / Sol` **UI-A11.02 — Клавиатура и touch**
  - Реализация: Tab, Shift+Tab, Enter/Space, Esc, Android Back, tap targets.
  - **Приёмка:** Весь обязательный цикл доступен без hover и только мыши.

- [ ] `Sonnet / Sol` **UI-A11.03 — Длинные строки и контраст**
  - Реализация: EN/UK/RU, 100/125/150% текста, световые состояния.
  - **Приёмка:** Критические данные читаемы; ошибки не кодируются только цветом.

- [ ] `Sonnet / Sol` **UI-A11.04 — Сквозной регресс A**
  - Реализация: Профиль, все вкладки, покупки, банк, турнир, корпорация, отказ и reload.
  - **Приёмка:** Все интеграционные тесты проходят; двойной ввод не дублирует деньги.

- [ ] `Sonnet / Sol` **UI-A11.05 — Профилирование UI**
  - Реализация: 50 переходов, большие списки тестовых данных, память и CPU.
  - **Приёмка:** Нет роста подписок; зафиксированы реальные измерения и ограничения.

- [ ] `Sonnet / Sol` **UI-A11.06 — Сборки A**
  - Реализация: Smoke Android/Web/Windows, реальные сохранения и ввод.
  - **Приёмка:** Артефакты одной версии, результаты записаны.
  - **Решение (23.12.2026):** Android — в эмуляторе и на подключённом телефоне, если он есть.

- [ ] `Opus / Astra` **UI-A11.07 — Gate UI-A**
  - Реализация: Сверить референс, A-S01–20, локализацию, отсутствие P0/P1 UI-багов.
  - **Приёмка:** Classic проходим без рекламы; основной A4 закрывается отдельно.


## UI-B01 — Навыки и найм

**Gate:** B1 · **Приоритет:** P1 · **Связь с основным backlog:** B01,B02  
**Вход UI:** UI-A11,A4

- [ ] `Sonnet / Sol` **UI-B01.01 — B-S01 навыки**
  - Реализация: Уровни 0–20, группы, прогресс, поиск и способы обучения.
  - **Приёмка:** Требования и XP совпадают с Query, общий навык сохраняется.

- [ ] `Sonnet / Sol` **UI-B01.02 — B-S02 специализации**
  - Реализация: Пять IT направлений и условия открытия.
  - **Приёмка:** Можно освоить несколько, нет эксклюзивного выбора.

- [ ] `Sonnet / Sol` **UI-B01.03 — B-S03 перки**
  - Реализация: Список, эффект, требования, открыто/закрыто.
  - **Приёмка:** Unlock выполняется через Application; причина блокировки видна.

- [ ] `Sonnet / Sol` **UI-B01.04 — B-S04 рынок вакансий**
  - Реализация: Карточки W08, фильтры, сортировка, зарплата с периодом, срок.
  - **Приёмка:** Нет сравнения несопоставимых периодов без нормализации; пустой фильтр объяснён.

- [ ] `Sonnet / Sol` **UI-B01.05 — B-S05 отклик и интервью**
  - Реализация: Детали, отклик, оценка, результат, принятие условий.
  - **Приёмка:** Истекшее предложение и отказ не создают договор; повтор безопасен.

- [ ] `Sonnet / Sol` **UI-B01.06 — B-S06 текущая работа**
  - Реализация: Должность, график, норма, испытательный срок, повышение и увольнение.
  - **Приёмка:** Рабочий блок увеличивает часы, месячная оплата только по ledger.


## UI-B02 — Контракты и расписание

**Gate:** B1 · **Приоритет:** P1 · **Связь с основным backlog:** B03,B04  
**Вход UI:** UI-B01

- [ ] `Sonnet / Sol` **UI-B02.01 — B-S07 контракты**
  - Реализация: Доступные/активные/архив, дедлайн, риск, бюджет.
  - **Приёмка:** Истёкшие и выполненные не выглядят как новые предложения.

- [ ] `Sonnet / Sol` **UI-B02.02 — B-S08 детали контракта**
  - Реализация: Часы, качество, срок, сдача, отмена и итог оплаты.
  - **Приёмка:** Двойная сдача не платит дважды, отмена показывает последствия.

- [ ] `Sonnet / Sol` **UI-B02.03 — B-S09 расширенные потребности**
  - Реализация: Здоровье, стресс, настроение, причины и восстановление.
  - **Приёмка:** Направление шкалы ясно, нет новых нужд в Classic.

- [ ] `Sonnet / Sol` **UI-B02.04 — B-S10 календарь**
  - Реализация: Смены, автоматическая еда и отдых, свободные блоки.
  - **Приёмка:** Конфликт расписания объясняется ответом Application.

- [ ] `Sonnet / Sol` **UI-B02.05 — Панель репутации**
  - Реализация: IT, правовая, деловая и общественная репутации.
  - **Приёмка:** Показатели не объединяются в один score; реальные эффекты подписаны.


## UI-B03 — Проекты и продукты

**Gate:** B2 · **Приоритет:** P1 · **Связь с основным backlog:** B05  
**Вход UI:** UI-B02

- [ ] `Sonnet / Sol` **UI-B03.01 — B-S11 список проектов**
  - Реализация: Черновики, активные, опубликованные, архив, empty state.
  - **Приёмка:** Неопубликованный проект не имеет фиктивных продаж.

- [ ] `Sonnet / Sol` **UI-B03.02 — B-S12 создание**
  - Реализация: Тип, объём, параметры, бюджет, оценка часов.
  - **Приёмка:** Отмена без расхода; подтверждённый проект один.

- [ ] `Sonnet / Sol` **UI-B03.03 — B-S13 прогресс**
  - Реализация: Разработка, тестирование, качество, техдолг, завершённость.
  - **Приёмка:** Время и прогресс меняются только после рабочих команд.

- [ ] `Sonnet / Sol` **UI-B03.04 — Публикация продукта**
  - Реализация: Требования, риск раннего релиза, цена и подтверждение.
  - **Приёмка:** Нельзя публиковать закрытый продукт или делать повторный релиз.

- [ ] `Sonnet / Sol` **UI-B03.05 — B-S14 продажи и поддержка**
  - Реализация: Отзывы, продажи, расходы, цена, обновления, завершение поддержки.
  - **Приёмка:** Числа из ledger; завершение поддержки не удаляет историю.


## UI-B04 — Новости, события и рынок

**Gate:** B2 · **Приоритет:** P1 · **Связь с основным backlog:** B06,B07  
**Вход UI:** UI-B03

- [ ] `Sonnet / Sol` **UI-B04.01 — B-S15 рынок**
  - Реализация: Спрос и тенденции, технологии и AI-лицензии, связь с профессиями.
  - **Приёмка:** Действующий модификатор отличим от прогноза.

- [ ] `Sonnet / Sol` **UI-B04.02 — B-S16 лента**
  - Реализация: Категория, дата, read/unread, активный эффект, переход к системе.
  - **Приёмка:** Открытие вести не применяет эффект повторно.

- [ ] `Sonnet / Sol` **UI-B04.03 — B-S17 выбор события**
  - Реализация: Текст, варианты, условия, известный и неизвестный риск.
  - **Приёмка:** Один блокирующий event, cancel/back по правилам события, без двойного решения.

- [ ] `Sonnet / Sol` **UI-B04.04 — История событий**
  - Реализация: Фильтр, принятое решение и итог; неизменяемый ID записи.
  - **Приёмка:** После reload результат сохранён; повторного выбора нет.


## UI-B05 — Студия и экономика

**Gate:** B2 · **Приоритет:** P1 · **Связь с основным backlog:** B08,B09  
**Вход UI:** UI-B04

- [ ] `Sonnet / Sol` **UI-B05.01 — B-S18 обзор студии**
  - Реализация: Сотрудники, задачи, доход/расход, офис, убыток.
  - **Приёмка:** Нулевой штат и отрицательный cashflow отображаются корректно.

- [ ] `Sonnet / Sol` **UI-B05.02 — B-S19 сотрудник**
  - Реализация: Кандидаты, роли, условия, нагрузка, найм и увольнение.
  - **Приёмка:** Повтор найма исключён; стоимость и последствия видны.

- [ ] `Sonnet / Sol` **UI-B05.03 — Делегирование**
  - Реализация: Задача, доступные сотрудники, нагрузка, срок, назначение.
  - **Приёмка:** Нет двойного назначения при конфликте; отчёт обновлён.

- [ ] `Sonnet / Sol` **UI-B05.04 — B-S20 ledger**
  - Реализация: Фильтр периода и категории, таблица, график с числовой альтернативой.
  - **Приёмка:** Суммы совпадают с реальными транзакциями; пустой период не ошибка.

- [ ] `Sonnet / Sol` **UI-B05.05 — B-S21 достижения**
  - Реализация: Критерии, получено/закрыто, история.
  - **Приёмка:** Открытие страницы не выдаёт награду повторно.


## UI-B06 — Оболочка, монетизация и выпуск B

**Gate:** B3 · **Приоритет:** P1 · **Связь с основным backlog:** B09,B10,B11  
**Вход UI:** UI-B05

- [ ] `Sonnet / Sol` **UI-B06.01 — Навигация Programmer**
  - Реализация: Группы profile/career/learning/assets/life/more, новости из header.
  - **Приёмка:** Classic по-прежнему 6 прежних вкладок; скрыты невыпущенные системы.

- [ ] `Sonnet / Sol` **UI-B06.02 — B-S22 поддержка**
  - Реализация: Remove Ads/Supporter, цена SDK, restore, owned, pending/fail.
  - **Приёмка:** Нет заглушек цен и ложного статуса покупки.

- [ ] `Sonnet / Sol` **UI-B06.03 — B-S23 rewarded**
  - Реализация: Добровольный оффер с наградой, cancel, unavailable, результат.
  - **Приёмка:** Отмена/ошибка не платит, подтверждение платит один раз.

- [ ] `Sonnet / Sol` **UI-B06.04 — Платформенная видимость**
  - Реализация: Windows Premium без ads, Web учитывает capabilities портала.
  - **Приёмка:** Нет кнопки, которая вызывает неподдерживаемый SDK.

- [ ] `Sonnet / Sol` **UI-B06.05 — Локализация и арт B**
  - Реализация: Вакансии, навыки, продукты, события, студия и ошибки EN/UK/RU.
  - **Приёмка:** Нет пропавших ключей или нелицензированного арта.

- [ ] `Opus / Astra` **UI-B06.06 — Gate UI-B**
  - Реализация: Сквозной найм/выплата, контракт, продукт, событие, студия, ads fail и сборки.
  - **Приёмка:** Нет P0/P1 UI дефектов; A регресс пройден, B3 отдельно подтверждён.


## UI-C01 — Единый рынок профессий

**Gate:** C1 · **Приоритет:** P2 · **Связь с основным backlog:** C01  
**Вход UI:** UI-B06,B3

- [ ] `Sonnet / Sol` **UI-C01.01 — C-S01 каталог профессий**
  - Реализация: Список всех выпущенных профессий, квалификация и число предложений.
  - **Приёмка:** Default все профессии, нет фильтра только по текущей.

- [ ] `Sonnet / Sol` **UI-C01.02 — C-S02 детали профессии**
  - Реализация: Навыки, ранги, обучение, оборудование и вакансии.
  - **Приёмка:** Не смешивать профессию с должностью; обучение доступно в найме.

- [ ] `Sonnet / Sol` **UI-C01.03 — C-S03 расширенный рынок**
  - Реализация: Все отрасли, график, оплата, условия, тип занятости.
  - **Приёмка:** Повар/продавец не требуют IT XP, видны закрытые и доступные предложения.

- [ ] `Sonnet / Sol` **UI-C01.04 — C-S04 смена работы**
  - Реализация: Preview старого/нового договора, расчёт и последствия конфликта.
  - **Приёмка:** Нет скрытого увольнения; отмена сохраняет прежний договор.

- [ ] `Sonnet / Sol` **UI-C01.05 — C-S05 история карьеры**
  - Реализация: Записи занятости, профессии и квалификации, фильтры.
  - **Приёмка:** Навыки и имущество не сбрасываются; виден возврат в старую профессию.

- [ ] `Sonnet / Sol` **UI-C01.06 — C-S06 самостоятельная занятость**
  - Реализация: Подработки, свой бизнес, основная работа и конфликты времени.
  - **Приёмка:** Работа по найму не обязательна, запреты календаря видимы.


## UI-C02 — Уникальные рабочие экраны

**Gate:** C1–C4 · **Приоритет:** P2 · **Связь с основным backlog:** C02,C03,C04,C05  
**Вход UI:** UI-C01

- [ ] `Sonnet / Sol` **UI-C02.01 — C-S07 Creator**
  - Реализация: Контент, аудитория, спонсоры, публикация и доход.
  - **Приёмка:** Есть уникальный рабочий цикл, а не только переименованный freelance.

- [ ] `Sonnet / Sol` **UI-C02.02 — C-S08 Design**
  - Реализация: Брифы, портфолио и ассеты, клиентские и собственные проекты.
  - **Приёмка:** Выполнение брифа/продажа корректно различаются.

- [ ] `Sonnet / Sol` **UI-C02.03 — C-S09 QA/DevOps/AI**
  - Реализация: Виджеты дефектов, инфраструктуры, вычислительных ресурсов по capabilities.
  - **Приёмка:** Отключённые механики скрыты, требования из профессии.

- [ ] `Sonnet / Sol` **UI-C02.04 — C-S10 писатель и музыкант**
  - Реализация: Рукопись/издание/роялти; запись/выступление/аудитория.
  - **Приёмка:** Оба пути имеют свои поля и действия, общие проекты переиспользуются.

- [ ] `Sonnet / Sol` **UI-C02.05 — C-S11 производство и повар**
  - Реализация: Рецепты/материалы/выход и качество, инженерные проекты, ресторан.
  - **Приёмка:** Нет фиктивных прогнозов, реальные требования из Query.

- [ ] `Sonnet / Sol` **UI-C02.06 — C-S12 массовые профессии**
  - Реализация: Продажи, логистика, водитель/курьер, услуги, рабочие смены.
  - **Приёмка:** Каждая выпущенная профессия имеет путь к работе и оплате через UI.


## UI-C03 — Социальная жизнь и слоты

**Gate:** C5–C6 · **Приоритет:** P2 · **Связь с основным backlog:** C06,C07,C08  
**Вход UI:** UI-C02

- [ ] `Sonnet / Sol` **UI-C03.01 — C-S13 контакты**
  - Реализация: NPC, отношения, события и действия, доступность.
  - **Приёмка:** Скрыты недоступные NPC; события не дублируются.

- [ ] `Sonnet / Sol` **UI-C03.02 — C-S14 город**
  - Реализация: Районы и услуги карточками, жильё, переходы.
  - **Приёмка:** Нет обязательной 3D-карты; ссылки валидируются.

- [ ] `Sonnet / Sol` **UI-C03.03 — C-S15 слоты**
  - Реализация: Жизни, загрузка, создание, архив/удаление по правилам.
  - **Приёмка:** Нельзя случайно перезаписать другой слот.

- [ ] `Sonnet / Sol` **UI-C03.04 — C-S16 сценарии**
  - Реализация: Условия, цели, разблокировка и старт.
  - **Приёмка:** Обычный старт не требует выбора профессии; фиксированный сценарий допустим.

- [ ] `Sonnet / Sol` **UI-C03.05 — C-S17 метапрофиль**
  - Реализация: История жизней, профессии, достижения, косметика.
  - **Приёмка:** Нет скрытого переноса денег между жизнями.

- [ ] `Opus / Astra` **UI-C03.06 — Gate UI-C**
  - Реализация: Курьер→продавец→повар→IT→возврат, смена договоров, слоты, регресс A/B.
  - **Приёмка:** Все этапы работают в одной жизни, C6 закрывается отдельно.


## UI-D01 — Тематическая архитектура

**Gate:** D0 · **Приоритет:** P3 · **Связь с основным backlog:** D01,D02,D07.07,D07.08  
**Вход UI:** UI-C03,C6

- [ ] `Opus / Astra` **UI-D01.01 — Capability registry**
  - Реализация: Маршруты с семантическим ID, visibility и fallback deep link.
  - **Приёмка:** Нет банка/ПО без capability, modern сохраняет маршрут.

- [ ] `Opus / Astra` **UI-D01.02 — ThemeDefinition**
  - Реализация: Токены, иконки, assetRefs, label keys, fallback, загрузка.
  - **Приёмка:** Смена сессии не оставляет старую тему и ресурсы.

- [ ] `Sonnet / Sol` **UI-D01.03 — Формат эпохи**
  - Реализация: Calendar/region/season, currency/resource units и оплата в натуре.
  - **Приёмка:** Каменный век не показывает $, даты не рассчитываются UI.

- [ ] `Sonnet / Sol` **UI-D01.04 — D-S06 профиль эпохи**
  - Реализация: Регион, сезон, нужды, ресурсы, занятие, цель.
  - **Приёмка:** Нет пустых блоков неподдерживаемых систем.

- [ ] `Sonnet / Sol` **UI-D01.05 — Валидатор UI-пакета**
  - Реализация: Проверить маршруты, локализацию, theme assets, capabilities и допустимые fallback.
  - **Приёмка:** Повреждённый пакет диагностирован, не отображается как доступный.


## UI-D02 — Случайный старт и ручной выбор

**Gate:** D0–D1 · **Приоритет:** P3 · **Связь с основным backlog:** D07.04,D07.05,D07.06,D07.12,D07.13,D07.14,D07.15,D07.16,D07.17,D07.18  
**Вход UI:** UI-D01

- [ ] `Sonnet / Sol` **UI-D02.01 — D-S01 Ages menu**
  - Реализация: Главная New Game→Era Sandbox; Classic/Modern/Chronicle/Challenge отдельно по доступности.
  - **Приёмка:** При true нет обязательного выбора режима/эпохи, до D1 прежний старт.

- [ ] `Sonnet / Sol` **UI-D02.02 — D-S02 галочка**
  - Реализация: randomEraOnNewGame, default true, пояснение о будущих жизнях, reset.
  - **Приёмка:** Миграция/сброс true; false переживает restart; сейвы неизменны.

- [ ] `Sonnet / Sol` **UI-D02.03 — D-S03 каталог эпох**
  - Реализация: Только ручной маршрут, эпохи, профессии, условия, статус доступности.
  - **Приёмка:** Пакеты без прав/валидного сценария не выбираются; нет платного reroll.

- [ ] `Sonnet / Sol` **UI-D02.04 — D-S04 детали эпохи**
  - Реализация: Регион и сценарий опционально, валидный default, профессии для информации.
  - **Приёмка:** Профессия не обязательна; отмена не создаёт слот.

- [ ] `Sonnet / Sol` **UI-D02.05 — Случайный маршрут**
  - Реализация: При true запрос плана Application и commit, без собственного Random в UI.
  - **Приёмка:** Одна/ноль эпох обработаны, двойной click не создаёт два слота.

- [ ] `Sonnet / Sol` **UI-D02.06 — D-S05 прибытие**
  - Реализация: Эпоха, регион, сезон, ресурсы, профессии, CTA работа/профиль.
  - **Приёмка:** Карточка после сохранения, CTA не запускает новую жизнь.

- [ ] `Sonnet / Sol` **UI-D02.07 — D-S15 missing pack**
  - Реализация: Диагностика, retry/back, исходный слот без изменений.
  - **Приёмка:** Continue не подменяет эпоху и не предлагает обязательную покупку.

- [ ] `Sonnet / Sol` **UI-D02.08 — Слоты и фиксированные режимы**
  - Реализация: Дополнить C-S15 эпохой/регионом/режимом; Continue использует сохранённый план.
  - **Приёмка:** Смена настройки и новый пакет не меняют текущую жизнь.


## UI-D03 — Работа, ресурсы, технологии и новости

**Gate:** D0–D1 · **Приоритет:** P3 · **Связь с основным backlog:** D03,D04,D05,D06,D07.09  
**Вход UI:** UI-D01

- [ ] `Sonnet / Sol` **UI-D03.01 — D-S07 рынок труда эпох**
  - Реализация: Община/ученичество/работодатель, профессии и условия, награда в допустимых единицах.
  - **Приёмка:** Все предложения региона видны, нет обязательной современной зарплаты.

- [ ] `Sonnet / Sol` **UI-D03.02 — D-S08 инструменты**
  - Реализация: Инструменты и методы, качество, требования технологии и региона.
  - **Приёмка:** Анахроничный инструмент не появляется, UI не открывает технологию.

- [ ] `Sonnet / Sol` **UI-D03.03 — D-S09 запасы**
  - Реализация: Ресурсные строки, единицы, расход/поступление и вместимость где применимо.
  - **Приёмка:** Безденежные запасы не форматируются валютой; ноль понятен.

- [ ] `Sonnet / Sol` **UI-D03.04 — D-S10 обмен**
  - Реализация: Отдаваемый и получаемый ресурс, контрагент, preview, commit.
  - **Приёмка:** Не вводить денежную цену в безденежной модели; отказ не теряет ресурсы.

- [ ] `Sonnet / Sol` **UI-D03.05 — D-S11 технологии**
  - Реализация: Prerequisites, доступные методы и профессии, эффекты рубежа.
  - **Приёмка:** Недоступные технологии объяснены, открытие через Gameplay.

- [ ] `Sonnet / Sol` **UI-D03.06 — D-S12 вести**
  - Реализация: Канал, время события/получения, effect, срок, фильтры/read.
  - **Приёмка:** Устная весть/газета/сеть по эпохе, чтение не применяет эффект.

- [ ] `Sonnet / Sol` **UI-D03.07 — D-S13 событие мира**
  - Реализация: Причины, последствия, активность, затронутые профессии, выбор при наличии.
  - **Приёмка:** Архивный эффект не выглядит действующим; факт/вымысел обозначены.

- [ ] `Sonnet / Sol` **UI-D03.08 — D-S14 контекст мира**
  - Реализация: Регион, сезон, рынок, технологии, доступные действия.
  - **Приёмка:** Данные сессии, без симуляции планеты в UI.


## UI-D04 — Пилот stone_age и modern

**Gate:** D1 · **Приоритет:** P3 · **Связь с основным backlog:** D08,D07.19,D07.20  
**Вход UI:** UI-D02,UI-D03

- [ ] `Sonnet / Sol` **UI-D04.01 — E-S01 каменный век**
  - Реализация: Сбор, ремесло, обмен, орудия, община и обучение.
  - **Приёмка:** Видны входы/выходы, время и требования; уникальный цикл работает.

- [ ] `Opus / Astra` **UI-D04.02 — Каменный век — арт и тема**
  - Реализация: Охра, камень/дерево/кость, устные вести, локализованные термины.
  - **Приёмка:** Никаких ПК, валютного банка и современной газеты без поддержки сценария.

- [ ] `Sonnet / Sol` **UI-D04.03 — Трудоустройство stone_age**
  - Реализация: Собиратель, следопыт, изготовитель орудий; занятия общины, смена роли.
  - **Приёмка:** Три профессии достижимы, смена не сбрасывает имущество/навыки.

- [ ] `Sonnet / Sol` **UI-D04.04 — E-S10 modern**
  - Реализация: Переиспользовать B/C, цифровую тему и рынок всех профессий.
  - **Приёмка:** Modern не урезан, Classic изолирован.

- [ ] `Sonnet / Sol` **UI-D04.05 — Сквозной random UX**
  - Реализация: Fresh true→случайно→Continue→false→ручной→restart→reset true; 0/1 эпоха.
  - **Приёмка:** Все сценарии пройдены на сборках; нет переброса загруженной жизни.

- [ ] `Opus / Astra` **UI-D04.06 — Gate UI-D1**
  - Реализация: Матрица тем, локализация, обе эпохи, уникальный цикл, регресс A–C.
  - **Приёмка:** Пилот принят; до этого не выпускать остальные пакеты.


## UI-D05 — Раннее земледелие — UI пакета

**Gate:** D2 · **Приоритет:** P3 · **Связь с основным backlog:** D09  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D05.01 — E-S02 уникальный цикл**
  - Реализация: Посев, урожай, стадо, гончарство: стадии, сезон, запасы, следующий шаг. Использовать данные и команды D09, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D05.02 — Тема и арт neolithic**
  - Реализация: Шалфей, керамика, зерно; вести поселения и урожая. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D05.03 — Рынок труда neolithic**
  - Реализация: Земледелец, пастух, гончар; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D05.04 — Вести и связи neolithic**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D05.05 — Gate UI neolithic**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D06 — Ранние металлы — UI пакета

**Gate:** D2 · **Приоритет:** P3 · **Связь с основным backlog:** D10  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D06.01 — E-S03 уникальный цикл**
  - Реализация: Руда → металл → изделие, мастерская, качество и перевозка. Использовать данные и команды D10, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D06.02 — Тема и арт early_metals**
  - Реализация: Медь, глина, металлические инструменты; вести поставок. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D06.03 — Рынок труда early_metals**
  - Реализация: Рудокоп, кузнец, перевозчик; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D06.04 — Вести и связи early_metals**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D06.05 — Gate UI early_metals**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D07 — Античность — UI пакета

**Gate:** D2 · **Приоритет:** P3 · **Связь с основным backlog:** D11  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D07.01 — E-S04 уникальный цикл**
  - Реализация: Городские и общественные заказы, мастерская, ученичество, материалы. Использовать данные и команды D11, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D07.02 — Тема и арт classical**
  - Реализация: Слоновая кость, таблички, архитектурные мотивы; объявления. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D07.03 — Рынок труда classical**
  - Реализация: Писец, земледелец, ремесленник; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D07.04 — Вести и связи classical**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D07.05 — Gate UI classical**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D08 — Средневековье — UI пакета

**Gate:** D2 · **Приоритет:** P3 · **Связь с основным backlog:** D12  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D08.01 — E-S05 уникальный цикл**
  - Реализация: Цех, мастер, долгий заказ, ярмарка, обязательства. Использовать данные и команды D12, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D08.02 — Тема и арт medieval**
  - Реализация: Золото, дерево, ткань, знаки мастерских; городские вести. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D08.03 — Рынок труда medieval**
  - Реализация: Подмастерье, пекарь, ткач; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D08.04 — Вести и связи medieval**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D08.05 — Gate UI medieval**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D09 — Раннее Новое время — UI пакета

**Gate:** D3 · **Приоритет:** P3 · **Связь с основным backlog:** D13  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D09.01 — E-S06 уникальный цикл**
  - Реализация: Печатные тиражи, торговые поставки, навигация карточками, риски. Использовать данные и команды D13, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D09.02 — Тема и арт early_modern**
  - Реализация: Морская бирюза, бумага и карты; печатные/портовые вести. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D09.03 — Рынок труда early_modern**
  - Реализация: Печатник, картограф, корабельный ремесленник; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D09.04 — Вести и связи early_modern**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D09.05 — Gate UI early_modern**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D10 — Индустриальная эпоха — UI пакета

**Gate:** D3 · **Приоритет:** P3 · **Связь с основным backlog:** D14  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D10.01 — E-S07 уникальный цикл**
  - Реализация: Смена и норма, станки, обслуживание, выпуск партии. Использовать данные и команды D14, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D10.02 — Тема и арт industrial**
  - Реализация: Янтарь, металл и приборы; газеты и объявления фабрик. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D10.03 — Рынок труда industrial**
  - Реализация: Рабочий, механик, машинист; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D10.04 — Вести и связи industrial**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D10.05 — Gate UI industrial**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D11 — Ранний XX век — UI пакета

**Gate:** D3 · **Приоритет:** P3 · **Связь с основным backlog:** D15  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D11.01 — E-S08 уникальный цикл**
  - Реализация: Электрификация, радио, редакционные и технические заказы. Использовать данные и команды D15, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D11.02 — Тема и арт modern_early**
  - Реализация: Кремовый, редакционные полосы, радио; пресса. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D11.03 — Рынок труда modern_early**
  - Реализация: Электрик, журналист, радиотехник; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D11.04 — Вести и связи modern_early**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D11.05 — Gate UI modern_early**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D12 — Ранняя цифровая эпоха — UI пакета

**Gate:** D3 · **Приоритет:** P3 · **Связь с основным backlog:** D16  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D12.01 — E-S09 уникальный цикл**
  - Реализация: Ранние ПК, сети, распространение ПО, ремонт и продажа. Использовать данные и команды D16, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D12.02 — Тема и арт digital_dawn**
  - Реализация: Мятный, ретро-компьютеры; печатные и сетевые вести. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D12.03 — Рынок труда digital_dawn**
  - Реализация: Оператор ПК, техник, программист, продавец, механик; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D12.04 — Вести и связи digital_dawn**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D12.05 — Gate UI digital_dawn**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D13 — Ближнее будущее — UI пакета

**Gate:** D4 · **Приоритет:** P3 · **Связь с основным backlog:** D17  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D13.01 — E-S11 уникальный цикл**
  - Реализация: Автоматизация, вычисления, энергия, логистика, сервисные задачи. Использовать данные и команды D17, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D13.02 — Тема и арт near_future**
  - Реализация: Голубой, технические формы; сетевые сводки. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D13.03 — Рынок труда near_future**
  - Реализация: Оператор роботов, специалист AI, техник энергии, специалист услуг, логист; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D13.04 — Вести и связи near_future**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D13.05 — Gate UI near_future**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D14 — Далёкое будущее — UI пакета

**Gate:** D4 · **Приоритет:** P3 · **Связь с основным backlog:** D18  
**Вход UI:** UI-D04

- [ ] `Sonnet / Sol` **UI-D14.01 — E-S12 уникальный цикл**
  - Реализация: Снабжение колонии, автономные системы, синтез, ресурсные циклы. Использовать данные и команды D18, не вычислять правила в UI.
  - **Приёмка:** Все поддержанные входы, условия, время, результат и отказ видны; один полный цикл выполнен.

- [ ] `Opus / Astra` **UI-D14.02 — Тема и арт far_future**
  - Реализация: Сиреневый, орбитальные мотивы; сводки колонии. Подключить capability map, assetRefs и ключи EN/UK/RU.
  - **Приёмка:** Нет анахроничных вкладок; все используемые изображения имеют лицензию или fallback; контраст проверен.

- [ ] `Sonnet / Sol` **UI-D14.03 — Рынок труда far_future**
  - Реализация: Техник среды обитания, пилот грузовых дронов, оператор синтеза, координатор снабжения, специалист быта колонии; показать работодателей/поручения, требования, локальную оплату, смену работы и историю.
  - **Приёмка:** Все выпущенные профессии доступны через рынок; смена сохраняет опыт и имущество, несовместимый договор требует подтверждения.

- [ ] `Sonnet / Sol` **UI-D14.04 — Вести и связи far_future**
  - Реализация: Подключить каналы, активные эффекты, историю и переходы к уникальному циклу пакета.
  - **Приёмка:** Весть отображается в правильном календаре, чтение не изменяет эффект; недоступная ссылка объясняется.

- [ ] `Opus / Astra` **UI-D14.05 — Gate UI far_future**
  - Реализация: Случайный/ручной старт, Continue, работа, уникальный цикл, тема, EN/UK/RU, compact/wide, отсутствие пакета.
  - **Приёмка:** Один полный игровой путь и смена профессии проверены; совместимость Classic/modern сохранена.


## UI-D15 — Хроника и наследие

**Gate:** D5 · **Приоритет:** P3 · **Связь с основным backlog:** D19  
**Вход UI:** UI-D04; все выпущенные пакеты для финальной приёмки

- [ ] `Sonnet / Sol` **UI-D15.01 — D-S16 хроника**
  - Реализация: Главы, цели, доступные переходы, активная и архивные жизни.
  - **Приёмка:** Невыпущенная глава не запускается, текущая остаётся доступна.

- [ ] `Sonnet / Sol` **UI-D15.02 — D-S17 итог жизни**
  - Реализация: Профессии, история, локальные ресурсы, достижения, продолжение или завершение.
  - **Приёмка:** Нет обязательного окончания жизни; суммы разных эпох не сравниваются как одна валюта.

- [ ] `Sonnet / Sol` **UI-D15.03 — D-S18 переход**
  - Реализация: Preview следующей главы, переносимые и непереносимые вещи, подтверждение, transitionId.
  - **Приёмка:** Отмена и сбой оставляют корректную активную жизнь; повтор не выдаёт наследие.

- [ ] `Sonnet / Sol` **UI-D15.04 — D-S19 архив**
  - Реализация: Read-only прошлые главы, события и профессии, локализованная дата.
  - **Приёмка:** Песочница не переписывает хронику; архив не выдаёт повторных наград.


## UI-D16 — Интеграция и финальная приёмка

**Gate:** D5 · **Приоритет:** P3 · **Связь с основным backlog:** D20  
**Вход UI:** UI-D05–UI-D15

- [ ] `Sonnet / Sol` **UI-D16.01 — Регресс всех тем**
  - Реализация: Проверить 12 тем, состояния, fallback, переключение между слотами и языками.
  - **Приёмка:** Нет утечки иконок, текста, маршрутов или фильтров иной эпохи.

- [ ] `Sonnet / Sol` **UI-D16.02 — Тесты случайного старта**
  - Реализация: Все доступные эпохи, отсутствие пакета, повтор и фиксированные режимы, настройки.
  - **Приёмка:** Рандом не вызывается в UI; сохранённый план не меняется; default true.

- [ ] `Sonnet / Sol` **UI-D16.03 — Тесты рынка труда**
  - Реализация: В каждой эпохе найм/занятия, смена профессии, отказ, обучение и история.
  - **Приёмка:** Нет пути, требующего начать заново для смены работы, кроме явно фиксированного испытания.

- [ ] `Sonnet / Sol` **UI-D16.04 — Новости и технологии**
  - Реализация: Проверить каналы, календарь, активные эффекты, новые/устаревшие профессии, переходы.
  - **Приёмка:** Чтение не изменяет симуляцию; ссылки не ведут к анахронизмам.

- [ ] `Sonnet / Sol` **UI-D16.05 — Локализация и доступность Ages**
  - Реализация: Проверить длинные названия и локальные единицы, 150% текста, клавиатуру и touch.
  - **Приёмка:** Критичные действия доступны, нет обрезания и цветовых-only статусов.

- [ ] `Sonnet / Sol` **UI-D16.06 — Профилирование пакетов**
  - Реализация: Загрузка/выгрузка тем, виртуализация длинного рынка, 50 переходов и 10 смен слотов.
  - **Приёмка:** Нет роста живых подписок/ассетов без причины; реальные бюджеты задокументированы.

- [ ] `Sonnet / Sol` **UI-D16.07 — Монетизация эпох**
  - Реализация: Права DLC, статусы пакетов, отказ покупки, отсутствие пакета, бесплатные сценарии.
  - **Приёмка:** Недоступный DLC исключается из случайного старта; базовая карьера не блокируется.

- [ ] `Sonnet / Sol` **UI-D16.08 — Финальные сборки**
  - Реализация: Android/Web/Windows, сценарии D1–D5 и регресс Classic/Modern, фактические SDK.
  - **Приёмка:** Проверены артефакты одной версии, ограничения явно записаны.
  - **Решение (23.12.2026):** Android — в эмуляторе и на подключённом телефоне, если он есть.

- [ ] `Opus / Astra` **UI-D16.09 — Gate UI-D5**
  - Реализация: Сверить весь реестр экранов, 12 пакетов, тесты, локализацию и лицензии.
  - **Приёмка:** Нет P0/P1 UI дефектов; основной D5 закрывается отдельно, backlog не обещает даты.

## Итоговый чек-лист для ревью

- [ ] `Opus / Astra` Все экраны A-S01–20, B-S01–23, C-S01–17, D-S01–19 и E-S01–12 имеют реализованный маршрут/представление в соответствующем gate.
- [ ] `Opus / Astra` Classic завершён до расширения; шесть вкладок, функциональный аналог, без обязательной рекламы.
- [ ] `Opus / Astra` Современный рынок труда и исторические рынки показывают все выпущенные профессии; смена работы в одной жизни, не скрытое увольнение.
- [ ] `Opus / Astra` Новая игра Ages по умолчанию случайна; ручной выбор только после отключения настройки. Continue/фиксированные режимы не перебрасываются.
- [ ] `Opus / Astra` UI отображает реальные данные, не дублирует расчёты симуляции, сохраняет атомарность и корректную обработку ошибок.
- [ ] `Opus / Astra` Локализация, доступность, адаптивность, лицензии и сборки проверены; нет открытых P0/P1 дефектов.

## Открытые решения

Размеры, темы, группировка маршрутов и конкретное размещение файлов — проектные предложения спецификации, а не проверенный исходный код. Детали референса уточнить A00. Объём исторического арта и фактические бюджеты производительности определить на пилоте. Оценки часов назначать только после аудита. Этот backlog не меняет исходный GDD или основной roadmap.
