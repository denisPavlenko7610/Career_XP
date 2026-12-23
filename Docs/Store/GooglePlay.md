# Google Play Console: values to enter

`[...]` marks a value only the owner can provide. Verify the draft answers against the release build before submitting.

## Create app

| Field | Value |
| --- | --- |
| App name | Career XP: Programmer Simulator |
| Package name | com.rd.careerxp (permanent after the first upload) |
| Default language | English (United States) |
| App or game | Game |
| Free or paid | Free |
| Category | Simulation |
| Contact email | denispavlenko7610new@gmail.com |
| Developer name | Denis Pavlenko |
| Website | https://denispavlenko7610.github.io/ (app-ads.txt already lists the AdMob publisher) |
| Privacy policy URL | https://docs.google.com/document/d/1uuxRiV3zyIt2yEM5WYhugGRe40dTN9BinOrxWyxolWw/mobilebasic |

## Store listing

App name limit 30, short description 80, full description 4000 characters. `Career XP: Programmer Simulator` is 31
characters, so use `Career XP: Programmer Sim` (25) as the listing name.

### en-US

Short: Work, learn, upgrade your PC and grow from beginner to top programmer.

```
Start with an old computer and build a career in IT.

Take gigs, earn money and experience, buy software and courses, upgrade your PC and unlock better paid work. Keep an eye on food and energy, save in the bank, invest in property and businesses.

- Career ranks and freelance gigs
- Education and courses
- PC and software upgrades
- Bank, property, cars and businesses
- Tournaments
- No waiting on real-time timers, no energy paywalls
- English, Ukrainian and Russian
```

### uk

Short: Працюй, вчися, покращуй ПК і пройди шлях від новачка до топ-програміста.

```
Почни зі старого комп'ютера й побудуй кар'єру в IT.

Бери підробітки, заробляй гроші та досвід, купуй програми й курси, покращуй ПК і відкривай прибутковішу роботу. Стеж за ситістю та енергією, відкладай у банку, інвестуй у майно та бізнес.

- Кар'єрні ранги та підробітки
- Освіта й курси
- Апгрейди ПК і програм
- Банк, нерухомість, машини та бізнес
- Турніри
- Без очікування в реальному часі та платної енергії
- Українська, англійська та російська мови
```

### ru

Short: Работай, учись, улучшай ПК и пройди путь от новичка до топ-программиста.

```
Начни со старого компьютера и построй карьеру в IT.

Бери подработки, зарабатывай деньги и опыт, покупай программы и курсы, улучшай ПК и открывай более доходную работу. Следи за сытостью и энергией, копи в банке, инвестируй в имущество и бизнес.

- Карьерные ранги и подработки
- Образование и курсы
- Апгрейды ПК и программ
- Банк, жильё, машины и бизнес
- Турниры
- Без ожидания в реальном времени и платной энергии
- Русский, украинский и английский языки
```

## Graphics

| Asset | Requirement | State |
| --- | --- | --- |
| App icon | 512x512 PNG | `Graphics/icon-512.png` |
| Feature graphic | 1024x500 PNG/JPG | `Graphics/feature-1024x500.png` |
| Phone screenshots | 2-8, side ratio at most 2:1 | `Graphics/en-US`, `Graphics/ru-RU`, `Graphics/uk`: 7 each, 1080x1920 |

## App content

| Section | Draft answer |
| --- | --- |
| Ads | Yes (the AdMob SDK is included) |
| App access | All functionality available without restrictions |
| Target audience | 13-15, 16-17, 18+; not designed for children |
| Content rating | No violence, sex, drugs or user interaction. Check the questionnaire's gambling questions against tournaments |
| News / Health / Financial features / Government app | No |
| Advertising ID | Yes, for advertising |

## Data safety

Source of truth: Google's current "data disclosure" page for the Google Mobile Ads SDK.

| Data type | Collected | Shared | Purpose |
| --- | --- | --- | --- |
| Device or other IDs | Yes | Yes | Advertising, analytics, fraud prevention |
| Approximate location (from IP) | Yes | Yes | Advertising, analytics, fraud prevention |
| App interactions | Yes | Yes | Advertising, analytics |
| Crash logs and diagnostics | Yes | Yes | Analytics, performance |

Encrypted in transit: yes. The game has no accounts and keeps saves only on the device.

## Before the first upload

1. The upload keystore is `Keystore/user.keystore`, alias `key` (not in Git). Back it up outside the repository.
2. Unity menu `Career XP/Android/Set signing password`.
3. The icon is set in Player Settings; the release build skips the `UiProbe` test scene.
4. AdMob app, rewarded unit and the European consent message `Career XP GDPR` (en, ru, uk) are created and published;
   the real ids are in the project. Remaining: link the Play listing in AdMob after release, and
   verify rewarded ads and consent on a device.
5. Unity menu `Career XP/Android/Build release AAB`; the file lands in `Builds/Android`.
6. Upload to Internal testing, then Closed testing. New personal developer accounts need at least 12 testers for
   14 days in a row before production access.
