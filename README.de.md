# Pravka

[English](README.md) | [Русский](README.ru.md) | [Français](README.fr.md) | [Deutsch](README.de.md)

Eine kostenlose, offline arbeitende Autokorrektur und Umschaltung zwischen russischem und englischem Tastaturlayout für Windows.

![Pravka — deutsche Oberfläche](assets/pravka-ui-de.png)

`првиет` → `привет` · `wrold` → `world` · `xnj ltkftim` → `что делаешь`

## Download

1. Öffnen Sie die [Version 0.4.3](https://github.com/kokocuk268/Pravka/releases/tag/v0.4.3).
2. Laden Sie [Pravka-0.4.3-win-x64.zip](https://github.com/kokocuk268/Pravka/releases/download/v0.4.3/Pravka-0.4.3-win-x64.zip) herunter.
3. Entpacken Sie das gesamte ZIP-Archiv und starten Sie `Pravka.exe`.

Korrekturen erfolgen automatisch nach einem Leerzeichen oder Satzzeichen. Es ist keine besondere Tastenkombination erforderlich.

## Tastenkürzel

- `Leertaste` oder `.,!?;:…)]}` — das zuletzt eingegebene Wort prüfen.
- `Rücktaste (Backspace)` unmittelbar nach einer Korrektur, bevor Sie das nächste Wort eingeben — den ursprünglichen Text wiederherstellen und als Ausnahme speichern.
- `Alt+Shift`, `Ctrl+Shift` oder `Win+Space` — das Tastaturlayout manuell in Windows wechseln.
- Doppelklicken Sie auf das Pravka-Symbol im Infobereich der Taskleiste, um die Anwendung zu öffnen.

Pravka korrigiert Text während der Eingabe. Über den Hauptschalter oder das Menü des Symbols im Infobereich können Sie die Korrektur pausieren.

## Funktionen

- Korrigiert häufige Tippfehler auf Russisch und Englisch.
- Korrigiert Text, der mit dem falschen Tastaturlayout eingegeben wurde, und wechselt die Windows-Eingabesprache.
- Erkennt 150.000 russische Wortformen, damit seltene, aber korrekte Wörter möglichst unverändert bleiben.
- Macht automatische Korrekturen mit der Rücktaste rückgängig und speichert die Ausnahme.
- Arbeitet lokal: ohne Konto, Internetverbindung, dauerhaft gespeicherten Eingabeverlauf oder Telemetrie.
- Überspringt Entwicklungsumgebungen (IDEs), Terminals und Passwortfelder.

Pravka funktioniert über die Windows-Barrierefreiheitsfunktionen in Notepad, Standard-Textfeldern von Browsern und vielen Editoren und Messaging-Apps. Benutzerdefinierte Textfelder werden möglicherweise nicht unterstützt. Melden Sie die betroffene Anwendung in einem GitHub-Issue.

### Neuerungen in Version 0.4.3

Diese Version bietet:

- **Zeitgesteuerte Pause:** Wählen Sie 5, 15 oder 30 Minuten im Menü des Infobereichs. Pravka zeigt die Uhrzeit der Fortsetzung an und setzt die Korrekturen nach Ablauf der Zeit automatisch fort, auch nach dem Ruhezustand des Computers. Sie können die Pause vorzeitig beenden; sie ändert keine gespeicherten Einstellungen und aktiviert Pravka nicht bei ausgeschaltetem Hauptschalter.
- **Lokale Ausnahmen:** Fügen Sie Wörter hinzu, suchen und entfernen Sie Wörter, die nicht korrigiert werden sollen. Auch rückgängig gemachte Korrekturen werden hier gespeichert.
- **Ausgeschlossene Apps:** Wählen Sie zusätzliche Programme, in denen die Korrektur deaktiviert ist. Die integrierte Schutzfunktion für Terminals, IDEs und Passwortmanager bleibt aktiv.
- **Schneller und schlanker:** Ein exakter Präfixindex, ein kompaktes Binärwörterbuch und ein begrenzter Speicher-Cache beschleunigen schwierige Tippfehler. Hintergrundprüfungen reagieren auf Ereignisse. [Reproduzierbare Benchmarks](docs/PERFORMANCE.md).
- **Oberflächensprachen:** Englisch als Standardsprache, außerdem Russisch, Französisch und Deutsch. Die Sprachauswahl ändert nur die Benutzeroberfläche; die Autokorrektur unterstützt weiterhin Russisch und Englisch.

[Beispiel: Wortausnahmen](assets/pravka-exceptions-en.png) · [Beispiel: ausgeschlossene Apps](assets/pravka-excluded-apps-en.png)

### In Entwicklung (nicht in Version 0.4.3)

- **Private Sitzungsstatistik:** zeigt korrigierte Tippfehler, Wörter im falschen Tastaturlayout, Groß-/Kleinschreibungsfehler und erfolgreiche Rücknahmen. Über die Startseite oder das Infobereichsmenü öffnen. Die Zähler bleiben im Speicher, lassen sich zurücksetzen und speichern keinen eingegebenen Text.

## Build und Tests

Zum Kompilieren benötigen Sie Windows x64 und das systemseitige .NET Framework 4.x. Weder Internetzugang noch NuGet sind erforderlich.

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

Der Stresstest umfasst 6.000 Fälle mit Tippfehlern und korrekten Wörtern. Details finden Sie in der [Testdokumentation](docs/TESTING.md).

## Lizenz

Der Code steht unter der [MIT-Lizenz](LICENSE). Die Wörterbuchdaten stehen unter CC BY-SA 4.0; Angaben zur Herkunft und Aufbereitung finden Sie in den [Hinweisen zu Drittanbieterdaten](THIRD_PARTY_NOTICES.md).
