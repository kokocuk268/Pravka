# Publishing a GitHub release

The current release is 0.4.3; the development source builds 0.4.4. For each new release, use the matching version in the tag and ZIP filename.

1. Upload the contents of the project root to a new repository, if publishing for the first time.
2. Run `.\package.ps1`.
3. Create a GitHub Release with the tag matching the version (for example `v0.4.4`).
4. Attach the matching `dist/Pravka-<version>-win-x64.zip` and `dist/SHA256SUMS.txt`.

Do not commit `.build`, `dist`, `settings.txt`, `exceptions.txt`, `excluded-apps.txt` or generated `data/dictionary.bin`: they are already excluded by `.gitignore`.

Repository description:

> Free, offline autocorrect and automatic Russian/English keyboard layout switching for Windows.

Topics: `windows`, `csharp`, `winforms`, `autocorrect`, `keyboard-layout`, `russian`.

The code is licensed under MIT. The dictionaries are distributed separately under CC BY-SA 4.0; retain `THIRD_PARTY_NOTICES.md` and the license in the `data` directory.
