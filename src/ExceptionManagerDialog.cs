using System;
using System.Drawing;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 sealed class ExceptionManagerDialog : Form {
  readonly Engine engine;
  readonly ListBox words;
  readonly Label count;
  readonly Button remove;

  internal ExceptionManagerDialog(Engine engine) {
   this.engine = engine;
   Text = L.Text("exceptions.title");
   StartPosition = FormStartPosition.CenterParent;
   FormBorderStyle = FormBorderStyle.Sizable;
   MinimumSize = new Size(420, 345);
   ClientSize = new Size(440, 340);
   Font = SystemFonts.MessageBoxFont;
   AutoScaleMode = AutoScaleMode.Font;
   ShowInTaskbar = false;
   MinimizeBox = false;
   MaximizeBox = false;

   var explanation = new Label {
    Text = L.Text("exceptions.explain"),
    AutoSize = false, Location = new Point(14, 14), Size = new Size(412, 60),
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
   };
   count = new Label {
    Location = new Point(14, 80), Size = new Size(412, 22),
    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
   };
   words = new ListBox {
    Location = new Point(14, 106), Size = new Size(412, 177),
    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
    IntegralHeight = false, AccessibleName = L.Text("exceptions.list"), TabIndex = 0
   };
   remove = new Button {
    Text = L.Text("exceptions.remove"), Location = new Point(14, 295), Size = new Size(200, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left, TabIndex = 1
   };
   var close = new Button {
    Text = L.Text("exceptions.close"), Location = new Point(322, 295), Size = new Size(104, 32),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Right, DialogResult = DialogResult.Cancel, TabIndex = 2
   };
   CancelButton = close;
   words.SelectedIndexChanged += (sender, args) => remove.Enabled = words.SelectedIndex >= 0;
   words.KeyDown += (sender, args) => {
    if (args.KeyCode != Keys.Delete) return;
    args.Handled = true; args.SuppressKeyPress = true;
    RemoveSelected();
   };
   remove.Click += (sender, args) => RemoveSelected();
   Controls.AddRange(new Control[] { explanation, count, words, remove, close });
   Reload(-1);
  }

  void Reload(int selection) {
   string[] saved = engine.SavedExceptions();
   words.BeginUpdate();
   try {
    words.Items.Clear();
    words.Items.AddRange(saved);
    if (saved.Length != 0 && selection >= 0) words.SelectedIndex = Math.Min(selection, saved.Length - 1);
   }
   finally { words.EndUpdate(); }
   count.Text = saved.Length == 0 ? L.Text("exceptions.empty") : L.Text("exceptions.count", saved.Length);
   remove.Enabled = words.SelectedIndex >= 0;
  }

  void RemoveSelected() {
   int selection = words.SelectedIndex;
   if (selection < 0) return;
   string word = (string)words.SelectedItem;
   if (!engine.RemoveException(word)) {
    MessageBox.Show(this, L.Text("exceptions.error"),
     Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    return;
   }
   Reload(selection);
  }
 }
}
