# Changelog

## Unreleased

- Private in-memory session statistics show successful typo, keyboard-layout and capitalization corrections, plus undos. Open from the Home page or tray menu; reset the counts at any time.

## 0.4.3 — faster engine, multilingual interface and custom safeguards

- Timed pauses of 5, 15 or 30 minutes from the system tray, with automatic resumption and early cancellation.
- When corrections are disabled, the app no longer accumulates partially typed words; after a timed pause, it skips the current fragment to avoid correcting it only partially.
- Dictionary and checksum files now use LF line endings, so a fresh clone on Windows can be verified independently of `core.autocrlf`. The dictionary contents are unchanged.
- Manage saved exceptions from the tray menu: view and remove individual words with reliable persistence.
- English is now the default interface language, with a live English/Russian/French/German language selector. The README is available in all four languages. The autocorrection engine still supports Russian and English.

- Exact prefix-indexed candidate search with deterministic ranking, smaller retained dictionaries, a validated binary cache, and bounded process-local memoization.
- Event-first focus checks and idle watchdog replace constant high-frequency UI Automation polling; temporary pauses and password/read-only protections remain.
- Add and search explicit word exceptions; configure app exclusions without disabling built-in protections.
- Added reproducible comparative performance benchmarks and regression tests for dictionary corruption, exclusion persistence, four-language management dialogs, and real keyboard input.

## 0.4.1 — wider interface and safer dictionary

- The window is wider, so the “Autocorrection on the fly” heading is no longer clipped.
- Added recognition of 150,000 Russian word forms and a list of modern technical terms.
- Moved 223 verified common typos into the open `data/corrections.txt` file.
- Ambiguous alternatives are displayed as suggestions; automatic replacement requires high confidence.
- Added a reproducible stress test with 6,000 correct-word and generated-typo cases.
- The end-to-end test now checks the general replacement path through UI Automation and SendInput separately.
- `Ctrl+A` followed by Backspace no longer adds the previous correction to user exceptions.

## 0.4.0 — working automatic layout switching and a new interface

- Fixed the first word after `Alt+Shift`, `Ctrl+Shift`, `Win+Space` and focus changes.
- After `ghbdtn → привет`, the app actually switches the active field to the Russian layout; the reverse direction switches it to English.
- Backspace after a correction restores the original text and previous layout.
- Added an end-to-end test for the real keyboard hook, text replacement in an input field and HKL switching.
- New compact light interface with functional Home, Settings and About Pravka pages.

## 0.3.1 — correcting phrases typed with the wrong keyboard layout

- Pravka no longer switches the Windows keyboard layout after the first corrected word.
- Phrases are corrected sequentially: `xnj ltkftim` → `что делаешь`.
- The input field is checked again when a space is typed, and the background check no longer erases the word being entered.

## 0.3.0 — smarter corrections and a better 4K experience

- Proper DPI scaling: cards, text and buttons no longer overlap.
- General search for one or two errors using the frequency dictionary.
- Letter transpositions, adjacent-key typos and duplicated capital letters.
- Layout correction verified using real typing: `ghbdtn` → `привет`.
- Backspace saves user exceptions across app restarts.
- Fixed typing after `Ctrl+A` and Backspace.

## 0.2.0 — corrections in any standard editable field

- Access to editable fields through Windows Accessibility.
- Replacement through the safe RichEdit API or tagged synthetic input.
- Checks triggered by spaces and punctuation.
- New compact interface and custom executable/system-tray icon.
- Fixed the correction `дила` → `дела`.

## 0.1.1 — preparing the public preview

- Typo detection in words of four or more letters, taking adjacent keys into account.
- Regression examples `деоа → дела` and `слвоо → слово`, without hardcoded rules for these pairs.
- Single-operation text replacement through RichEdit instead of rapidly simulating individual keystrokes.
- Undo the last replacement with Backspace.
- 34 engine tests, plus build, test and packaging scripts.
- Documentation of actual compatibility, code licensing and data attribution.
