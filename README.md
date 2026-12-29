# unity6-playerprefs-inspector-lite

Single-file, zero-dependency, read-only **Unity 6 / 2022.3+ Editor utility** for inspecting:
- **PlayerPrefs** keys in the Windows Editor Registry (with automatic `_h<hash>` suffix stripping and proper IEEE-754 float decoding)
- **`Application.persistentDataPath`** save files (relative paths, file sizes, local modified timestamps, 1-click Reveal)
- Search filtering + 1-click **Copy Markdown Summary**

Verified compiling and passing self-test in **Unity `6000.4.8f1`** with **`0` errors and `0` warnings**.

## Installation
Drop `PlayerPrefsQuickViewer.cs` into any `Editor/` folder inside your Unity project, then open:
`Tools -> Meruto Labs -> PlayerPrefs & Save Quick Viewer (Free)`

## Need Inline Editing, JSON/XML Pretty-Print & Save Diffs?
Check out **[Save & Data Inspector Pro](https://mertskz.gumroad.com/l/qljml/WINTER40)** (`40% OFF` with code **`WINTER40`** = **$8.40** through January 5, 2027) — full C# source, zero dependencies, inline PlayerPrefs/JSON editing, encrypted save snapshots, and backup/restore.

All 10 free browser dev tools & Unity 6 utilities: https://meruto-labs.github.io/

## License
MIT License — Meruto Labs.
