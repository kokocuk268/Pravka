using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 static class Program {
  [STAThread]
  static int Main(string[] args) {
   string root = AppDomain.CurrentDomain.BaseDirectory;
   if (args.Length > 0 && args[0] == "--self-test")
    return Tests.Run(root, args.Length > 1 ? args[1] : Path.Combine(root, "tests.txt"));
   if (args.Length > 0 && args[0] == "--quality-test")
    return QualityTests.Run(root, args.Length > 1 ? args[1] : Path.Combine(root, "quality-tests.txt"));
   if (args.Length > 0 && args[0] == "--integration-test") {
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    return IntegrationTests.Run(args.Length > 2 ? args[2] : root, args.Length > 1 ? args[1] : Path.Combine(root, "integration-tests.txt"));
   }
   if (args.Length > 0 && args[0] == "--localization-test") {
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    return LocalizationTests.Run(args.Length > 1 ? args[1] : Path.Combine(root, "localization-tests.txt"));
   }
   if (args.Length > 0 && args[0] == "--render-ui") {
    string output = args.Length > 1 ? args[1] : Path.Combine(root, "ui-preview.png");
    try {
     Application.EnableVisualStyles();
     Application.SetCompatibleTextRenderingDefault(false);
     string page = args.Length > 2 ? args[2] : "home";
     string language = args.Length > 3 ? args[3] : null;
     Form preview;
     if (page == "statistics") {
      L.SetLanguage(language);
      var samples = new SessionStatistics();
      for (int i = 0; i < 12; i++) samples.RecordApplied("typo");
      for (int i = 0; i < 7; i++) samples.RecordApplied("layout");
      for (int i = 0; i < 3; i++) samples.RecordApplied("caps");
      samples.RecordUndo();
      preview = new SessionStatisticsDialog(samples);
     } else preview = new MainForm(root, false, true, language);
     using (var form = preview) {
     form.ShowInTaskbar = false; form.StartPosition = FormStartPosition.Manual;
     form.Location = new Point(-3000, -3000); form.Opacity = 0.02;
     form.Show(); form.Refresh(); Application.DoEvents();
     var main = form as MainForm;
     if (main != null) main.ShowPreviewPage(page);
     form.Refresh(); Application.DoEvents(); Thread.Sleep(100); Application.DoEvents();
      using (var bitmap = new Bitmap(form.Width, form.Height)) {
       form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
       bitmap.Save(output, ImageFormat.Png);
      }
      form.Close();
     }
     return 0;
    }
    catch (Exception error) { File.WriteAllText(output + ".error.txt", error.ToString()); return 1; }
   }

   L.SetLanguage(L.ReadLanguage(Path.Combine(root, "settings.txt")));
   bool fresh;
   using (var mutex = new Mutex(true, "Local\\Pravka", out fresh)) {
    if (!fresh) {
     MessageBox.Show(L.Text("error.already"), L.Text("app.name"));
     return 0;
    }
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    try {
     bool background = Array.IndexOf(args, "--background") >= 0;
     Application.Run(new MainForm(root, background)); return 0;
    }
    catch (Exception error) {
     MessageBox.Show(L.Text("error.start", error.Message), L.Text("app.name"));
     return 1;
    }
   }
  }
 }
}
