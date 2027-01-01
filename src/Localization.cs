using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Pravka {
 internal static class Localization {
  public static readonly string[] Codes = { "en", "ru", "fr", "de" };
  public static readonly string[] LanguageNames = { "English", "Русский", "Français", "Deutsch" };
  static volatile string current = "en";
  public static string Current { get { return current; } }
  public static int CurrentIndex { get { return Array.IndexOf(Codes, current); } }

  static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>(StringComparer.Ordinal) {
   { "app.name", new[] { "Pravka", "Правка", "Pravka", "Pravka" } },
   { "nav.home", new[] { "Home", "Главная", "Accueil", "Start" } },
   { "nav.settings", new[] { "Settings", "Настройки", "Réglages", "Optionen" } },
   { "nav.about", new[] { "About", "О Правке", "À propos", "Info" } },
   { "sidebar.slogan", new[] { "Type\nbetter", "Текст\nлучше", "Mieux\nécrire", "Besser\ntippen" } },
   { "hero.badge", new[] { "PRAVKA {0}", "ПРАВКА {0}", "PRAVKA {0}", "PRAVKA {0}" } },
   { "hero.title", new[] { "Autocorrect as you type", "Автокоррекция на лету", "Correction à la frappe", "Korrektur beim Tippen" } },
   { "hero.subtitle", new[] { "Russian + English · no shortcuts", "Русский + English  ·  без сочетаний клавиш", "Russe + anglais · sans raccourci", "Russisch + Englisch · ohne Kürzel" } },
   { "hero.tag", new[] { "type with ease ♡", "пиши легко  ♡", "écrire sans effort ♡", "einfach tippen ♡" } },
   { "status.ready", new[] { "Ready", "Готова к работе", "Prêt", "Bereit" } },
   { "stats.link", new[] { "Statistics", "Статистика", "Statistiques", "Statistik" } },
   { "stats.title", new[] { "Session statistics", "Статистика сеанса", "Statistiques de session", "Sitzungsstatistik" } },
   { "stats.explain", new[] { "Counts successful corrections and undos in this session. No typed text is stored in the statistics; counters reset on exit.", "Только числа за текущий сеанс. Текст в статистике не сохраняется. Счётчики сбрасываются при выходе.", "Compte les corrections et annulations de cette session. Aucun texte saisi n’est conservé dans les statistiques ; remise à zéro à la fermeture.", "Zählt Korrekturen und Rücknahmen dieser Sitzung. Kein eingegebener Text wird in der Statistik gespeichert; Reset beim Beenden." } },
   { "stats.total", new[] { "Corrections applied", "Всего исправлений", "Corrections appliquées", "Ausgeführte Korrekturen" } },
   { "stats.typo", new[] { "Typos corrected", "Исправлено опечаток", "Fautes corrigées", "Korrigierte Tippfehler" } },
   { "stats.layout", new[] { "Wrong keyboard layout", "Неверная раскладка", "Mauvaise disposition", "Falsches Tastaturlayout" } },
   { "stats.caps", new[] { "Capitalization fixes", "Исправления регистра", "Corrections de casse", "Groß-/Kleinschreibung" } },
   { "stats.undo", new[] { "Corrections undone", "Отменено исправлений", "Corrections annulées", "Rückgängig gemacht" } },
   { "stats.reset", new[] { "Reset counters", "Сбросить счётчики", "Réinitialiser les compteurs", "Zähler zurücksetzen" } },
   { "status.initialCount", new[] { "Corrections happen automatically", "Исправления применяются автоматически", "Correction automatique", "Automatische Korrektur" } },
   { "toggle.master", new[] { "Correct as you type", "Исправлять при наборе", "Corriger à la frappe", "Beim Tippen korrigieren" } },
   { "toggle.masterNote", new[] { "After spaces and punctuation", "После пробела и знаков препинания", "Après espace et ponctuation", "Nach Leer- und Satzzeichen" } },
   { "toggle.spelling", new[] { "Smart typos", "Умные опечатки", "Coquilles", "Tippfehler" } },
   { "toggle.spellingNote", new[] { "RU + EN · 1–2 errors", "RU + EN · 1–2 ошибки", "RU + EN · 1–2 erreurs", "RU + EN · 1–2 Fehler" } },
   { "toggle.layout", new[] { "Auto layout", "Автораскладка", "Clavier auto", "Auto-Layout" } },
   { "toggle.layoutNote", new[] { "ghbdtn → привет", "ghbdtn → привет", "ghbdtn → привет", "ghbdtn → привет" } },
   { "home.try", new[] { "Try it here", "Проверь прямо здесь", "Essayez ici", "Hier testen" } },
   { "home.placeholder", new[] { "Type a few words to see Pravka work…", "Набери текст, и Правка его исправит…", "Tapez quelques mots pour essayer…", "Tippen Sie ein paar Wörter…" } },
   { "home.examples", new[] { "Examples:  ghbdtn  ·  дила?  ·  wrold", "Примеры:  ghbdtn  ·  дила?  ·  wrold", "Exemples :  ghbdtn  ·  дила?  ·  wrold", "Beispiele:  ghbdtn  ·  дила?  ·  wrold" } },
   { "home.tip", new[] { "Backspace after a correction restores the word.\nPravka remembers it as an exception.", "Backspace после замены вернёт слово.\nПравка запомнит исключение.", "Retour arrière restaure le mot corrigé.\nPravka le mémorise comme exception.", "Rücktaste nach einer Korrektur stellt das Wort wieder her.\nPravka merkt es als Ausnahme." } },
   { "settings.title", new[] { "Settings", "Настройки", "Réglages", "Einstellungen" } },
   { "settings.saved", new[] { "Changes are saved automatically", "Изменения сохраняются автоматически", "Modifications enregistrées automatiquement", "Änderungen werden automatisch gespeichert" } },
   { "settings.masterNote", new[] { "Main switch", "Главный переключатель", "Interrupteur principal", "Hauptschalter" } },
   { "settings.spellingNote", new[] { "Russian and English", "Русский и английский", "Russe et anglais", "Russisch und Englisch" } },
   { "settings.layoutNote", new[] { "Corrects the word and switches RU/EN", "Исправляет слово и переключает RU/EN", "Corrige et bascule RU/EN", "Korrigiert und wechselt RU/EN" } },
   { "settings.language", new[] { "Interface language", "Язык интерфейса", "Langue de l’interface", "Oberflächensprache" } },
   { "settings.startup", new[] { "Autostart: shortcut Pravka.exe --background", "Автозапуск: ярлык Pravka.exe --background", "Démarrage : raccourci Pravka.exe --background", "Autostart: Verknüpfung Pravka.exe --background" } },
   { "about.title", new[] { "About Pravka", "О программе", "À propos de Pravka", "Über Pravka" } },
   { "about.version", new[] { "Pravka {0}", "Правка {0}", "Pravka {0}", "Pravka {0}" } },
   { "about.description", new[] { "Free, offline autocorrect for Windows", "Бесплатный локальный автокорректор для Windows", "Correcteur hors ligne gratuit pour Windows", "Kostenlose Offline-Korrektur für Windows" } },
   { "about.features", new[] { "✓  fixes Russian and English typos\n✓  automatically switches the keyboard layout\n✓  never sends typed text over the internet\n✓  source code is licensed under MIT", "✓  исправляет опечатки RU + EN\n✓  меняет неверную раскладку автоматически\n✓  не отправляет набранный текст в интернет\n✓  исходный код открыт по лицензии MIT", "✓  corrige les coquilles en russe et en anglais\n✓  change automatiquement la disposition\n✓  n’envoie jamais le texte saisi sur Internet\n✓  code source sous licence MIT", "✓  korrigiert russische und englische Tippfehler\n✓  wechselt automatisch das Tastaturlayout\n✓  sendet eingegebenen Text nie ins Internet\n✓  Quellcode unter MIT-Lizenz" } },
   { "about.words", new[] { "190,000+ words · no account · no telemetry", "190 000+ слов  ·  без аккаунта  ·  без телеметрии", "190 000+ mots · sans compte · sans télémétrie", "190.000+ Wörter · kein Konto · keine Telemetrie" } },
   { "preview.corrected", new[] { "Corrected automatically", "Исправлено автоматически", "Corrigé automatiquement", "Automatisch korrigiert" } },
   { "hint.maybe", new[] { "Maybe: {0}", "Возможно: {0}", "Peut-être : {0}", "Vielleicht: {0}" } },
   { "menu.open", new[] { "Open Pravka", "Открыть Правку", "Ouvrir Pravka", "Pravka öffnen" } },
   { "menu.exceptions", new[] { "Exceptions…", "Исключения…", "Exceptions…", "Ausnahmen…" } },
   { "menu.toggle", new[] { "Pause / resume", "Пауза / продолжить", "Pause / reprendre", "Pause / fortsetzen" } },
   { "menu.timed", new[] { "Pause for…", "Пауза на время", "Pause de…", "Pause für…" } },
   { "menu.minutes", new[] { "{0} minutes", "{0} минут", "{0} minutes", "{0} Minuten" } },
   { "menu.resume", new[] { "Resume now", "Возобновить сейчас", "Reprendre maintenant", "Jetzt fortsetzen" } },
   { "menu.exit", new[] { "Quit", "Выключить", "Quitter", "Beenden" } },
   { "footer.safety", new[] { "☾  Pauses: IDEs · terminals · passwords", "☾  Автопауза: IDE · терминалы · пароли", "☾  Pause : IDE · terminaux · mots de passe", "☾  Pause: IDE · Terminal · Passwörter" } },
   { "footer.tray", new[] { "—  Hide", "—  В трей", "—  Masquer", "—  Ausblenden" } },
   { "footer.quit", new[] { "⏻  Quit", "⏻  Выключить", "⏻  Quitter", "⏻  Beenden" } },
   { "status.until", new[] { "Paused until {0}", "Пауза до {0}", "En pause jusqu’à {0}", "Pause bis {0}" } },
   { "status.paused", new[] { "Corrections paused", "Исправления на паузе", "Corrections en pause", "Korrektur pausiert" } },
   { "status.count", new[] { "Corrections: {0} · all local", "Исправлений: {0}  ·  всё локально", "Corrections : {0} · en local", "Korrekturen: {0} · alles lokal" } },
   { "tray.enabled", new[] { "Pravka · enabled", "Правка · включена", "Pravka · activé", "Pravka · aktiv" } },
   { "tray.paused", new[] { "Pravka · paused", "Правка · пауза", "Pravka · en pause", "Pravka · Pause" } },
   { "tray.until", new[] { "Pravka · paused until {0}", "Правка · пауза до {0}", "Pravka · pause jusqu’à {0}", "Pravka · Pause bis {0}" } },
   { "status.checking", new[] { "Checking the active field…", "Проверяю активное поле…", "Vérification du champ actif…", "Aktives Feld wird geprüft…" } },
   { "error.hook", new[] { "Could not attach the keyboard handler: {0}", "Не удалось подключить обработку клавиатуры: {0}", "Impossible d’activer le clavier : {0}", "Tastatur-Hook konnte nicht eingerichtet werden: {0}" } },
   { "status.unsupported", new[] { "Field not supported", "Поле не поддерживается", "Champ non pris en charge", "Feld nicht unterstützt" } },

   { "status.active", new[] { "Active · {0}", "Активно · {0}", "Actif · {0}", "Aktiv · {0}" } },
   { "status.waiting", new[] { "Waiting for a text field · {0}", "Ожидаю обычное поле ввода · {0}", "En attente d’un champ de texte · {0}", "Warte auf ein Textfeld · {0}" } },
   { "status.unsafe", new[] { "Cannot safely check the field", "Не могу безопасно проверить поле", "Impossible de vérifier le champ en toute sécurité", "Feld kann nicht sicher geprüft werden" } },
   { "app.notepad", new[] { "Notepad", "Блокнот", "Bloc-notes", "Editor" } },
   { "app.test", new[] { "Pravka test field", "тест Правки", "Champ de test Pravka", "Pravka-Testfeld" } },
   { "status.undo_saved", new[] { "Undone · exception saved", "Отменено · запомнил это слово как исключение", "Annulé · exception enregistrée", "Rückgängig · Ausnahme gespeichert" } },
   { "status.undo_session", new[] { "Undone · exception until restart", "Отменено · исключение только до перезапуска", "Annulé · exception jusqu’au redémarrage", "Rückgängig · Ausnahme bis Neustart" } },
   { "status.corrected", new[] { "Corrected: {0} → {1}", "Исправлено: {0} → {1}", "Corrigé : {0} → {1}", "Korrigiert: {0} → {1}" } },
   { "error.already", new[] { "Pravka is already running. Look for its icon in the system tray.", "Правка уже работает — ищи её значок рядом с часами.", "Pravka est déjà en cours. Son icône se trouve dans la zone de notification.", "Pravka läuft bereits. Das Symbol befindet sich im Infobereich." } },
   { "error.start", new[] { "Could not start Pravka.\n\n{0}", "Не удалось запустить Правку.\n\n{0}", "Impossible de démarrer Pravka.\n\n{0}", "Pravka konnte nicht gestartet werden.\n\n{0}" } },
   { "exceptions.title", new[] { "Pravka exceptions", "Исключения Правки", "Exceptions Pravka", "Pravka-Ausnahmen" } },

   { "exceptions.list", new[] { "Saved exceptions", "Сохранённые исключения", "Exceptions enregistrées", "Gespeicherte Ausnahmen" } },
   { "exceptions.remove", new[] { "&Remove selected", "&Удалить выбранное", "&Supprimer la sélection", "Auswahl &entfernen" } },
   { "exceptions.close", new[] { "&Close", "&Закрыть", "&Fermer", "&Schließen" } },
   { "exceptions.empty", new[] { "No saved exceptions", "Нет сохранённых исключений", "Aucune exception enregistrée", "Keine gespeicherten Ausnahmen" } },
   { "exceptions.count", new[] { "Saved words: {0}", "Сохранено слов: {0}", "Mots enregistrés : {0}", "Gespeicherte Wörter: {0}" } },
   { "exceptions.error", new[] { "Could not save changes. The exception was not removed. Please try again.", "Не удалось сохранить изменения. Исключение не удалено. Попробуйте ещё раз.", "Impossible d’enregistrer les modifications. L’exception n’a pas été supprimée. Réessayez.", "Änderungen konnten nicht gespeichert werden. Die Ausnahme wurde nicht entfernt. Versuchen Sie es erneut." } },
   { "menu.excludedApps", new[] { "Excluded apps…", "Исключённые приложения…", "Applications exclues…", "Ausgeschlossene Apps…" } },
   { "settings.excludedApps", new[] { "Excluded apps", "Исключённые приложения", "Applications exclues", "Ausgeschlossene Apps" } },
   { "exceptions.explain", new[] { "Add words to protect them from correction. Undoing a correction also saves an exception here.", "Добавьте слова, которые не нужно исправлять. При отмене исправления слово тоже сохраняется здесь.", "Ajoutez les mots à ne pas corriger. Annuler une correction enregistre aussi une exception ici.", "Fügen Sie Wörter hinzu, die nicht korrigiert werden sollen. Rückgängig gemachte Korrekturen landen ebenfalls hier." } },
   { "exceptions.search", new[] { "Search:", "Поиск:", "Rechercher :", "Suchen:" } },
   { "exceptions.entry", new[] { "Word to add (3–32 letters)", "Слово для добавления (3–32 буквы)", "Mot à ajouter (3–32 lettres)", "Wort hinzufügen (3–32 Buchstaben)" } },
   { "exceptions.add", new[] { "&Add word", "&Добавить", "&Ajouter", "&Hinzufügen" } },
   { "exceptions.added", new[] { "Exception added. This word will no longer be corrected.", "Исключение добавлено. Это слово больше не будет исправляться.", "Exception ajoutée. Ce mot ne sera plus corrigé.", "Ausnahme hinzugefügt. Dieses Wort wird nicht mehr korrigiert." } },
   { "exceptions.duplicate", new[] { "This word is already saved as an exception.", "Это слово уже сохранено в исключениях.", "Ce mot est déjà enregistré comme exception.", "Dieses Wort ist bereits als Ausnahme gespeichert." } },
   { "exceptions.invalid", new[] { "Enter one word containing 3–32 letters, without spaces or punctuation.", "Введите одно слово из 3–32 букв без пробелов и знаков препинания.", "Saisissez un seul mot de 3 à 32 lettres, sans espace ni ponctuation.", "Geben Sie ein Wort mit 3–32 Buchstaben ohne Leer- oder Satzzeichen ein." } },
   { "exceptions.addError", new[] { "Could not save the exception. It was not added.", "Не удалось сохранить исключение. Слово не добавлено.", "Impossible d’enregistrer l’exception. Elle n’a pas été ajoutée.", "Die Ausnahme konnte nicht gespeichert werden. Sie wurde nicht hinzugefügt." } },
   { "exceptions.removed", new[] { "Exception removed.", "Исключение удалено.", "Exception supprimée.", "Ausnahme entfernt." } },
   { "exceptions.filtered", new[] { "Showing {0} of {1} saved words", "Показано {0} из {1} слов", "{0} mot(s) affiché(s) sur {1}", "{0} von {1} Wörtern" } },
   { "status.blocked", new[] { "Corrections paused · {0}", "Исправления на паузе · {0}", "Corrections en pause · {0}", "Korrektur pausiert · {0}" } },
   { "apps.title", new[] { "Excluded apps", "Исключённые приложения", "Applications exclues", "Ausgeschlossene Apps" } },
   { "apps.explain", new[] { "Turn off correction in selected apps. Built-in protections for terminals, development tools and password managers cannot be removed.", "Отключите исправления в нужных приложениях.\nЗащита терминалов, IDE и менеджеров паролей всегда активна.", "Désactivez la correction dans les applications choisies. La protection des terminaux, des IDE et des gestionnaires de mots de passe reste active.", "Deaktivieren Sie die Korrektur in ausgewählten Apps. Der Schutz für Terminals, IDEs und Passwortmanager bleibt aktiv." } },
   { "apps.list", new[] { "Your excluded apps", "Ваши исключённые приложения", "Vos applications exclues", "Ihre ausgeschlossenen Apps" } },
   { "apps.entry", new[] { "Process name or executable (.exe)", "Имя процесса или файл программы (.exe)", "Nom du processus ou fichier (.exe)", "Prozessname oder Programmdatei (.exe)" } },
   { "apps.browse", new[] { "&Browse…", "&Обзор…", "&Parcourir…", "&Durchsuchen…" } },
   { "apps.add", new[] { "&Exclude", "&Исключить", "&Exclure", "&Ausschließen" } },
   { "apps.remove", new[] { "&Remove selected", "&Удалить выбранное", "&Supprimer la sélection", "Auswahl &entfernen" } },
   { "apps.added", new[] { "App excluded. Pravka will not correct text in it.", "Приложение исключено. Правка не будет исправлять в нём текст.", "Application exclue. Pravka n’y corrigera plus le texte.", "App ausgeschlossen. Pravka korrigiert dort keinen Text mehr." } },
   { "apps.removed", new[] { "App removed from your exclusions.", "Приложение удалено из ваших исключений.", "Application retirée de vos exclusions.", "App aus Ihren Ausnahmen entfernt." } },
   { "apps.duplicate", new[] { "This app is already in your excluded apps.", "Это приложение уже в вашем списке исключений.", "Cette application est déjà exclue.", "Diese App ist bereits ausgeschlossen." } },
   { "apps.default", new[] { "This app is already protected by Pravka’s built-in safeguards.", "Приложение уже защищено встроенными правилами Правки.", "Cette application est déjà protégée par les règles intégrées de Pravka.", "Diese App wird bereits durch Pravkas integrierten Schutz abgedeckt." } },
   { "apps.invalid", new[] { "Enter a valid process name (for example, excel.exe), not a file path.", "Введите имя процесса (например, excel.exe), а не путь к файлу.", "Saisissez un nom de processus (p. ex. excel.exe), pas un chemin.", "Geben Sie einen Prozessnamen (z. B. excel.exe) ein, keinen Dateipfad." } },
   { "apps.empty", new[] { "No custom excluded apps", "Нет дополнительных исключённых приложений", "Aucune application exclue personnalisée", "Keine benutzerdefinierten App-Ausnahmen" } },
   { "apps.count", new[] { "Custom excluded apps: {0}", "Дополнительных исключений: {0}", "Applications exclues : {0}", "Benutzerdefinierte App-Ausnahmen: {0}" } },
   { "apps.saveError", new[] { "Could not save the change. The exclusion list was not changed.", "Не удалось сохранить изменения. Список исключений не изменён.", "Impossible d’enregistrer la modification. La liste est inchangée.", "Änderung konnte nicht gespeichert werden. Die Ausnahmeliste ist unverändert." } },
   { "apps.unavailable", new[] { "Saved list unavailable", "Сохранённый список недоступен", "Liste enregistrée indisponible", "Gespeicherte Liste nicht verfügbar" } },
   { "status.exclusionsUnavailable", new[] { "Exclusions unavailable · paused", "Список исключений недоступен · пауза", "Exclusions indisponibles · pause", "Ausnahmen nicht verfügbar · Pause" } },
   { "apps.loadError", new[] { "Corrections are paused. Check excluded-apps.txt and restart Pravka.", "Исправления на паузе. Проверьте excluded-apps.txt и перезапустите Правку.", "Correction en pause. Vérifiez excluded-apps.txt et redémarrez Pravka.", "Korrektur pausiert. Prüfen Sie excluded-apps.txt und starten Sie Pravka neu." } },
   { "apps.fileFilter", new[] { "Executable files (*.exe)|*.exe", "Исполняемые файлы (*.exe)|*.exe", "Fichiers exécutables (*.exe)|*.exe", "Programmdateien (*.exe)|*.exe" } },
  };

  public static string Normalize(string language) {
   string code = (language ?? "").Trim().ToLowerInvariant();
   return Array.IndexOf(Codes, code) >= 0 ? code : "en";
  }

  public static void SetLanguage(string language) { current = Normalize(language); }

  internal static string ParseLanguage(IEnumerable<string> lines) {
   string code = "en";
   if (lines != null) foreach (string line in lines) {
    int equals = line.IndexOf('=');
    if (equals >= 0 && line.Substring(0, equals).Trim() == "language")
     code = Normalize(line.Substring(equals + 1));
   }
   return code;
  }

  public static string ReadLanguage(string settingsPath) {
   try {
    if (File.Exists(settingsPath)) return ParseLanguage(File.ReadAllLines(settingsPath));
   } catch (IOException) { } catch (UnauthorizedAccessException) { }
   return "en";
  }

  public static string Text(string key, params object[] args) {
   string[] translations;
   if (!Strings.TryGetValue(key, out translations)) return key;
   string value = translations[CurrentIndex];
   return args.Length == 0 ? value : String.Format(CultureInfo.InvariantCulture, value, args);
  }

  internal static bool IsComplete() {
   foreach (var entry in Strings) {
    if (entry.Value.Length != Codes.Length) return false;
    foreach (string value in entry.Value) if (String.IsNullOrWhiteSpace(value)) return false;
   }
   return true;
  }
 }
}
