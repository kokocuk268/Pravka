using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 // Match the system DPI, but avoid placing modal buttons below the taskbar on
 // smaller high-DPI monitors. Text scales alongside geometry.
 internal static class ManagementDialogScale {
  internal static float Fit(float deviceScale, Size workArea, int width, int height) {
   float availableWidth = Math.Max(1F, workArea.Width - 32F * deviceScale);
   float availableHeight = Math.Max(1F, workArea.Height - 54F * deviceScale);
   return Math.Max(0.75F, Math.Min(deviceScale, Math.Min(availableWidth / width, availableHeight / height)));
  }
  internal static void Style(Form form, Button primary, params Button[] secondary) {
   if (SystemInformation.HighContrast) return;
   form.BackColor = Palette.Window;
   form.ForeColor = Palette.Text;
   foreach (Button button in secondary) {
    button.FlatStyle = FlatStyle.Flat; button.UseVisualStyleBackColor = false;
    button.FlatAppearance.BorderColor = Palette.Border;
    button.BackColor = Palette.Card; button.ForeColor = Palette.Text;
   }
   primary.FlatStyle = FlatStyle.Flat; primary.UseVisualStyleBackColor = false;
   Action update = () => {
    primary.FlatAppearance.BorderColor = primary.Enabled ? Palette.Accent : Palette.Border;
    primary.BackColor = primary.Enabled ? Palette.Accent : Palette.AccentSoft;
    primary.ForeColor = primary.Enabled ? Color.White : Palette.Text;
   };
   primary.EnabledChanged += (sender, args) => update();
   update();
  }

  internal static float For(Form form, int width, int height, out float fontSize) {
   float deviceScale;
   using (Graphics graphics = form.CreateGraphics()) deviceScale = Math.Max(1F, graphics.DpiX / 96F);
   float scale = Fit(deviceScale, Screen.FromPoint(Cursor.Position).WorkingArea.Size, width, height);
   fontSize = 9F * scale / deviceScale;
   return scale;
  }
 }

 sealed class ExcludedAppsDialog : Form {
  readonly ExcludedAppsStore store;
  readonly ListBox names;
  readonly TextBox entry;
  readonly Label count, feedback;
  readonly Button add, browse, remove;
  readonly float scale;

  int U(int value) { return Math.Max(1, (int)Math.Round(value * scale)); }
  Point P(int x, int y) { return new Point(U(x), U(y)); }
  Size Z(int width, int height) { return new Size(U(width), U(height)); }

  internal ExcludedAppsDialog(ExcludedAppsStore store) {
   this.store = store;
   AutoScaleMode = AutoScaleMode.None;
   float fontSize;
   scale = ManagementDialogScale.For(this, 480, 420, out fontSize);
   Font = new Font("Segoe UI", fontSize);
   Text = L.Text("apps.title");
   StartPosition = FormStartPosition.CenterParent;
   FormBorderStyle = FormBorderStyle.Sizable;
   ClientSize = Z(480, 420);
   MinimumSize = Size;
   ShowInTaskbar = false;
   MinimizeBox = false;
   MaximizeBox = false;

   var explanation = new Label {
    Text = L.Text("apps.explain"), Location = P(14, 14), Size = Z(452, 64),
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
   };
   count = new Label {
    Name = "excludedAppsCount", Location = P(14, 81), Size = Z(452, 24),
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
   };
   names = new ListBox {
    Name = "excludedAppsList", Location = P(14, 107), Size = Z(452, 151),
    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
    IntegralHeight = false, AccessibleName = L.Text("apps.list"), TabIndex = 0
   };
   var entryLabel = new Label {
    Text = L.Text("apps.entry"), Location = P(14, 269), Size = Z(452, 18),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
   };
   entry = new TextBox {
    Name = "excludedAppEntry", Location = P(14, 292), Width = U(214), MaxLength = 512,
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
    AccessibleName = entryLabel.Text, TabIndex = 1, Enabled = !store.LoadFailed
   };
   browse = new Button {
    Name = "excludedAppBrowse", Text = L.Text("apps.browse"), Location = P(236, 288), Size = Z(112, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Right, TabIndex = 2, Enabled = !store.LoadFailed
   };
   add = new Button {
    Name = "excludedAppAdd", Text = L.Text("apps.add"), Location = P(356, 288), Size = Z(110, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Right, TabIndex = 3, Enabled = false
   };
   feedback = new Label {
    Name = "excludedAppFeedback", Location = P(14, 325), Size = Z(452, 45),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
   };
   remove = new Button {
    Name = "excludedAppRemove", Text = L.Text("apps.remove"), Location = P(14, 374), Size = Z(244, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left, TabIndex = 4
   };
   var close = new Button {
    Text = L.Text("exceptions.close"), Location = P(348, 374), Size = Z(118, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Right, DialogResult = DialogResult.Cancel, TabIndex = 5
   };
   CancelButton = close;
   ManagementDialogScale.Style(this, add, browse, remove, close);
   entry.TextChanged += (sender, args) => {
    add.Enabled = !store.LoadFailed && !String.IsNullOrWhiteSpace(entry.Text);
    if (!store.LoadFailed) feedback.Text = "";
   };
   entry.KeyDown += (sender, args) => {
    if (args.KeyCode != Keys.Enter) return;
    args.Handled = true; args.SuppressKeyPress = true;
    if (add.Enabled) AddApp();
   };
   browse.Click += (sender, args) => BrowseApp();
   add.Click += (sender, args) => AddApp();
   remove.Click += (sender, args) => RemoveSelected();
   names.SelectedIndexChanged += (sender, args) => remove.Enabled = !store.LoadFailed && names.SelectedIndex >= 0;
   names.KeyDown += (sender, args) => {
    if (args.KeyCode != Keys.Delete) return;
    args.Handled = true; args.SuppressKeyPress = true;
    RemoveSelected();
   };
   Controls.AddRange(new Control[] { explanation, count, names, entryLabel, entry, browse, add, feedback, remove, close });
   Reload(-1);
   if (store.LoadFailed) ShowFeedback("apps.loadError", true);
  }

  void Reload(int selection) {
   string[] saved = store.LoadFailed ? new string[0] : store.SavedApps();
   names.BeginUpdate();
   try {
    names.Items.Clear();
    names.Items.AddRange(saved);
    if (saved.Length != 0 && selection >= 0) names.SelectedIndex = Math.Min(selection, saved.Length - 1);
   }
   finally { names.EndUpdate(); }
   count.Text = store.LoadFailed ? L.Text("apps.unavailable") : saved.Length == 0 ? L.Text("apps.empty") : L.Text("apps.count", saved.Length);
   remove.Enabled = !store.LoadFailed && names.SelectedIndex >= 0;
  }

  void ShowFeedback(string key, bool error) {
   feedback.ForeColor = error ? Color.Firebrick : SystemColors.ControlText;
   feedback.Text = L.Text(key);
  }

  void BrowseApp() {
   if (store.LoadFailed) return;
   using (var dialog = new OpenFileDialog {
    Filter = L.Text("apps.fileFilter"),
    CheckFileExists = true, CheckPathExists = true, Multiselect = false,
    RestoreDirectory = true, DereferenceLinks = true
   }) {
    if (dialog.ShowDialog(this) == DialogResult.OK) entry.Text = Path.GetFileName(dialog.FileName);
   }
  }

  void AddApp() {
   string value = entry.Text.Trim();
   ExcludedAppAddResult result = store.Add(value);
   if (result == ExcludedAppAddResult.Added || result == ExcludedAppAddResult.Duplicate) {
    // Normalize only the user-facing suffix so the saved item is selected.
    string name = value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? value.Substring(0, value.Length - 4) : value;
    Reload(-1);
    name = name.Trim().ToLowerInvariant();
    if (names.Items.Contains(name)) names.SelectedItem = name;
    if (result == ExcludedAppAddResult.Added) entry.Text = "";
    ShowFeedback(result == ExcludedAppAddResult.Added ? "apps.added" : "apps.duplicate", false);
   }
   else if (result == ExcludedAppAddResult.AlreadyProtected) ShowFeedback("apps.default", false);
   else ShowFeedback(result == ExcludedAppAddResult.Invalid ? "apps.invalid" : "apps.saveError", true);
  }

  void RemoveSelected() {
   int selection = names.SelectedIndex;
   if (selection < 0 || store.LoadFailed) return;
   string name = (string)names.SelectedItem;
   if (!store.Remove(name)) { ShowFeedback("apps.saveError", true); return; }
   Reload(selection);
   ShowFeedback("apps.removed", false);
  }
 }
}
