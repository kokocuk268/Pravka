using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 static class LocalizationTests {
  public static int Run(string output) {
   string folder = Path.Combine(Path.GetTempPath(), "pravka-localization-" + Guid.NewGuid().ToString("N"));
   var lines = new List<string>();
   int failed = 0;
   Action<string, bool> check = (name, ok) => {
    lines.Add((ok ? "PASS" : "FAIL") + " | " + name);
    if (!ok) failed++;
   };
   try {
    Directory.CreateDirectory(folder);
    string settings = Path.Combine(folder, "settings.txt");
    check("all four languages have nonempty translations", L.IsComplete() && L.Codes.Length == 4 && L.LanguageNames.Length == 4);
    check("fresh install uses English", L.ReadLanguage(settings) == "en");
    File.WriteAllLines(settings, new[] { "enabled=false", "spelling=true", "layout=false" });
    check("existing settings without language default to English", L.ReadLanguage(settings) == "en");
    check("unknown or empty language falls back to English", L.Normalize("xx") == "en" && L.Normalize(null) == "en");
    check("language code is normalized", L.Normalize(" FR ") == "fr");
    string[] home = { "Home", "Главная", "Accueil", "Start" };
    string[] app = { "Pravka", "Правка", "Pravka", "Pravka" };
    using (var form = new MainForm(folder, false, true)) {
     var selector = form.Controls.Find("languageSelector", true).Single() as ComboBox;
     var nav = form.Controls.Find("navHome", true).Single();
     check("settings expose four language choices", selector != null && selector.Items.Count == 4 && selector.SelectedIndex == 0);
     check("English is visible by default", nav.Text == home[0] && form.Text == app[0]);
     for (int i = 1; i < L.Codes.Length; i++) {
      selector.SelectedIndex = i;
      check("live selector: " + L.Codes[i], L.Current == L.Codes[i] && nav.Text == home[i] && form.Text == app[i]);
      check("statistics link localized: " + L.Codes[i], form.Controls.Find("sessionStatisticsLink", true).Single().Text == L.Text("stats.link"));
      check("language persisted: " + L.Codes[i], L.ReadLanguage(settings) == L.Codes[i]);
      string[] values = File.ReadAllLines(settings);
      check("existing switches unchanged: " + L.Codes[i], values.Contains("enabled=false") && values.Contains("spelling=true") && values.Contains("layout=false"));
      check("format arguments preserved: " + L.Codes[i], L.Text("status.corrected", "before", "after").Contains("before → after") && L.Text("exceptions.count", 7).Contains("7"));
     }
    }
    using (var form = new MainForm(folder, false, true)) {
     var selector = form.Controls.Find("languageSelector", true).Single() as ComboBox;
     var nav = form.Controls.Find("navHome", true).Single();
     check("selected German restored after restart", L.Current == "de" && selector.SelectedIndex == 3 && nav.Text == home[3]);
     selector.SelectedIndex = 0;
     check("switching back to English works", L.Current == "en" && nav.Text == home[0] && L.ReadLanguage(settings) == "en");
    }
    FeatureDialogTests.Run(check);
   } catch (Exception error) { failed++; lines.Add("FAIL | localization exception | " + error); }
   finally {
    try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch { }
    L.SetLanguage("en");
   }
   lines.Add("Failed: " + failed);
   File.WriteAllLines(output, lines, Encoding.UTF8);
   return failed == 0 ? 0 : 1;
  }
 }
}
