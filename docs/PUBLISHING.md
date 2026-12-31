# Publishing a GitHub release

The following procedure was used for the 0.4.1 release. The current source builds version 0.4.3. The 0.4.1 release remains the published download until a new release is explicitly published. For a future release, use the matching new version in the tag and ZIP filename.

1. Upload the contents of the project root to a new repository, if publishing for the first time.
2. Run `.\package.ps1`.
3. Create a GitHub Release with the tag `v0.4.1`.
4. Attach `dist/Pravka-0.4.1-win-x64.zip` and `dist/SHA256SUMS.txt`.

Do not commit `.build`, `dist`, `settings.txt`, `exceptions.txt`, `excluded-apps.txt` or generated `data/dictionary.bin`: they are already excluded by `.gitignore`.

Repository description:

> Free, offline autocorrect and automatic Russian/English keyboard layout switching for Windows.

Topics: `windows`, `csharp`, `winforms`, `autocorrect`, `keyboard-layout`, `russian`.

The code is licensed under MIT. The dictionaries are distributed separately under CC BY-SA 4.0; retain `THIRD_PARTY_NOTICES.md` and the license in the `data` directory.
