# Testing

Release 0.4.3 was tested on Windows 11 x64 at 250% display scaling.

## Automated tests

```powershell
.\build.ps1
.\verify-data.ps1
.\test.ps1
.\quality-test.ps1
.\integration-test.ps1
.\localization-test.ps1
```

Release 0.4.1 test results:

- `verify-data.ps1`: 6/6 data files match the SHA-256 hashes for the corresponding repository version. The `data/*.txt` files are stored and checked out with LF line endings so exact-byte verification does not depend on `core.autocrlf`.
- `test.ps1`: 87/87 engine and input-state checks.
- `quality-test.ps1`: 17/17 assertions, with 6,000 generated Russian/English cases.
- `integration-test.ps1`: 15/15 end-to-end checks covering focus, the real keyboard hook, text replacement, HKL switching, `Ctrl+A` and the general UI Automation path for browser text fields.

Release 0.4.3 contains additional self-tests for starting, cancelling, extending and expiring a timed pause, resuming after sleep, and preserving the manually disabled state. To test manually, open the tray menu, select a 5-minute pause, type a misspelled word (it should remain unchanged), resume early, and check the next complete word. Repeat the check after the pause expires automatically.

The stress test uses 1,000 common Russian words and 500 English words. For each word it checks letter transposition, omission, duplication and preservation of the correct word. There should be no incorrect automatic replacements in this sample.

## Development build 0.4.2

Verified on Windows 11 x64 at 250% display scaling: 6/6 data hashes, 107/107 unit checks, 17/17 quality assertions (6,000 cases; no incorrect automatic replacements), 18/18 keyboard integration checks, and 21/21 localization checks. The release packaging script also completed successfully.

## Release 0.4.3

Verified on Windows 11 x64 at 250% display scaling: 6/6 data hashes, 141/141 unit checks, 17/17 quality assertions (6,000 cases; zero incorrect automatic replacements), 26/26 real keyboard integration checks, and 71/71 localization and dialog checks. The integration harness runs in its own test-only window under an isolated process name ignored by an already-running installed Pravka, without changing its settings. Multiple full runs passed; a run interrupted by loss of foreground was aborted safely and repeated.

The optimized engine is checked against the baseline using an identical 6,064-query corpus (decision digest includes text, correction kind and suggestion). See [Performance](PERFORMANCE.md) for measured results, reproducible benchmarks, and limitations. The test suite also covers compact binary cache fallback, immutable default app exclusions, editable custom exclusions, word exception management and UI geometry in all four languages.

## Development build 0.4.4

Session statistics tests cover category totals, successful undos, counter reset, ignored decisions, four languages, modal geometry and real keyboard input. The integration harness stores its test exceptions in a temporary file, not in the app’s user exception list. Verified on Windows 11 x64: 147/147 unit checks, 17/17 quality assertions (6,000 sample cases), 90/90 localization and dialog checks, 30/30 real keyboard integration checks, and 6/6 data hashes. A run interrupted by loss of foreground aborted safely; the subsequent complete run passed.

To render a preview with synthetic statistics (no hooks and no user data): `Pravka.exe --render-ui statistics.png statistics en`.

## Test examples

| Typed | Result |
| --- | --- |
| `ghbdtn ` | `привет ` + Russian layout |
| `xnj ltkftim ` | `что делаешь ` |
| `руддщ ` | `hello ` + English layout |
| `првиет ` | `привет ` |
| `малако ` | `молоко ` |
| `wrold ` | `world ` |
| Backspace after a correction | original word + saved exception |

The automated integration harness exercises actual Windows keyboard hooks, standard text fields and the generic UI Automation / SendInput path. Before publishing a release, also exercise real Notepad and supported browser/editor use manually. The localization test covers English defaults, four-language catalog completeness, persistence, invalid-language fallback, and live interface switching. All three interface pages are rendered in each of the four languages to check clipping and overlap at high DPI.
