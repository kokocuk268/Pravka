# Performance and privacy

This development build keeps the same correction rules and confidence thresholds. It changes how candidate words are located, how dictionary data is loaded, and when background checks run.

## Reproducible comparison

The comparison used a Windows 11 x64 laptop at 250% display scale, with the original source at commit [ad54a6c](https://github.com/kokocuk268/Pravka/commit/ad54a6cacbd812e75588b22c7ab8cd2fe8b4592e) and the optimized development source, built using the same system .NET Framework C# compiler. All queries are synthetic or taken from the distributed word lists. No real keystrokes or user text are used.

One paired run (wall-clock timings vary with system load):

| Metric | Baseline | Optimized |
| --- | ---: | ---: |
| 6,064 mixed correction queries, first pass | 7,470.69 ms | 675.03 ms |
| Per-query p95, first pass | 2.3910 ms | 0.2188 ms |
| Per-query p99, first pass | 3.0876 ms | 0.2668 ms |
| Repeated 2,400-query synthetic workload | 3,353.41 ms | 17.45 ms |
| Engine construction | 99.77 ms | 82.30 ms |
| Managed memory retained after construction | 22.66 MiB | 16.09 MiB |
| Process private memory after construction | 48.47 MiB | 36.47 MiB |

The mixed-corpus decision digest was identical before and after (including output, correction kind and suggestion):
`2f4332d7d02411164719d85362d68c3e39a4c50cea6d85528572ff46437843a9`.

A second optimized run measured 644.37 ms for the 6,064 mixed queries, with exactly the same digest. Removing the generated cache from the isolated checkout produced the same digest again, with engine construction at 122.71 ms versus 85.17 ms using the binary cache.

The repeat-only results are intentionally a cache-heavy stress scenario, not a claim about every real-world typing session. These timings measure the engine, not cross-process Windows Accessibility or actual keyboard-to-text end-to-end latency.

From the optimized source checkout:

```powershell
.\build.ps1
.\performance-test.ps1
```

The benchmark prints construction time, memory, first and repeated passes, percentiles and a digest. Use a clean checkout without local exceptions. To compare the original commit, copy just `performance-test.ps1` and `tools/PerformanceBench.cs` to an isolated checkout of that revision, build and run the same script. The SHA-256 decision digests must match on the same word lists and corpus.

## Background activity

A separate instrumented comparison disabled the keyboard, mouse and WinEvent hooks in both builds, leaving the actual background timers and focus checks running with no input interception. After 3 seconds of warm-up, a 15-second observation found:

| Metric | Baseline | Optimized |
| --- | ---: | ---: |
| Full target probes started | 119 | 1 |
| Process CPU time during the window | 843.75 ms | 0.00 ms (below timer resolution) |
| Private memory at end of observation | 74.09 MiB | 60.73 MiB |

A repeat on the optimized source recorded one probe and 15.63 ms of CPU time over 15.02 seconds. This is a controlled idle observation, not a guarantee of zero CPU consumption. Actual results vary as windows and focus change. The optimized controller refreshes on Windows events, with a cheap 2-second native watchdog and 12-second background refresh when idle. Eligibility, password status, read-only status and app exclusions are checked again before processing a complete word.

```powershell
.\idle-benchmark.ps1
# Optionally compare an isolated original source checkout:
.\idle-benchmark.ps1 -Checkout C:\path\to\baseline
```

This source-only harness never installs input hooks or modifies the user's running application.

## Implementation and privacy

- The exact, compact prefix trie shares the bounded edit-distance work across candidate words. It preserves the original distance check, scoring and tie-breaking rules. Exact frequency lookup reuses the trie rather than retaining a second dictionary.
- The generated binary dictionary cache (`data/dictionary.bin`) is derived from the canonical text files and validated against a version, source fingerprints and payload checksum before use. Missing, stale, malformed or corrupted caches fall back to the text dictionaries. The source files and their licenses remain unchanged.
- The in-memory fuzzy memoization is bounded to 256 result entries, keyed by an ephemeral random-key digest rather than raw words. It is not written to disk or sent over the network. Explicit word exceptions and app exclusions are saved locally; no typing log or app-activity log is retained.
- The current-word buffer is a cleared fixed-size character array; the native keyboard decoder reuses its temporary state rather than allocating new buffers per letter.
- Real keyboard integration tests verify correction, layout switching, password/read-only safety, custom app exclusions and paused/resumed input. When an accessibility provider is not ready, the app fails closed rather than changing an uncertain target.
