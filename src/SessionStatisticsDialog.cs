using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 internal sealed class SessionStatisticsDialog : Form {
  readonly SessionStatistics stats;
  readonly Label total, typos, layouts, capitals, undone;
  readonly Button reset;
  readonly float scale;
  int U(int value) { return Math.Max(1, (int)Math.Round(value * scale)); }
  Point P(int x, int y) { return new Point(U(x), U(y)); }
  Size Z(int width, int height) { return new Size(U(width), U(height)); }

  internal SessionStatisticsDialog(SessionStatistics stats) {
   this.stats = stats;
   AutoScaleMode = AutoScaleMode.None;
   float fontSize;
   scale = ManagementDialogScale.For(this, 420, 306, out fontSize);
   Font = new Font("Segoe UI", fontSize);
   Text = L.Text("stats.title"); AccessibleName = Text;
   StartPosition = FormStartPosition.CenterParent;
   FormBorderStyle = FormBorderStyle.FixedDialog;
   ClientSize = Z(420, 306);
   ShowInTaskbar = false; MinimizeBox = false; MaximizeBox = false;
   Controls.Add(new Label {
    Text = L.Text("stats.explain"), Location = P(18, 14), Size = Z(384, 58)
   });

   total = Row("stats.total", "statsTotal", 83, true);
   typos = Row("stats.typo", "statsTypos", 117, false);
   layouts = Row("stats.layout", "statsLayouts", 151, false);
   capitals = Row("stats.caps", "statsCapitals", 185, false);
   undone = Row("stats.undo", "statsUndone", 219, false);
   reset = new Button {
    Name = "statsReset", Text = L.Text("stats.reset"), Location = P(18, 258), Size = Z(196, 34), TabIndex = 0
   };
   var close = new Button {
    Name = "statsClose", Text = L.Text("exceptions.close"), Location = P(280, 258), Size = Z(122, 34),
    TabIndex = 1, DialogResult = DialogResult.Cancel
   };
   CancelButton = close;
   reset.Click += (sender, args) => { stats.Reset(); RefreshCounts(); };
   Controls.Add(reset); Controls.Add(close);
   ManagementDialogScale.Style(this, close, reset);
   RefreshCounts();
  }

  Label Row(string key, string name, int y, bool bold) {
   var caption = new Label { Text = L.Text(key), Location = P(18, y), Size = Z(248, 30) };
   var value = new Label {
    Name = name, Location = P(272, y), Size = Z(130, 30),
    TextAlign = ContentAlignment.TopRight, AccessibleName = caption.Text,
    Font = new Font(Font, bold ? FontStyle.Bold : FontStyle.Regular)
   };
   if (bold) caption.Font = new Font(Font, FontStyle.Bold);
   Controls.Add(caption); Controls.Add(value);
   return value;
  }

  void RefreshCounts() {
   CultureInfo culture = CultureInfo.GetCultureInfo(L.Current);
   total.Text = stats.Total.ToString("N0", culture);
   typos.Text = stats.Typos.ToString("N0", culture);
   layouts.Text = stats.Layouts.ToString("N0", culture);
   capitals.Text = stats.Capitals.ToString("N0", culture);
   undone.Text = stats.Undone.ToString("N0", culture);
   reset.Enabled = stats.Total != 0;
  }
 }
}
