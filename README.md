# Pravka

[English](README.md) | [Русский](README.ru.md) | [Français](README.fr.md) | [Deutsch](README.de.md)

A free, offline autocorrect and Russian/English keyboard layout switcher for Windows.

![Pravka — English interface](assets/pravka-ui-en.png)

`првиет` → `привет` · `wrold` → `world` · `xnj ltkftim` → `что делаешь`

## Download

1. Open the [0.4.3 release](https://github.com/kokocuk268/Pravka/releases/tag/v0.4.3).
2. Download [Pravka-0.4.3-win-x64.zip](https://github.com/kokocuk268/Pravka/releases/download/v0.4.3/Pravka-0.4.3-win-x64.zip).
3. Extract the entire ZIP archive and run `Pravka.exe`.

Corrections happen automatically after a space or punctuation mark. No special shortcut is required.

## Keyboard shortcuts

- `Space` or `.,!?;:…)]}` — check the word you just typed.
- `Backspace` immediately after a correction, before starting the next word — restore the original text and remember it as an exception.
- `Alt+Shift`, `Ctrl+Shift` or `Win+Space` — switch keyboard layouts manually using Windows.
- Double-click the Pravka icon in the system tray to open the app.

Pravka corrects text as you type. You can pause it using the main switch or the tray icon menu.

## Features

- Corrects common Russian and English typos.
- Repairs text typed with the wrong keyboard layout and switches the Windows input language.
- Recognizes 150,000 Russian word forms to help preserve uncommon but valid words.
- Lets you undo an automatic correction with Backspace and remembers your exception.
- Works locally: no account, internet connection, persistent typing history or telemetry.
- Skips IDEs, terminals and password fields.

Pravka works with Notepad, standard browser text fields and many editors and messaging apps through Windows Accessibility. Custom text fields may not be supported. If you encounter one, please report the application in a GitHub issue.

### New in 0.4.3

This release adds:

- **Timed pause:** select 5, 15 or 30 minutes from the tray menu. Pravka shows when it will resume and automatically resumes when the time expires, even after sleep. You can resume early; a timed pause does not change saved settings or override the main switch when disabled.
- **Local exception management:** add, search and remove words that should never be corrected; exceptions saved by undo appear here too.
- **App exclusions:** choose additional apps where correction is disabled. The built-in protections for terminals, IDEs and password managers remain mandatory.
- **Faster and lighter:** an exact prefix index, compact dictionary cache and bounded in-memory memoization speed up hard typos. Background checks are event-driven. [Reproducible benchmarks](docs/PERFORMANCE.md).
- **Interface languages:** English by default, with Russian, French and German available. The language selector changes the interface only; autocorrection still supports Russian and English.

**Management dialogs (example entries):**

<img src="assets/pravka-exceptions-en.png" alt="Word exception manager" width="46%"> <img src="assets/pravka-excluded-apps-en.png" alt="Application exclusions manager" width="46%">

### In development (not in release 0.4.3)

- **Private session statistics:** view how many typos, wrong-layout words, and capitalization mistakes were corrected, plus successful undos. Open Statistics from the Home page or tray menu. The counters stay in memory, can be reset, and do not store typed text.

![Session statistics with sample counts](assets/pravka-session-statistics-en.png)

## Build and test

Building from source requires Windows x64 and the system .NET Framework 4.x. Internet access and NuGet are not required.

```powershell
.\build.ps1
.\verify-data.ps1
.\test.ps1
.\quality-test.ps1
.\integration-test.ps1
.\localization-test.ps1
.\performance-test.ps1
.\package.ps1
```

The stress test covers 6,000 typo and correct-word cases. See [Testing](docs/TESTING.md) for details.

## License

The code is licensed under [MIT](LICENSE). Dictionary data is licensed under CC BY-SA 4.0; see [Third-party notices](THIRD_PARTY_NOTICES.md) for attribution and dataset preparation details.
