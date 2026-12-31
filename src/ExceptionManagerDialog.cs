using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 sealed class ExceptionManagerDialog : Form {
  readonly Engine engine;
  readonly ListBox words;
  readonly TextBox filter, entry;
  readonly Label count, feedback;
  readonly Button remove, add;
  readonly float scale;

  int U(int value) { return Math.Max(1, (int)Math.Round(value * scale)); }
  Point P(int x, int y) { return new Point(U(x), U(y)); }
  Size Z(int width, int height) { return new Size(U(width), U(height)); }

  internal ExceptionManagerDialog(Engine engine) {
   this.engine = engine;
   AutoScaleMode = AutoScaleMode.None;
   float fontSize;
   scale = ManagementDialogScale.For(this, 480, 452, out fontSize);
   Font = new Font("Segoe UI", fontSize);
   Text = L.Text("exceptions.title");
   StartPosition = FormStartPosition.CenterParent;
   FormBorderStyle = FormBorderStyle.Sizable;
   ClientSize = Z(480, 452);
   MinimumSize = Size;
   ShowInTaskbar = false;
   MinimizeBox = false;
   MaximizeBox = false;

   var explanation = new Label {
    Text = L.Text("exceptions.explain"),
    AutoSize = false, Location = P(14, 14), Size = Z(452, 49),
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
   };
   var searchLabel = new Label {
    Text = L.Text("exceptions.search"), Location = P(14, 69), Size = Z(110, 24),
    Anchor = AnchorStyles.Top | AnchorStyles.Left
   };
   filter = new TextBox {
    Name = "exceptionSearch", Location = P(128, 66), Width = U(338), MaxLength = 128,
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
    AccessibleName = searchLabel.Text, TabIndex = 0
   };
   count = new Label {
    Name = "exceptionCount", Location = P(14, 99), Size = Z(452, 24),
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
   };
   words = new ListBox {
    Name = "exceptionWords", Location = P(14, 125), Size = Z(452, 161),
    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
    IntegralHeight = false, AccessibleName = L.Text("exceptions.list"), TabIndex = 1
   };
   var addLabel = new Label {
    Text = L.Text("exceptions.entry"), Location = P(14, 295), Size = Z(452, 18),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
   };
   entry = new TextBox {
    Name = "exceptionEntry", Location = P(14, 319), Width = U(326), MaxLength = 256,
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
    AccessibleName = addLabel.Text, TabIndex = 2
   };
   add = new Button {
    Name = "exceptionAdd", Text = L.Text("exceptions.add"), Location = P(348, 315), Size = Z(118, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Right, TabIndex = 3, Enabled = false
   };
   feedback = new Label {
    Name = "exceptionFeedback", Location = P(14, 351), Size = Z(452, 43),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
   };
   remove = new Button {
    Name = "exceptionRemove", Text = L.Text("exceptions.remove"), Location = P(14, 406), Size = Z(240, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left, TabIndex = 4
   };
   var close = new Button {
    Text = L.Text("exceptions.close"), Location = P(348, 406), Size = Z(118, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Right, DialogResult = DialogResult.Cancel, TabIndex = 5
   };
   CancelButton = close;
   ManagementDialogScale.Style(this, add, remove, close);
   filter.TextChanged += (sender, args) => Reload((string)words.SelectedItem, -1);
   entry.TextChanged += (sender, args) => {
    add.Enabled = !String.IsNullOrWhiteSpace(entry.Text);
    feedback.Text = "";
   };
   entry.KeyDown += (sender, args) => {
    if (args.KeyCode != Keys.Enter) return;
    args.Handled = true; args.SuppressKeyPress = true;
    if (add.Enabled) AddWord();
   };
   words.SelectedIndexChanged += (sender, args) => remove.Enabled = words.SelectedIndex >= 0;
   words.KeyDown += (sender, args) => {
    if (args.KeyCode != Keys.Delete) return;
    args.Handled = true; args.SuppressKeyPress = true;
    RemoveSelected();
   };
   remove.Click += (sender, args) => RemoveSelected();
   add.Click += (sender, args) => AddWord();
   Controls.AddRange(new Control[] { explanation, searchLabel, filter, count, words, addLabel, entry, add, feedback, remove, close });
   Reload(null, -1);
  }

  void Reload(string selected, int selection) {
   string[] saved = engine.SavedExceptions();
   string query = filter.Text.Trim();
   string[] filtered = query.Length == 0 ? saved : saved.Where(word =>
    word.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
   words.BeginUpdate();
   try {
    words.Items.Clear();
    words.Items.AddRange(filtered);
    if (selected != null && words.Items.Contains(selected)) words.SelectedItem = selected;
    else if (filtered.Length != 0 && selection >= 0) words.SelectedIndex = Math.Min(selection, filtered.Length - 1);
   }
   finally { words.EndUpdate(); }
   count.Text = query.Length != 0 ? L.Text("exceptions.filtered", filtered.Length, saved.Length) :
    saved.Length == 0 ? L.Text("exceptions.empty") : L.Text("exceptions.count", saved.Length);
   remove.Enabled = words.SelectedIndex >= 0;
  }

  void ShowFeedback(string key, bool error) {
   feedback.ForeColor = error ? Color.Firebrick : SystemColors.ControlText;
   feedback.Text = L.Text(key);
  }

  void AddWord() {
   string value = entry.Text.Trim();
   ExceptionAddResult result = engine.AddException(value);
   if (result == ExceptionAddResult.Added || result == ExceptionAddResult.Duplicate) {
    // Make the new/existing entry visible even if a different filter was active.
    filter.Text = ""; Reload(value.ToLowerInvariant(), -1);
    if (result == ExceptionAddResult.Added) entry.Text = "";
    ShowFeedback(result == ExceptionAddResult.Added ? "exceptions.added" : "exceptions.duplicate", false);
   }
   else ShowFeedback(result == ExceptionAddResult.Invalid ? "exceptions.invalid" : "exceptions.addError", true);
  }

  void RemoveSelected() {
   int selection = words.SelectedIndex;
   if (selection < 0) return;
   string word = (string)words.SelectedItem;
   if (!engine.RemoveException(word)) {
    ShowFeedback("exceptions.error", true);
    return;
   }
   Reload(null, selection);
   ShowFeedback("exceptions.removed", false);
  }
 }
}
