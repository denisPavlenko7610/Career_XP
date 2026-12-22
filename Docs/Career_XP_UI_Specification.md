# Career XP — UI/UX Specification

**Version 1.1 · 17.12.2026 · For Unity / Codex**

Основание: [Career_XP_GDD.md](Career_XP_GDD.md) v2.1, особенно §3–14, §17–24; [Tasks.md](Tasks.md) v2.1 (514 задач). Реализация: [Tasks.md](Tasks.md).

This document refines Presentation without replacing gameplay requirements, changing balance, or adding mandatory mechanics. The GDD defines game rules; this document defines presentation. The project UI was inspected on 2026-12-17: runtime UI Toolkit provides a responsive six-route shell, a bound Profile page, and a career action-card area; the remaining Classic route content is not yet complete, while `UiProbe` covers the basic UI Toolkit test surface. The compact navigation and profile styling below adapt only the hierarchy visible in the user's screenshots; do not add fictional gameplay data or copy original images, text, icons, or exact layout. Check current UnityTemplates catalog and module README before reusing a module.

Validation note: The selected `RD.Notifications` module is linked at `Assets/UnityTemplates/Modules/Presentation/Notifications`. Unity compilation and EditMode/PlayMode tests passed on 2026-12-17; Android/Web rendering remains unverified.

## 01. Принципы и объём по релизам

| Gate | UI должен уметь | Не делать раньше |
|---|---|---|
| A0–A1 | Аудит, тема, тестовый layout и контракты, минимальный UI для среза | Исторические темы, универсальный конструктор страниц |
| A2–A4 Classic | 6 вкладок, полный цикл оригинала, банк, ПК, ПО, обучение, отдых, турнир, имущество и бизнес; меню, настройки, сохранение | Собеседования, новости, новые потребности, эпохи |
| B1–B3 Programmer | Вакансии, продвинутые навыки, контракты, продукты, события, рынок, команда, аналитика | Не-IT уникальные профессии и исторические пакеты |
| C1–C6 Life | Универсальный рынок труда, смена профессий в одной жизни, уникальные рабочие циклы, слоты, социальная жизнь | Случайный выбор эпохи до D |
| D0–D1 Ages | Настройка эпохи, случайный старт по умолчанию, карточка прибытия, stone_age + modern, тематическая навигация | Все пакеты одновременно |
| D2–D5 | Остальные пакеты по одному, хроника и наследие | Обязательный 3D-мир, бессмертный персонаж |

Цель интерфейса — удовольствие от роста чисел и открытия возможностей, а не имитация офисного приложения. Все важные значения читаются за 2–3 секунды, работа/еда/отдых доступны за 1–2 нажатия, игрок заранее видит цену, время, эффект и причину запрета. Быстрые повторяемые действия не требуют лишнего подтверждения. UI не заставляет ждать реальное время. Данные показываются из симуляции, не рассчитываются независимо.

## 02. Информационная архитектура и маршруты

Classic: шесть постоянных корневых вкладок, в указанном порядке; подстраницы открываются внутри вкладки. Стабильные route ID не являются локализованными строками.

| Route | Вкладка | Подразделы |
|---|---|---|
| `classic.profile` | Профиль | IT XP, ранг, карма, рейтинг ПК, деньги, сытость, энергия, быстрые действия |
| `classic.finance` | Финансы | Банк, имущество, бизнес, корпорация |
| `classic.pc` | Компьютер | Слоты, интернет, пресеты, сравнение |
| `classic.software` | Программы | Купленные, доступные, закрытые, лицензии |
| `classic.career` | Учёба / работа | Ранги, рабочие блоки, подработки, образование, курсы, турниры |
| `classic.life` | Отдых / жизнь | Еда, сон, досуг, жильё, транспорт |

B/C: предлагаемые группы корневой навигации `profile`, `career`, `learning`, `assets`, `life`, `more`. В `career` — вакансии, текущая работа, фриланс, проекты; `learning` — навыки и обучение; `assets` — оборудование, магазин, финансы, бизнес; `life` — быт, связи, город; `more` — новости, достижения, статистика, настройки. На широких экранах раскрыть дочерние маршруты в sidebar. Новости дополнительно имеют прямой доступ из верхней панели с числом непрочитанных. Classic остаётся самостоятельной оболочкой. Не показывать заглушки невыпущенных систем.

D: те же семантические route ID (`career.market`, `learning.catalog`, `assets.tools`, `world.news`), но локализованные названия, вложенные разделы и видимость зависят от capabilities сессии. Например, `career.market` = «Занятия общины» в stone_age; `assets.exchange` = обмен; `learning.catalog` = наставники. Отсутствующий банк скрыть, а существующий, но временно недоступный инструмент показывать с требованиями. Переход по ссылке из новости повторно валидирует capability; если маршрут недоступен, открыть ближайший доступный раздел с объяснением. UI никогда не выдаёт доступ сам.

Навигационный стек: Menu → Session shell → Root tab → Subpage → Details → Modal. Back/Esc/Android Back закрывает верхнюю модаль, затем страницу, затем возвращает к корню вкладки, затем предлагает меню/выход (с учётом платформы). Не расходует игровое время. Фильтры, позиция прокрутки и выделение сохраняются независимо для каждого route при неизменном `sessionId`; при его смене сбрасываются к значениям по умолчанию. Системный Back не должен приводить к повтору команды. Длинные deep links использовать только по устойчивым ID. Web: не перехватывать Back браузера без проверки интеграции; обеспечить видимый Back в игре.

## 03. Компоновка и адаптивность

Единицы ниже — логические единицы дизайна после масштабирования панели, не физические пиксели. Базовый портрет 390×844. Начальные breakpoint: compact <720, medium 720–1099, wide ≥1100; измерять доступную ширину корневого UI после safe area, а не модель устройства. При смене размера сохранять активный route, позицию прокрутки страницы и текущую сессию. Минимальная целевая ширина 320; горизонтальный скролл допускается только внутри специализированной таблицы/графика, не всей страницы.

| Зона | Compact | Medium | Wide |
|---|---|---|---|
| Header | 52–64, деньги/ресурс, дата, меню, новости с B | То же + статус | 56–72, контекст эпохи/работы |
| Навигация | Внизу экрана: 6 иконок с локализованными подписями, 64–76 | Слева 64–88, иконки с подписями/tooltip | Classic: горизонтальные вкладки под header. B–D: слева 208–248 |
| Контент | 1 колонка, вертикальный ScrollView | 1–2 колонки по min-width | Classic: до 3 колонок, шкалы над содержимым, справа карьера и быстрые действия |
| Контекст справа | В карточках/переходах | Встроенный блок | 260–320 при достаточной ширине; иначе скрыть и дать прямой маршрут |
| Диалог | Bottom sheet или полноэкранный при длинном тексте | Центр, до 600 | Центр 420–640; длинные детали в отдельной странице |

На 320 ширины шесть вкладок по ~53 дают достаточный target; использовать оригинальные иконки 20–24 и короткие локализованные подписи с переносом, не уменьшать текст до нечитаемости. При увеличенном тексте допускается двухстрочная панель/компактные иконки с доступным полным названием; проверить конкретное решение на 320. Header и верхняя панель вкладок фиксированы, содержимое прокручивается ниже них. Sticky footer деталей не перекрывает последний элемент списка. Safe area, экранная клавиатура и resize браузера должны менять доступную область. На desktop поддержать колесо, Tab/Shift+Tab, Enter/Space, Esc; не полагаться на hover. Touch target минимум 44×44, цель 48×48.

```text
CLASSIC / portrait                         WIDE / B–D (example)
┌─────────────────────────┐                ┌──────────────────────────────────────────────┐
│ $150     Day 1 08:00  ☰ │                │ CAREER XP   Day 24   $1240   ☰               │
├─────────────────────────┤                ├──────────┬────────────────────┬──────────────┤
│ ◉ Me  ▤ Bank  ▣ PC ... │                │ Profile  │ Career             │ Character    │
├─────────────────────────┤                │ Work     │ Current work       │ Satiety  80  │
│ PROFILE                 │                │ Learning │ Search / filters   │ Energy   85  │
│ IT rank          0 XP   │                │ Assets   │ [Offer]            │              │
│ Karma: Citizen       0  │                │ Life     │ [Offer]            │ News         │
│ SATIETY   ███████░  80  │                │ More     │ [Offer]            │ [Story]      │
│ ENERGY    ████████  85  │                │          │ ...                │              │
│ [Work]      [Study]     │                └──────────┴────────────────────┴──────────────┘
│ [Eat]       [Rest]      │
└─────────────────────────┘
```

Схемы — wireframes, не окончательный арт.

### UI-A01.04 — Classic screen wireframes

These are logical-unit layouts, not pixel-perfect assets. The example amount is illustrative; runtime money remains
localized and must be shown in full without rounding or truncation.

| Viewport width | Shared shell and navigation |
|---|---|
| 320 | Fixed 52–56 header, then a six-item icon-and-label strip about 64–76 units high; one scrollable content column with 12-unit page padding. Keep each hit area at least 48×48 and retain a full localized accessible name. |
| 390 | Fixed 56–64 header, then a six-item icon-and-label strip; one scrollable content column with 12-unit page padding and safe-area inset. |
| 1280 | Fixed header and persistent six-route left navigation, 208–248 units wide; centered content column; optional 260–320-unit context rail only when the remaining content width stays usable. |

| Screen | 320 | 390 | 1280 |
|---|---|---|---|
| Profile | Header → six-item top navigation → XP/rank/karma section → satiety and energy rows → Work/Study/Eat/Rest quick actions in a 2×2 grid. Work opens rank requirements and orders; Study opens courses. | Same order with comfortable row spacing; keep the four quick actions together below the status sections. | Left navigation → profile summary and needs in the center → work/study/food/rest actions beside the summary; optional context rail is nonessential. |
| Work | Header and top navigation → current-job section → filters in a sheet → stacked offer cards, each showing pay period, requirements and a visible action. | Header and top navigation → current-job card → compact filter row → stacked offer cards with full pay and action visible. | Left navigation → filters and offer list in the center → selected-offer details in the right rail when space permits; keep the apply action on the offer card. |
| PC | Header and top navigation → compact PC summary → one slot per row → upgrade cards stacked with full price and effect → compare in a sheet. | Same single-column order; slot values and upgrade prices remain visible without horizontal scrolling. | Left navigation → build summary and slot list in the center → selected part comparison and requirements in the optional right rail. |
| Finance / bank | Header and top navigation → full balance card → bank actions/account → property comparison and business cards stacked vertically. Property cards show ownership, active status, effects, prices and monthly costs. | Same single-column order with the balance prominent and account actions immediately below it; property comparisons remain stacked and readable. | Left navigation → balance and account/ledger in the center → property and business cards in the adjacent content column or context rail. |

At every width, the six Classic routes remain Profile, Finance, Computer, Programs, Study/Work and Rest/Life; narrow labels
may be abbreviated visually but retain their full localized accessible names. The Work and Study sections are one tap from
their Profile quick actions; rank requirements and course lists are brought into view, and an available action takes at
most one additional tap. An offer card exposes its action directly, so applying from Profile takes at most two taps.
Format the entire localized money value (for example, `$1,234.56`) as a single readable amount; allow wrapping or a taller
card rather than clipping, ellipsizing or shrinking financial text below the specification.

## 04. Visual system

Approved Classic/Modern tokens follow GDD section 11 ("midnight and amber"): one navy background family, one amber
accent, pictures graded to the same tones and monochrome outline icons; no glows. These opaque sRGB values are
canonical for `Assets/_Project/UI/Theme/Tokens.uss`.

| Token | USS variable | Value | Use |
|---|---|---|---|
| Background | `--color-background` | `#141C36` | Page background |
| Surface | `--color-surface` | `#212C52` | Cards and list surfaces |
| Raised surface | `--color-surface-raised` | `#2B3864` | Selected surfaces and dialogs |
| Border | `--color-border` | `#3E4D7A` | Decorative dividers only |
| Primary text | `--color-text-primary` | `#F8F1E6` | Main labels and values |
| Secondary text | `--color-text-secondary` | `#CFD8EE` | Supporting text |
| Accent | `--color-accent` | `#F3BD76` | Primary action and selected route |
| On accent | `--color-on-accent` | `#241806` | Text on accent controls |
| Accent hover | `--color-accent-hover` | `#F8CD92` | Hover-only accent state |
| Positive | `--color-positive` | `#A9E2B2` | Income and improvements |
| Warning | `--color-warning` | `#F2C46D` | Risk and requirements |
| Negative | `--color-negative` | `#F0A49A` | Costs and refusal |
| Focus | `--color-focus` | `#A8C8F5` | Visible keyboard focus indicator |

| Token group | Approved values |
|---|---|
| Spacing | 4 / 8 / 12 / 16 / 24 / 32 logical units (`--space-1`, `--space-2`, `--space-3`, `--space-4`, `--space-6`, `--space-8`) |
| Page padding | 12 compact / 20 medium / 24 wide logical units |
| Shell navigation | `--shell-navigation-height` 72; `--shell-navigation-item-height-medium` 64; `--shell-menu-button-width` 88 logical units |
| Tab icon layout | `--shell-navigation-icon-size` 20; compact icon/caption offsets 6/26; wide icon/caption insets 12/44 logical units |
| Card gap | 8–12 logical units |
| Corner radius | 8 / 12 / 16 logical units |
| Minimum touch target | 48 × 48 logical units |
| Status icon size | 24 logical units (`--status-icon-size`) |
| UI icon size | 24 logical units (`--icon-size`) |
| Type sizes | Caption 12; body 16; card title 18; screen title 24; display 32; financial value 24 logical units |

Use the bundled static Noto Sans files for all launch locales: Regular for body/caption, Medium for labels, SemiBold for
card titles/buttons, and Bold for screen titles/financial values. The font covers English, Ukrainian and Russian. Its
SIL Open Font License 1.1 is recorded in [ASSET_REGISTRY.md](ASSET_REGISTRY.md) and kept at
`Assets/_Project/Art/Fonts/OFL.txt`; bundling is permitted, selling the font by itself is not, and modified versions
must follow the Reserved Font Name condition. No additional fallback font is required for EN/UK/RU.

Contrast was calculated from the opaque sRGB token values using relative luminance and the WCAG contrast-ratio
formula, rounded to two decimals. The project target is at least 4.5:1 for normal text and 3:1 for large text and
important visual boundaries. All listed text and focus combinations exceed their applicable target:

| Foreground | Background | Ratio |
|---|---|---:|
| Primary text `#F8F1E6` | Background `#141C36` / surface `#212C52` / raised `#2B3864` | 14.98 / 12.1 / 10.1:1 |
| Secondary text `#CFD8EE` | Background `#141C36` / surface `#212C52` / raised `#2B3864` | 11.78 / 9.51 / 7.94:1 |
| On-accent text `#241806` | Accent `#F3BD76` | 8.92:1 |
| Accent `#F3BD76` | Surface `#212C52` | 7.99:1 |
| Positive `#A9E2B2` | Surface `#212C52` | 9.19:1 |
| Warning `#F2C46D` | Surface `#212C52` | 8.33:1 |
| Negative `#F0A49A` | Surface `#212C52` | 6.78:1 |
| Focus `#A8C8F5` | Background `#141C36` | 9.8:1 |

The border color is only decorative; never use it as the sole indicator of focus, selection, availability or status.
Pair status colors with text, icons or signs. These are static color checks, not rendered-text or platform
accessibility certification.

`PanelSettings` uses `ScaleWithScreenSize` with `Expand` and a 390x640 reference: the panel is never smaller than
390x640 logical units, so text and touch targets stay readable on low resolutions; choose responsive layouts from the post-scale available width. Editor/Game View at a
reported 110 DPI differs from a 160 DPI target, so do not treat it as device-scale proof. Real Android and Web checks
remain under `UI-A01.03`.

Implementation decision: replace the probe's earlier palette with these canonical tokens; use USS variables for colors,
spacing, radii, focus width and type sizes. Lists use one row per item on a surface panel with thin dividers. The standard UI icon box is 24 logical units; documented exceptions may use 20 or 32, while
illustrations use 64/96. A critical action always retains a text label.
Support default/hover/focus/pressed/
selected/disabled/busy/success/error states. Respect reduced-motion settings; keep ordinary animations to 100–200 ms
and progression feedback at or below 350 ms. Sound and haptics remain optional and disableable.

Shared semantic classes live in `Assets/_Project/UI/Theme/SharedStyles.uss`; screens compose these classes rather than
copying token values into screen styles:

| Group | Classes | Responsibility |
|---|---|---|
| Typography | `.text-body`, `.text-caption`, `.text-title`, `.text-display`, `.text-financial` | Shared type scale and bundled font weights |
| Foreground | `.text-primary`, `.text-secondary`, `.text-accent`, `.text-positive`, `.text-warning`, `.text-negative` | Semantic text colors from theme tokens |
| Spacing | `.padding-2`, `.padding-4`, `.margin-bottom-2`, `.margin-right-2` | Reusable padding and separation |
| Surfaces | `.surface`, `.surface-raised`, `.surface-warning` | Standard card, raised and warning containers |
| Layout | `.layout-page`, `.layout-content`, `.layout-row`, `.layout-column` | Shared page foundation and flow |
| Components | `.ui-card`, `.ui-stat-tile`, `.ui-section`, `.ui-separator`, `.ui-status-indicator`, `.ui-status-icon` | Reusable content blocks; long text and values wrap without clipping |
| Icons | `.ui-icon`, `.ui-icon-image`, `.ui-icon-fallback` | Stable catalog keys, 24-unit default sizing, visible missing-texture fallback and developer diagnostic |

Every screen imports `Tokens.uss` before `SharedStyles.uss`. Screen-specific USS may arrange components but must not
redefine palette values or duplicate these shared semantic rules.

Buttons use shared classes in `SharedStyles.uss`; every actionable button has the `.button` base class and a semantic
variant:

| Variant/state | Classes or selector | Appearance and behavior |
|---|---|---|
| Primary | `.button-primary` | Accent surface with on-accent text for the main action |
| Secondary | `.button-secondary` | Raised surface, primary text and a visible border |
| Destructive | `.button-destructive` | Surface with negative text and border; retain a text label |
| Focus | `.button:focus` | Two-pixel focus-color border; border width stays reserved in every state |
| Pressed | `.button-primary:active`, `.button-secondary:active`, `.button-destructive:active` | A visible surface change while the pointer is down |
| Disabled | `.button:disabled` | Muted semantic colors; native `SetEnabled(false)` prevents activation |
| Busy | `.button-busy:disabled` | Accent border while disabled; apply the busy class together with `SetEnabled(false)` |

The `.button` minimum height comes from `--touch-target` (48 logical units) and horizontal padding from the spacing
tokens. A single submit or pointer click invokes the handler once; disabled and busy buttons ignore both input paths.

## 05. Библиотека компонентов

| ID | Компонент | Входные данные и поведение |
|---|---|---|
| W01 | AppHeader | Дата, ресурс/валюта, режим, уведомления; полная сумма по нажатию/tooltip |
| W02 | NavigationItem | Route, labelKey, icon, selected, unread; активный текст/форма |
| W03 | StatTile | Label, formatted value, icon, delta; не округлять требования |
| W04 | NeedBar | Localized label and value/max, input-validity status, and explicit textual good direction; 100 is good for satiety/energy. Preserve invalid input in the text and clamp only the visual fill |
| W05 | ActionCard | Название, duration, costs, rewards, effects, requirements, availability, command; один commit |
| W06 | RequirementList | Выполнено/нет, current/required, причина, допустимый маршрут решения |
| W07 | ItemCard | Иллюстрация, цена, владение, сравнение, слот; fallback изображения |
| W08 | JobOfferCard | Профессия, работодатель/община, тип, оплата, график, срок, условия |
| W09 | SkillRow | Текущий уровень/XP, порог, доступное обучение, профессия |
| W10 | FilterBar | Search, sort, chips, clear, count; сохранять только в сессии |
| W11 | ProgressCard | Этапы, готовность, срок, следующий шаг, текущее состояние |
| W12 | MoneyResourceAmount | Формат валюты/количества/единицы; не предполагать наличие денег |
| W13 | TransactionPreview | До/после, расход/поступление, предупреждение; повторная проверка при commit |
| W14 | ResultToast | Результат из команды; группировать неважные сообщения, ошибки не терять |
| W15 | Dialog / Sheet | Заголовок, последствия, cancel, confirm; управление фокусом и Back |
| W16 | AsyncState | Skeleton/busy, retry, error, empty; не показывать старые данные другой жизни |
| W17 | NewsCard | Канал, дата, текст, активный эффект, статус прочтения, переход |
| W18 | EventChoiceCard | Решение, известные последствия, условие, неизвестный риск; без ложной гарантии |
| W19 | EraCard | Эпоха, регион, профессии, механики, статус пакета; только ручной старт |
| W20 | SaveSlotCard | Режим, эпоха (с D), дата, статус, Continue/load; recoverable/missing pack |
| W21 | HistoryTimeline | Записи с датой и неизменяемым ID, пагинация, фильтры |
| W22 | ComparePanel | Текущие и новые значения, цена, итог, последствия; текстовые знаки +/- |
| W23 | EmptyState | Причина, полезное действие, reset filters/back; без фиктивных предложений |
| W24 | ContextHelp | Короткое объяснение правила, ссылка на доступный экран, клавиатурный фокус |
| W25 | VirtualizedList | Стабильные IDs, reset recycled row, bind/unbind, сохранение scroll anchor |
| W26 | CalendarSchedule | Игровой день/смены, конфликты, действие по выбранному интервалу (B+) |
| W27 | MetricChart | Подписи и единицы, период, пустые данные, числовая альтернатива (B+) |
| W28 | ProfessionCard | Профессия, квалификация, опыт, доступные предложения, текущая занятость (C+) |
| W29 | ResourceStockRow | Количество, единица, резерв/расход, вместимость при наличии (D+) |

Не создавать все компоненты в A0. Реализовывать по первому потребителю. Для каждого: UXML/USS, presenter/binding, состояние disabled/busy/error, EN/UK/RU ключи, доступный ввод, тест повторного использования. В списках виртуализировать длинные каталоги по мере необходимости; не строить экран на сотнях отдельных GameObject.

## 06. Реестр экранов Classic (A)

Формат: ID / route / родитель / содержимое / действия и проверяемые состояния. ID используются в UI backlog и тестах. Модали не требуют отдельной сцены.

| ID / route | Содержимое и действия | Особые состояния / приёмка |
|---|---|---|
| A-S01 `menu` | Название, Continue, New Game, Settings, выход там, где применимо | Нет сейва → Continue недоступна; повреждение → recovery; не показывать эпохи |
| A-S02 `settings` | Язык EN/UK/RU, громкость/звук, вибрация, масштаб текста, сброс | Переключение без рестарта жизни; сброс игры отдельно от настроек |
| A-S03 `classic.profile` | XP, ранг, карма/статус, деньги, сытость и энергия, быстрые действия | После действия один согласованный snapshot; предупреждения о низких нуждах |
| A-S04 `classic.career.rank` | All 10 ranks, current/next rank, XP, pay, additional requirements, promotion, and selectable 1/2/4-hour work blocks | Rank and work availability plus work-block duration, immediate reward, XP, and energy effects come from Query; promotion updates only after its result; a successful work block credits the wallet immediately, not as monthly salary |
| A-S05 `classic.career.gigs` | All 21 side jobs, localized-name/ID search, availability filter, time/XP/reward/energy and requirements from the career projection | Clearing search and availability filter reveals all catalog entries; filtering changes visible cards only, never progression; unmet requirements open a solution route, and Back restores the source card and scroll position |
| A-S06 `classic.pc` | Рейтинг ПК, CPU/GPU/RAM/SSD/монитор/интернет, текущие детали и их уровни, пять пресетов с полной ценой комплекта и целевым рейтингом | Текущий пресет определяется точным совпадением шести ID экипированных деталей; пресет не добавляет бонус к фактическому рейтингу |
| A-S07 `classic.pc.compare` | Сравнение слота или пресета, стоимость замены/продажи, новый рейтинг | Подтвердить замену; отказ при изменении остатка; старый предмет корректно учтён |
| A-S08 `classic.software` | Лицензии, категории, owned/available/locked, требования и открываемые действия | Купленное нельзя купить повторно; ссылка на соответствующий заказ |
| A-S09 `classic.career.education` | 4 вида образования, требования, время, стоимость, эффект | Текущий уровень выделен; закрытое образование объясняет требования |
| A-S10 `classic.career.courses` | Каталог курсов, начать/продолжить, прогресс и награда | Купленное не списывает цену повторно; завершённый курс не выдаёт повторный XP |
| A-S11 `classic.finance.bank` | Кошелёк, депозит, ставка/лимит, следующий расчёт, внести/снять | Числовое поле и «Всё»; 0/отрицательное/больше остатка не проходят |
| A-S12 `classic.life.food` | 8 блюд, цена, время, восстановление, бесплатная помощь | При $0 есть путь к восстановлению; полная сытость не ломает шкалу |
| A-S13 `classic.life.rest` | 6 вариантов отдыха, сон, досуг, стоимость и эффекты | Бесплатный отдых доступен; предупреждение о расходе времени |
| A-S14 `classic.career.tournament` | 3 сложности, условия участия, тренировочный режим, cooldown | 5 вопросов, текущий шаг, отправка один раз, итог/награда/причина отказа |
| A-S15 `classic.life.housing` | 10 вариантов жилья, текущее, цена, эффект и ежемесячные расходы, сравнение | Покупка/смена по правилам экономики, явные последствия; финансовый прогноз обновляется из состояния |
| A-S16 `classic.life.transport` | 10 видов транспорта, стоимость, текущий эффект и ежемесячные расходы, сравнение | Доступность и владение из данных, не из UI; финансовый прогноз обновляется из состояния |
| A-S17 `classic.finance.business` | 9 бизнесов, раздельные списки купленных и доступных, требования ранга, цена, доход/обслуживание/чистый прогноз за игровой месяц, уровень, окупаемость и стоимость улучшения | Выплаты только при продвижении игровых часов; открытие страницы не начисляет доход; для закрытой игры начисления не обещаются |
| A-S18 `classic.finance.corporation` | Условия создания, список выполненных требований, итог | Повтор создания не списывает средства; цель достигнута без принудительного конца игры |
| A-S19 `save.recovery` | Ошибка primary, статус валидности backup, retry загрузки primary, подтверждаемое восстановление backup, возврат в главное меню | При отмене/ошибке файлы и текущая сессия не меняются; backup нельзя восстановить до успешной проверки |
| A-S20 `tutorial` | Контекстные шаги: первая работа, еда, сон, апгрейд, банк | Пропуск/повтор, без повторных наград и блокирования обычной навигации |

Пример карточки подработки (цифры из GDD §3, а не самостоятельный баланс UI):

```text
Простой заказ                        ДОСТУПНО
+ $12      +10 XP        1 ч
Энергия −8     Сытость: расход за время
[Требования ✓]                     [Выполнить]
```

После нажатия показать busy только на время команды; затем обновить header, профиль, карточку и toast из результата. Если action запрещён, вместо эффекта показать конкретную причину и путь к восстановлению. Не показывать приблизительное значение как гарантированное, если система содержит риск. В Classic нет зарплаты за месяц, вакансий с интервью, стресса и обязательных новостей.

## 07. Экраны Programmer (B)

| ID / route | Содержимое и действия | Особые состояния / приёмка |
|---|---|---|
| B-S01 `learning.skills` | Уровни 0–20, поиск, группы навыков, доступное обучение | Прогресс и XP из snapshot; не терять общий навык при смене специализации |
| B-S02 `learning.specializations` | GameDev/Web/Mobile/AI/Security, требования и доступность | Направления не взаимоисключающие |
| B-S03 `learning.perks` | Перки, условия, эффект, unlock | Показывать причину, а не только замок |
| B-S04 `career.market` | Вакансии, фильтры, зарплата/график/работодатель/требования/срок | Пустая неделя и фильтр без совпадений различаются |
| B-S05 `career.offer` | Детали, условия, отклик, интервью, решение, принятие | Истекшее предложение, отказ, испытательный срок; не дублировать отклик |
| B-S06 `career.current` | Должность, график, норма и часы, зарплата/дата, повышение/увольнение | Рабочий блок не выдаёт месячную зарплату сразу; безработный → рынок |
| B-S07 `career.contracts` | Фриланс: список, дедлайн, часы, риск, награда; активные/архив | Просрочено, отменено, выполнено; не смешивать с наймом |
| B-S08 `career.contract.detail` | Прогресс, качество, срок, рабочие блоки, сдача, отмена | Проверка дедлайна и условий на commit, статус выплаты |
| B-S09 `life.needs` | Здоровье, стресс, настроение, сон/еда, способы восстановления | Шкалы «плохо/хорошо» явно подписаны |
| B-S10 `life.schedule` | Расписание, автоматическая еда и отдых, конфликты | Предпросмотр; не создавать пересекающиеся блоки |
| B-S11 `projects.list` | Черновики, разработка, выпущенные, архив; создание | Пустое состояние → начать проект |
| B-S12 `projects.create` | Идея, тип, объём, бюджет, параметры, оценка часов | Отмена без списания; нет фиктивно точного прогноза продаж |
| B-S13 `projects.detail` | Разработка/тестирование, качество, техдолг, прогресс, публикация | Публикация только по требованиям, риск раннего релиза объяснён |
| B-S14 `projects.sales` | Продажи, отзывы, цена, расходы, поддержка/обновления | До релиза нет продаж; реальные начисления из ledger |
| B-S15 `world.market` | Спрос, тенденции, технологии, AI-инструменты, переходы | Разделять прогноз и действующий модификатор |
| B-S16 `world.news` | Лента, дата, категория, эффект и переход | Чтение не применяет эффект повторно |
| B-S17 `events.choice` | Событие, условия, варианты, возможные последствия, итог | Не более одного блокирующего события за день по GDD; состояние решения сохраняется |
| B-S18 `business.studio` | Студия, доход/расход, сотрудники, задачи, офис | Нулевой штат/убыток/недостаток средств; без бесплатного найма |
| B-S19 `business.employee` | Кандидаты, роли, оплата, загрузка, найм/увольнение, делегирование | Нет двойного назначения, условия подтверждены |
| B-S20 `finance.ledger` | Доход/расход по категориям, период, баланс, график | Суммы согласованы с ledger; пустой период ≠ ошибка |
| B-S21 `profile.achievements` | Достижения, критерии, полученные/закрытые | Награда не повторяется при открытии |
| B-S22 `store.support` | Remove Ads, Supporter, покупки/восстановление, доступность | Цена из SDK; cancel/pending/fail/owned; скрыть недоступную покупку |
| B-S23 `ads.reward` | Добровольный оффер, размер награды, cancel, результат | Unavailable/timeout/cancel не начисляют; подтверждённая награда ровно один раз |

### Формат вакансии и контракта

Заголовок должности → профессия → работодатель → тип занятости → оплата с периодом и валютой → график → требования current/required → срок предложения → действие. Не сравнивать напрямую $/час с $/месяц без нормализации из Query; если нормализации нет, группировать по периоду. Не скрывать недоступные предложения, если их можно открыть обучением. Отклик и принятие — отдельные операции. Результат собеседования показывать как оценку/результат по правилам, а не обещание.

## 08. Экраны Life (C): не только IT

| ID / route | Содержимое и действия | Особые состояния / приёмка |
|---|---|---|
| C-S01 `career.professions` | Все выпущенные профессии, квалификация, освоенность, доступные предложения | Не фильтровать автоматически по текущей профессии; нет обязательного выбора класса |
| C-S02 `career.profession.detail` | Навыки, ранги, способы обучения, рабочие предложения, инструменты | Профессия ≠ должность; можно учиться, оставаясь в найме |
| C-S03 `career.market` (расширение B-S04) | Все отрасли, фильтры профессии/оплаты/графика/условий/типа занятости | Default «Все профессии»; не-IT не требует IT XP |
| C-S04 `career.change` | Новые условия, несовместимый текущий договор, дата, расчёт/обязательства | Явное подтверждение; отмена безопасна, имущество и опыт не сбрасываются |
| C-S05 `career.history` | История работ, квалификаций и завершённых договоров | При возврате виден прежний прогресс |
| C-S06 `career.selfemployment` | Самостоятельная работа, совместимые подработки, основная занятость | Конфликт графика и последствия отказа видимы |
| C-S07 `profession.creator` | Видео/контент, аудитория, спонсоры | Доход/охват из симуляции, отдельный цикл |
| C-S08 `profession.design` | Брифы, портфолио, ассеты | Работа клиента и свой продукт различаются |
| C-S09 `profession.technical` | QA-дефекты, DevOps-надежность, AI-ресурсы | Capability-specific виджеты, не копия экрана программиста |
| C-S10 `profession.art` | Рукопись/издатель/роялти; музыка/выступления | Разные типы результатов, общие проекты |
| C-S11 `profession.production` | Инженерные проекты, рецепты, производство/ресторан | Затраты, материалы/оборудование, выход, качество |
| C-S12 `profession.services` | Продажи, логистика, доставка, услуги | Смена, маршрут/срок, запасы или обслуживание согласно профессии |
| C-S13 `life.contacts` | NPC, связи, события, действия и последствия | Не предлагать недоступного NPC; без 3D |
| C-S14 `life.city` | Районы, услуги, жильё, переходы к действиям | Карточки вместо карты мира |
| C-S15 `menu.saves` | Несколько жизней, загрузить, новый слот, архив/удаление по правилам | Подтверждение необратимого удаления; неверный слот не затирается |
| C-S16 `menu.scenarios` | Стартовые сценарии, условия, цели, unlock | Сценарий может назначать работу, обычный старт — нет |
| C-S17 `profile.legacy` | Метапрофиль, коллекция профессий, достижения, косметика | Не переносить деньги между жизнями без правила |

Рабочий поток C/D: Все профессии → предложение → требования → обучение при необходимости → отклик → оценка → условия → подтверждение смены при конфликте → текущая работа → выплаты/история. Отдельно доступна самостоятельная деятельность. Для каждой профессии показать хотя бы один достижимый путь к работе и оплате. После увольнения не редиректить на создание нового персонажа. У игрока одна основная занятость и совместимые подработки (GDD §10). UI не рассчитывает конфликт самостоятельно, использует ответ Application. При отказе показать альтернативы и возвращение к тому же фильтру списка.

```text
РАБОТА И КАРЬЕРА
Текущая работа: Курьер      [Условия] [История]
[Все профессии ▼] [Доступность ▼] [Оплата ▼] [График ▼]
Повар | Кафе          $… / месяц  [Требования] [Отклик]
Продавец | Магазин    $… / месяц  [Доступно]   [Отклик]
Программист | Студия  $… / месяц  [Нужен C#]   [Обучение]
```

Приёмка: курьер → продавец → повар → обучение программированию → IT → возврат к ресторанному бизнесу в том же слоте, без сброса навыков и имущества. Для теста можно использовать валидный подготовленный fixture; отдельный игровой прогон должен подтверждать достижимость без debug.

## 09. Ages (D): новая жизнь, выбор эпохи и адаптация

### Маршрут новой игры — обязательный контракт GDD §17

```text
Новая игра (основная кнопка, D1+)
  ├─ randomEraOnNewGame == true (default)
  │     → запрос стартового плана → атомарная запись слота → карточка прибытия → профиль
  └─ false → список эпох → выбор эпохи → регион/сценарий опционально
        → запрос стартового плана → атомарная запись слота → карточка прибытия → профиль
Продолжить → загрузка существующего слота → профиль/последний валидный маршрут
Другие режимы → Classic / Modern / Chronicle / Challenge → их фиксированные правила
```

Настройки → Игровой процесс → `[x] Случайная эпоха при новой игре`, пояснение «Влияет только на новые обычные жизни». Default `true`, миграция без поля `true`, сброс `true`; сохранение настройки отдельно от сейвов. В случайном режиме не показывать обязательный выбор профессии, эпохи, региона или сценария. Прибытие — краткая информативная карточка, не дополнительный экран выбора. Можно перейти к профилю или сразу к работе; не предлагать платный переброс. Новый выбор производится в Application, равновероятно по доступным эпохам, затем совместимый регион/сценарий. Повтор эпохи разрешён. UI не вызывает Random и не вычисляет доступность пакета самостоятельно. При нуле кандидатов — объяснение и возврат в меню без создания слота. При одной эпохе — обычный старт. Слоты с отсутствующим пакетом не подменяются modern. До D1 обычная новая игра сохраняет прежние правила. Нельзя требовать эпохи для завершения A/B/C.

| ID / route | Содержимое и действия | Особые состояния / приёмка |
|---|---|---|
| D-S01 `menu.ages` | Continue, New Game, другие режимы, Settings, слоты | Основная кнопка запускает Era Sandbox; фиксированные режимы отдельно |
| D-S02 `settings.gameplay` | Галочка random era, пояснение и reset | Default true, сохраняется, влияет только на будущие обычные жизни |
| D-S03 `menu.eras` | Список доступных эпох, условия, профессии, статус | Только ручной старт; невыбранная эпоха не запускается; недоступные исключены из выбора |
| D-S04 `menu.era.detail` | Регион, климат/сценарий, календарь, профессии, механики, единицы | Опциональный регион/сценарий, валидный default; выбор профессии не обязателен |
| D-S05 `session.arrival` | Название эпохи, регион, сезон/дата, стартовые ресурсы, занятия, краткая цель | Показывается после commit; перейти к работе или профилю, не создавать слот повторно |
| D-S06 `session.profile` | Контекст эпохи, нужды, текущая работа, ресурсы, ближайшие цели | Без денег в безденежном сценарии; шкалы и дата локализованы |
| D-S07 `career.market` | Предложения работодателей/общины всех профессий, тип оплаты и требования | Доступность из WorkOffer Query; найм/ученичество/поручения согласно эпохе |
| D-S08 `assets.tools` | Инструменты, слоты, доступные методы, материал, качество | Нет анахроничных предметов, требования из технологического контекста |
| D-S09 `assets.stock` | Запасы пищи/сырья/энергии, единицы, поступления/расход, вместимость при наличии | Не форматировать ресурс как деньги; предупреждения о нехватке |
| D-S10 `assets.exchange` | Обмен: отдать/получить, контрагент, остатки, preview | Без универсальной денежной цены для безденежной экономики; отказ атомарен |
| D-S11 `learning.technology` | Технологии, prerequisites, доступность методов, изменения рынка | Будущая технология не считается доступной; доступность по региону/дате |
| D-S12 `world.news` | Канал, дата события/получения, заголовок, активный эффект, срок | Устная весть/газета/сеть; факт/вымышленный сценарий; чтение без повторного эффекта |
| D-S13 `world.event.detail` | Причины, последствия, затронутые ресурсы/профессии, выбор при наличии | Просроченные эффекты архивированы; событие не применяет UI |
| D-S14 `world.context` | Регион, сезон, локальный спрос, состояние рынка, технологические рубежи | Без симуляции всей планеты; только фактические данные сессии |
| D-S15 `save.missingPack` | Название недоступной эпохи, причина, retry/назад, доступный способ восстановления | Исходный слот сохраняется без изменения; без автоматической покупки |
| D-S16 `chronicle.overview` | Главы, цели, доступные переходы, история | D5; незавершённая глава остаётся активной |
| D-S17 `chronicle.summary` | Итог жизни, профессии, ресурсы в локальных единицах, достижения | Продолжить жизнь или завершить главу добровольно |
| D-S18 `chronicle.transition` | Следующая доступная глава, переносимые/непереносимые элементы, подтверждение | Транзакция transitionId; отсутствие пакета не уничтожает жизнь |
| D-S19 `chronicle.archive` | Снимки прошлых жизней, даты, профессии и события | Read-only; отдельная песочница не переписывает историю |

### Темы и специальные представления всех 12 эпох

Цвета — предлагаемые accent / background; остальная палитра подбирается под контраст, статусы и фокус сохраняют семантику. Не делать отдельные копии всей оболочки. Современная тема наследует B/C. Термины ниже — иллюстрации игрового контента, не утверждение исторической точности.

| Era ID | Тема (accent / background) | Рынок труда, ресурсы и уникальный экран | Вести и визуальный язык |
|---|---|---|---|
| `stone_age` | охра `#F0C18B` / `#241D18` | Занятия общины, наставник, пища/камень/дерево; сбор и изготовление орудий | Устные вести, сезонные сигналы, простые силуэты камня/кости |
| `neolithic` | шалфей `#BED58A` / `#1C241B` | Хозяйства, земледелие/пастушество/гончарство; посев, урожай, запасы | Вести поселения, урожай и погода; зерно и керамика |
| `early_metals` | медь `#F5B487` / `#251F1C` | Мастерские, перевозки, сырьё → производство; качество | Вести рынка и поставок; металл и глина |
| `classical` | слоновая кость `#F1D8A4` / `#252329` | Город, ремесло, писцы, общественные заказы, рынок | Глашатай/объявления; архитектурные формы и таблички |
| `medieval` | золото `#E7CF83` / `#24231E` | Цехи, ученичество, ярмарка, долгие заказы | Вести ярмарки/города; дерево, ткань, знаки мастерских |
| `early_modern` | морская бирюза `#8EDCD1` / `#17282B` | Печать, навигация, лицензии, торговые маршруты и риск доставки | Печатные вести, портовые сообщения; карты, бумага |
| `industrial` | янтарь `#FFC477` / `#24242B` | Фабрики, смены, станки, обслуживание, производство | Газеты, объявления о фабриках; металл, приборы |
| `modern_early` | кремовый `#F5DEAC` / `#23252A` | Электрификация, радио, пресса, массовые услуги | Газета/радио, редакционные полосы |
| `digital_dawn` | мятный `#92E3B2` / `#17231F` | ПК и лицензии, сети, продавцы/механики, цифровые продукты | Печатные/сетевые вести; ретро-компьютерные мотивы без пиксельного текста |
| `modern` | бирюза `#5EEAD4` / `#101722` | Полный рынок C, продукты, IT и не-IT, AI | Цифровая лента, карточки компаний |
| `near_future` | голубой `#8DDCF9` / `#14212E` | Роботы, вычисления, энергия, услуги, логистика, автоматизация | Сетевые сводки, статусы систем; чистые технические формы |
| `far_future` | сиреневый `#C8B7FF` / `#191A31` | Колония, снабжение, среда обитания, синтез, автономные системы | Сводки колонии/систем; орбитальные мотивы, speculative fiction |

Для каждого пакета: собственные изображения инструментов/ресурсов, заголовок эпохи, иконки профессий, локализованные каналы вестей, capability map, экран уникального цикла, все состояния рынка труда. Минимум из GDD §24 (пять профессий для digital_dawn/near_future/far_future) относится к игровому контенту; UI должен показать весь валидный каталог без хардкода. Смена темы не меняет правила игры, не оставляет устаревших изображений, фильтров и виджетов другой жизни. Реальные исторические сведения маркировать и проверять по источникам контента; будущие эпохи маркировать как вымышленные.

### Специализированные виджеты эпох

| ID | Система / потребитель | Представление |
|---|---|---|
| E-S01 | stone_age | Сбор: ожидаемый результат и условия; ремесло: входы, орудие, время, выход; обмен ресурсами |
| E-S02 | neolithic | Грядки/стадо/гончарство: стадия, сезон, следующая операция, запасы |
| E-S03 | early_metals | Цепочка руда → металл → изделие, качество, мастерская и транспорт |
| E-S04 | classical | Заказы города/мастерской, ученичество, материалы и оплата |
| E-S05 | medieval | Цех, ранг, мастер, долгий заказ, ярмарка, обязательства |
| E-S06 | early_modern | Печатные тиражи, торговая поставка, маршрут карточками, риск |
| E-S07 | industrial | Смена и норма, станок, обслуживание, выход партии |
| E-S08 | modern_early | Электрификация/радио/издательство, редакционный или технический заказ |
| E-S09 | digital_dawn | Ранние ПК/сети, распространение ПО, торговля/ремонт |
| E-S10 | modern | Переиспользовать B/C без сокращения содержимого |
| E-S11 | near_future | Автоматизация, ресурсные бюджеты энергии/вычислений, логистика |
| E-S12 | far_future | Запасы колонии, снабжение, автономные системы, циклы ресурсов |

UI отображает только фактически поддержанные механики соответствующего пакета. Если Gameplay не предоставляет прогноз урожая/износа, не изобретать его на UI. При необходимости контента — зависимость от основной задачи пакета, а не дополнительная симуляция в Presentation.

## 10. Состояния, ошибки и транзакции

| Состояние | Поведение |
|---|---|
| Initial / loading | Скелет или короткий статус; не показывать чужую жизнь |
| Ready | Данные одного revision, актуальные действия |
| Empty | Причина и CTA: сменить фильтр, найти работу, начать проект |
| Locked | Объяснение требований и доступный маршрут решения; не скрывать обучаемую цель |
| Unavailable capability | Скрыть раздел из меню; объяснить при старом deep link |
| Busy | Заблокировать повтор конфликтующей команды; не блокировать весь UI без нужды |
| Success | Применённый результат, delta, дата, изменение доступности |
| Rejected / stale | Обновить snapshot, показать причину и новый preview; не повторять покупку автоматически |
| Save failure | Явно показать, что запись не подтверждена; retry/recovery по контракту сохранений, не объявлять успех записи |
| Missing package | Диагностика; сохранить исходный слот, предложить доступный путь назад |
| External unavailable | Реклама/покупка недоступна; базовая игра остаётся доступна |

Действие: Query → preview → input validation → Application command с requestId → busy → result → обновить все затронутые проекции с одним revision → feedback. UI-валидация — подсказка, не авторитет. Отмена диалога не меняет время и ресурсы. Подтверждать необратимое удаление/сброс сейва, замену оборудования с потерей, создание крупного обязательства, увольнение/несовместимую смену, завершение главы, реальную покупку; повторяемую работу, еду, отдых без лишних диалогов. Большие расходы показывать в preview; порог подтверждения, если нужен, согласовать с GDD. Для смены работы: старый договор, новый договор, последствия и явная кнопка «Подтвердить смену»; не маскировать увольнение текстом «Продолжить». Не обрабатывать подтверждение дважды из Enter и tap.

## 11. Архитектура реализации Unity

Сохраняем согласованное дерево. Использовать UI Toolkit, RD.DependencyInjection только в composition root; проверить реальные API в установленной версии Unity и UnityTemplates до реализации. Предлагаемое внутреннее размещение (без новых верхних слоёв, каталоги создавать по мере надобности):

```text
Assets/_Project/
  Presentation/
    UI/                 # shell, panel lifecycle, composition views
    Screens/
      Menu/ Classic/ Career/ Learning/ Finance/ Life/
      Projects/ Business/ World/ Eras/ Chronicle/
    Widgets/            # presenter/controller reusable компонентов
    ViewModels/         # projection DTO adapters, UI state
    Navigation/         # route registry, stack, capabilities, focus
    Audio/
  UI/
    Layouts/            # UXML экранов, shell
    Components/         # UXML reusable компонентов
    Styles/             # общие USS, layout, состояния
    Themes/             # classic/modern; epoch assets в D
    PanelSettings/      # после выбора конфигурации панели
  Art/
    UI/Icons/  UI/Illustrations/  UI/Fonts/
  Content/
    Localization/       # EN/UK/RU UI + content
    Eras/<eraId>/       # ссылки на тематические ресурсы с D
  Application/
    Queries/ Commands/ Sessions/ Ports/
  Infrastructure/
    Localization/ Persistence/ Platform/
  Bootstrap/
  Tests/
    EditMode/Presentation/
    PlayMode/Presentation/
Docs/
  Career_XP_GDD.md
  Tasks.md
  Career_XP_UI_Specification.md
  Tasks.md
```

Presentation зависит от Application. UI не получает mutable Gameplay state, не пишет SaveData напрямую, не обращается к SDK, не вычисляет зарплату, random era, XP, доступность и баланс. ViewModel хранит отображаемые значения, стабильные ID, UI-фильтры, busy/selection и текущий revision. Query DTO не содержит VisualElement, Sprite или локализованного route ID. Сервисы форматирования отображают валюту, единицы, даты, период оплаты. Темы применяются через классы USS и ссылки на ресурсы (точный механизм токенов выбрать после проверки версии Unity); семантический стиль не зависит от имени профессии.

Предлагаемый lifecycle: Attach → subscribe/read initial snapshot → Bind → OnSnapshot → Unbind/Detach → dispose callbacks/async work. При закрытии экрана поздний ответ с чужим sessionId/revision игнорируется; успешный доменный commit при этом не отменяется. Переходы между экранами не создают повторных подписок. При смене языка — rebind локализованных полей, при смене темы — reapply styles, при resize — layout classes, а не новый сейв. Виртуализированный список обязан reset каждой строки (текст, иконка, кнопка, классы, обработчики, tooltip). Навигация и фокус управляются на уровне shell; modal traps focus, после закрытия восстанавливает его.

Не вводить универсальный UI-фреймворк, ECS, глобальный EventBus, сетевой сервер или вторую систему локализации ради проекта. Проверить reusable модули CSV, Localization, Save/Load, Tutorial, Tween, Input, Pause. Не копировать пакеты в Assets. Не создавать Screen GameObject на каждую вкладку, если существующий UI Toolkit shell решает задачу. Сначала вертикальный срез на фактических Application API. Для макетов допустимы фикстуры только в development/тестовой среде; релиз не содержит fake wallet, fake job, fake reward. UI-команды в backlog не заменяют соответствующие игровые задачи.

## 12. Локализация, доступность и медиа

- Все строки (включая tooltip, ошибки, кнопки, placeholder, настройки, названия вкладок и эпох) через существующую локализацию EN/UK/RU. UK — украинский; фактический код локали согласовать с модулем (`uk` в стандартном языковом коде). Не склеивать фразы из фрагментов; plural и шаблоны параметров через форматтеры. Длинные числа, большие суммы и отрицательные изменения не обрезать. Для сортировки использовать исходные числовые значения и единицы, а не форматированный текст.
- Важный текст должен иметь контраст не менее 4.5:1 как проектная цель, крупный текст/границы важных элементов — 3:1. Проверять каждую тему и состояние. Цвет всегда дублируется знаком/словом/иконкой. Масштаб 100/125/150% как стартовая матрица; поддержка экранных дикторов зависит от Unity/платформы и требует отдельного технического исследования, не обещать до проверки.
- Полный клавиатурный путь без мыши; Tab order по смыслу, видимый focus, нет ловушки вне открытого modal. Hover-подсказка также открывается tap/focus. Не требовать drag-only, удержание или жест без альтернативы. Отключаемые звук/вибрация/движение; не использовать мигание для вознаграждения.
- Иконки собственной разработки или с разрешённой лицензией; реестр `assetId`, источник, лицензия, автор, разрешённые платформы. Для предметов —единый формат, прозрачный фон и читаемый силуэт. Placeholder нейтрален. Не использовать реальные логотипы ОС, компаний и брендов как обязательный арт без проверки прав. Текст не запекать в изображения. Атласы/сжатие выбирать по профилированию, не грузить иллюстрации всех эпох сразу.

## 13. Монетизация и платформенная оболочка

Classic полностью проходим без рекламы; interstitial в A отключён. Интеграция реальных SDK следует основному backlog, не UI-прототипу. Rewarded только по явному действию с указанной наградой, лимит из Application (GDD стартовый ориентир 3/день), cancel/back без потери прогресса. Pending/timeout/error не выдаёт награду; поздний подтверждённый callback обрабатывается идемпотентно. UI не делает повторных запросов ради награды. Реальная цена покупки только из платформенного адаптера. Owned скрывает покупку/показывает приобретённое, restore там, где поддерживается. Windows Premium без рекламных SDK, Web — только доступные механизмы портала. Не обещать наличие покупки/рекламы на всех площадках. Раздел поддержки отделён от игровых магазинов. Не продавать переброс эпохи, энергию и случайные награды; не блокировать бесплатные профессии.

## 14. QA, производительность и критерии готовности

Матрица логических размеров: 320×568, 360×640, 390×844, 430×932, 768×1024, 1024×768, 1280×720, 1920×1080; проверить узкий Web, resize туда-обратно, Android safe area/клавиатуру и wide Windows. Проверить EN/UK/RU и 150% текста на 320 и wide, критические экраны во всех темах. Конкретные устройства и браузеры выбрать в A00/A01; минимум реальное Android-устройство, Web-сборка, Windows-сборка, не только Game View.

Стартовые цели, не измеренные гарантии: UI target 60 fps на типовом устройстве, устойчивые ≥30 fps на согласованном слабом; отклик локальной команды без длительного busy, первая реакция на ввод в пределах ~100 мс при штатной нагрузке; измерять отдельно время симуляции/сохранения. Для списков 500+ тестовых записей не создавать 500 активных карточек; после 50 переходов между вкладками не растёт число подписок/живых view; профилировать CPU, allocations, память, импорт арта. Не менять игровую логику ради красивых цифр. Бюджеты уточнить после измерений на целевом железе.

Обязательные сквозные проверки:

1. A: меню → профиль → работа → учёба → еда/сон → ПК → ПО → банк → турнир → жильё/транспорт → бизнес/корпорация → reload; все 6 вкладок; отказ при недостатке средств; бесплатное восстановление при нуле; двойной tap; сейв после действия.
2. B: вакансии → интервью → найм → рабочие блоки → месячная выплата; фриланс → дедлайн/сдача; продукт → релиз/продажи; событие → результат; студия; рекламный отказ не ломает игру.
3. C: рынок всех профессий по умолчанию, найм в не-IT, обучение параллельно работе, конфликт двух основных договоров, отмена/подтверждение смены, история и возврат к старой профессии; два слота без утечки фильтров.
4. D1: fresh default true → случайный старт без выбора → карточка прибытия → работа в stone_age/modern; выключить галку → выбор эпохи → сохранить → перезапустить → Continue неизменен → reset true; 0/1 эпоха, отсутствующий пакет, фиксированные режимы, double-click.
5. D2–D4: для каждого пакета theme/capabilities, доступные профессии и смена работы, уникальный цикл, локальные ресурсы, новости и ссылки, случайный/ручной старт, no-anachronism, миграции. D5: переход/отмена/повтор главы, отсутствие пакета, архив.
6. Во всех этапах: keyboard/touch, safe area, текст, ошибки, переключение языка, отсутствие двойной выплаты, отсутствие устаревших проекций и ошибок Unity Console.

UI gate считается закрытым при работающих экранах с реальными данными, успешных EditMode/PlayMode и smoke проверках сборок, отсутствии P0/P1 UI-дефектов, локализации, лицензиях ассетов и отчёте о проверенных размерах. Скриншот сам по себе не означает готовность. Статус задач `[x]` только после реализации и проверки. Не начинать B до A4, D до C6; UI backlog не позволяет обходить основной gate.

## 15. Арт-план и выдача задач

A: 6 иконок вкладок, 10 карьерных рангов (можно общие ранговые значки), комплектующие/ПО, образование/курсы, еда/отдых, 10 жилья, 10 транспорта, 9 бизнесов, турнир, репутация, UI состояния. Список фактических ассетов строится из каталогов A; общие изображения допустимы, если не мешают различить предметы. B: вакансии/проекты/перки/рынок/события/компания. C: пиктограммы всех выпущенных профессий и уникальные представления. D: по одному theme pack на эпоху и asset manifest; modern переиспользовать; не закупать арт 12 эпох до пилота.

Для Codex: брать один UI-ID, прочитать GDD и связанную основную задачу, проверить реальные API/папки, согласовать недостающий контракт, реализовать минимальную рабочую страницу с локализацией, тестами и состояниями. Отчёт: ID, изменённые файлы, проверенные состояния, команды/результаты тестов, скриншоты целевых layout, оставшиеся блокеры. Не закрывать основную задачу автоматически по готовому UI. Если зависимость ещё отсутствует, ограничить работу mock-прототипом и оставить integration task открытой.

## 16. Открытые решения и ограничения

- UI Toolkit задан GDD; конкретная версия Unity, возможности USS/доступности и существующие пакеты требуют аудита. Не менять движок UI без согласования.
- Точное расположение вкладок оригинала неизвестно. Используется реконструкция GDD; A00 может изменить назначение после фиксации поведения.
- Палитры, размеры, маршруты, компоненты, меню B/C и дополнительные UI-настройки предложены здесь, а не ранее утверждены пользователем. Wireframes не являются готовым дизайном.
- Исторические темы — концептуальные; конкретные эпохи и контент требуют исторической проверки. Не обещать идентичность исторических профессий по всему миру.
- Данный документ не меняет исходные 514 задач, их ID, архитектурные границы, правила найма и random era. Точные метрики производительности и оценки времени разработки требуют реального прототипа.
