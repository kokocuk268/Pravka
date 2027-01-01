using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 static class FeatureDialogTests {
  static T Find<T>(Form form, string name) where T : Control {
   return (T)form.Controls.Find(name, true).Single();
  }

  // Drive the real click handler without showing or activating a window or
  // installing a keyboard hook. This keeps the test isolated from user input.
  static void Click(Button button) {
   if (!button.Enabled) throw new InvalidOperationException("Disabled button: " + button.Name);
   typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)
    .Invoke(button, new object[] { EventArgs.Empty });
  }

  static bool Fits(Form form) {
   foreach (Control control in form.Controls) {
    if (!form.ClientRectangle.Contains(control.Bounds)) return false;
    if (control is Label && !String.IsNullOrEmpty(control.Text)) {
     var measured = TextRenderer.MeasureText(control.Text, control.Font, control.Size,
      TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
     if (measured.Width > control.Width || measured.Height > control.Height) return false;
    }
    else if (control is Button) {
     var measured = TextRenderer.MeasureText(control.Text.Replace("&", ""), control.Font,
      Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
     if (measured.Width > control.Width - 8 || measured.Height > control.Height - 4) return false;
    }
   }
   for (int i = 0; i < form.Controls.Count; i++)
    for (int j = i + 1; j < form.Controls.Count; j++)
     if (form.Controls[i].Bounds.IntersectsWith(form.Controls[j].Bounds)) return false;
   return true;
  }

  internal static void Run(Action<string,bool> check) {
   string folder = Path.Combine(Path.GetTempPath(), "pravka-feature-dialogs-" + Guid.NewGuid().ToString("N"));
   string data = Path.Combine(folder, "data");
   Directory.CreateDirectory(data);
   string originalLanguage = L.Current;
   try {
    File.WriteAllText(Path.Combine(data, "ru_50k.txt"), "привет 100\n", Encoding.UTF8);
    File.WriteAllText(Path.Combine(data, "en_50k.txt"), "world 100\n", Encoding.UTF8);
    float small = ManagementDialogScale.Fit(2.5F, new Size(1920, 1040), 480, 452);
    check("management dialog scales down on smaller high-DPI displays",
     small < 2.5F && 480F * small + 32F * 2.5F <= 1920F &&
      452F * small + 54F * 2.5F <= 1040F);
    check("management dialog uses full system DPI on a spacious display",
     ManagementDialogScale.Fit(2.5F, new Size(2880, 1740), 480, 452) == 2.5F);
    var engine = new Engine(folder);
    var store = new ExcludedAppsStore(Path.Combine(folder, "excluded-apps.txt"));
    foreach (string language in L.Codes) {
     L.SetLanguage(language);
     var stats = new SessionStatistics();
     stats.RecordApplied("typo"); stats.RecordApplied("typo"); stats.RecordApplied("layout"); stats.RecordApplied("caps"); stats.RecordUndo();
     using (var dialog = new SessionStatisticsDialog(stats)) {
      var total = Find<Label>(dialog, "statsTotal");
      var reset = Find<Button>(dialog, "statsReset");
      check("statistics dialog fits " + language, dialog.Text == L.Text("stats.title") && Fits(dialog));
      check("statistics dialog shows counts " + language, total.Text == "4"
       && Find<Label>(dialog, "statsTypos").Text == "2" && Find<Label>(dialog, "statsLayouts").Text == "1"
       && Find<Label>(dialog, "statsCapitals").Text == "1" && Find<Label>(dialog, "statsUndone").Text == "1");
      Click(reset);
      check("statistics dialog resets counters " + language, total.Text == "0" && stats.Total == 0 && stats.Undone == 0 && !reset.Enabled && Fits(dialog));
      check("statistics dialog close supports Escape " + language, dialog.CancelButton == Find<Button>(dialog, "statsClose"));
     }
     using (var dialog = new ExceptionManagerDialog(engine)) {
      var entry = Find<TextBox>(dialog, "exceptionEntry");
      var filter = Find<TextBox>(dialog, "exceptionSearch");
      var list = Find<ListBox>(dialog, "exceptionWords");
      var add = Find<Button>(dialog, "exceptionAdd");
      var remove = Find<Button>(dialog, "exceptionRemove");
      var feedback = Find<Label>(dialog, "exceptionFeedback");
      check("exception dialog localized layout fits " + language, dialog.Text == L.Text("exceptions.title") && Fits(dialog));
      entry.Text = "abc123"; Click(add);
      check("exception dialog rejects invalid word " + language,
       feedback.Text == L.Text("exceptions.invalid") && list.Items.Count == 0 && Fits(dialog));
      entry.Text = "WORRLD"; Click(add);
      entry.Text = "првиет"; Click(add);
      check("exception dialog adds and persists explicit words " + language, list.Items.Count == 2
       && engine.SavedExceptions().SequenceEqual(new[] { "worrld", "првиет" })
       && feedback.Text == L.Text("exceptions.added") && Fits(dialog));
      entry.Text = "worrld"; Click(add);
      check("exception dialog identifies duplicates " + language,
       list.Items.Count == 2 && feedback.Text == L.Text("exceptions.duplicate"));
      filter.Text = "ПРВ";
      check("exception dialog filters case-insensitively " + language, list.Items.Count == 1
       && (string)list.Items[0] == "првиет");
      list.SelectedIndex = 0; Click(remove);
      filter.Text = ""; list.SelectedIndex = 0; Click(remove);
      check("exception dialog removes filtered and unfiltered selection " + language, list.Items.Count == 0
       && engine.SavedExceptions().Length == 0 && feedback.Text == L.Text("exceptions.removed"));
     }
     using (var dialog = new ExcludedAppsDialog(store)) {
      var entry = Find<TextBox>(dialog, "excludedAppEntry");
      var list = Find<ListBox>(dialog, "excludedAppsList");
      var add = Find<Button>(dialog, "excludedAppAdd");
      var remove = Find<Button>(dialog, "excludedAppRemove");
      var feedback = Find<Label>(dialog, "excludedAppFeedback");
      check("excluded app dialog localized layout fits " + language,
       dialog.Text == L.Text("apps.title") && Fits(dialog));
      entry.Text = "bad:name"; Click(add);
      check("app dialog rejects invalid name " + language, feedback.Text == L.Text("apps.invalid") && Fits(dialog));
      entry.Text = "CODE.exe"; Click(add);
      check("app dialog cannot make built-ins removable " + language, list.Items.Count == 0
       && feedback.Text == L.Text("apps.default") && store.IsBlocked("code"));
      entry.Text = "Excel.EXE"; Click(add);
      check("app dialog adds selected process " + language, list.Items.Count == 1
       && (string)list.SelectedItem == "excel" && store.IsBlocked("excel") && Fits(dialog));
      entry.Text = "EXCEL"; Click(add);
      check("app dialog identifies duplicate " + language, list.Items.Count == 1
       && feedback.Text == L.Text("apps.duplicate"));
      Click(remove);
      check("app dialog removes selected process " + language,
       list.Items.Count == 0 && !store.IsBlocked("excel") && feedback.Text == L.Text("apps.removed"));
     }
    }
   } catch (Exception error) { check("feature dialog fixture: " + error.GetType().Name + ": " + error.Message, false); }
   finally {
    L.SetLanguage(originalLanguage);
    foreach (string file in Directory.GetFiles(data)) File.Delete(file);
    Directory.Delete(data);
    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
    Directory.Delete(folder);
   }
  }
 }
}
