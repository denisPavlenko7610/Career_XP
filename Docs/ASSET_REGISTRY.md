# Asset Registry

Every third-party asset in the project is listed here with its origin and license before it is committed. Own assets are
listed too. Backlog task: A00.05.

## Rules

- All texts, names, icons and illustrations are created from scratch or taken from sources below. Never include the
  reference game's APK, source, texts, art, name or layout.
- Search the project first. Download a free asset only if nothing suitable exists, and only after the license is checked
  at the authoritative source and allows commercial use.
- One row per asset or per pack. A row without a license URL and a retrieval date is incomplete.
- Keep the license text next to the files when the license requires it (for example `OFL.txt`).
- Icon packs that require attribution record each used icon: file name, author and source page.

## Registered assets

| Asset | Location | Source | License | Retrieved | Attribution |
|-------|----------|--------|---------|-----------|-------------|
| Noto Sans Regular, Medium, SemiBold, Bold (hinted static TTF; Latin, Cyrillic, Greek) | `Assets/_Project/Art/Fonts/NotoSans-*.ttf` | [notofonts/notofonts.github.io](https://github.com/notofonts/notofonts.github.io/tree/main/fonts/NotoSans/hinted/ttf), version in the repository at the retrieval date | SIL Open Font License 1.1, text in `Assets/_Project/Art/Fonts/OFL.txt` | 2026-12-16 | Copyright 2022 The Noto Project Authors. Not required in the UI; keep `OFL.txt`. |
| Kenney UI Pack 2.0 (PNG, font) | `Assets/ThirdParty/UI/kenney_ui-pack` | [kenney.nl/assets/ui-pack](https://kenney.nl/assets/ui-pack) | CC0 1.0, [legal code](https://creativecommons.org/publicdomain/zero/1.0/), text in `License.txt`; commercial use allowed per [kenney.nl/support](https://kenney.nl/support) | 2026-12-16 | Not required. Keep `License.txt`. |
| Kenney Board Game Icons 1.1 (PNG) | `Assets/ThirdParty/UI/kenney_board-game-icons` | [kenney.nl/assets/board-game-icons](https://kenney.nl/assets/board-game-icons) | CC0 1.0, [legal code](https://creativecommons.org/publicdomain/zero/1.0/), text in `License.txt` | 2026-12-16 | Registry uses `book_open.png`, `structure_house.png`, `suit_hearts.png` and `award.png`; attribution is not required. Keep `License.txt`. |
| Kenney Interface Sounds 1.0 (OGG) | `Assets/ThirdParty/Audio/SFX/kenney_interface-sounds` | [kenney.nl/assets/interface-sounds](https://kenney.nl/assets/interface-sounds) | CC0 1.0, [legal code](https://creativecommons.org/publicdomain/zero/1.0/), text in `License.txt` | 2026-12-16 | Not required. Keep `License.txt`. |
| Kenney Music Jingles (OGG) | `Assets/ThirdParty/Audio/Music/kenney_music-jingles` | [kenney.nl/assets/music-jingles](https://kenney.nl/assets/music-jingles) | CC0 1.0, [legal code](https://creativecommons.org/publicdomain/zero/1.0/), text in `License.txt` | 2026-12-16 | Not required. Keep `License.txt`. |
| Exploration Theme by Cleyton Kauffman (OGG) | `Assets/ThirdParty/Audio/Music/Exploration Theme` | [opengameart.org/content/exploration-theme](https://opengameart.org/content/exploration-theme), published 2026-02-22 | CC0 1.0, [legal code](http://creativecommons.org/publicdomain/zero/1.0/), as shown on the source page; `readme.txt` kept next to the file | 2026-12-16 | Not required; credit is appreciated by the author. Keep `readme.txt`. |
| Google Mobile Ads Unity plugin 11.7.0 (AdMob, UMP consent) | `Assets/GoogleMobileAds` | [github.com/googleads/googleads-mobile-unity](https://github.com/googleads/googleads-mobile-unity), copied from the author's Planet_IO project | Apache License 2.0, text in `Assets/GoogleMobileAds/LICENSE` | 2026-12-16 | Not required. Keep `LICENSE`. Android only; the Windows and Web builds must not include it (backlog B10.06, B10.09). |

## Fonts

- Primary UI font: Noto Sans. It covers English, Ukrainian and Russian (all letters including `ї є і ґ ё`), so no
  fallback font is needed for the three launch locales.
- Weights used: Regular (body, caption), Medium (labels), SemiBold (card titles, buttons), Bold (screen titles,
  financial values).
- Static files are used instead of the variable font because UI Toolkit font assets do not select variable axes.
- OFL allows bundling and embedding in games and commercial products. The font files must not be sold on their own, and
  a modified copy must not use a Reserved Font Name.
- Font license and contrast are re-checked in UI task `Tasks.md` (tokens, font license, contrast).

## Candidate sources, not yet used

| Source | Intended use | License status |
|--------|--------------|----------------|
| [DiceBear Lorelei](https://www.dicebear.com/styles/lorelei/) by Lisa Wischofsky | Character avatars | CC0 1.0 per the style page on 2026-12-16. Register each generated set, its seed and the library version when first used. |
| [Flaticon packs](https://www.flaticon.com/packs) | Icons | Free license requires attribution and varies per pack. Check the pack page, record each icon here and add the attribution before use. Prefer a pack that allows commercial use without attribution or draw own icons. |
