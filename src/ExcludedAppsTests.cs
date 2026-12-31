using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Pravka {
 static class ExcludedAppsTests {
  internal static void Run(Action<string,bool,string> check) {
   string folder = Path.Combine(Path.GetTempPath(), "pravka-excluded-apps-" + Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(folder);
   string path = Path.Combine(folder, "excluded-apps.txt");
   try {
    var store = new ExcludedAppsStore(path);
    check("default app protections stay in force without a local file",
     !store.LoadFailed && store.SavedApps().Length == 0 &&
      new[] { "cmd", "conhost", "powershell", "pwsh", "windowsterminal", "mintty", "wsl", "bash",
       "devenv", "code", "idea64", "studio64", "rider64", "pycharm64", "webstorm64", "clion64",
       "regedit", "taskmgr", "credentialuibroker", "keepass", "keepassxc", "1password", "bitwarden" }
       .All(name => store.IsBlocked(name) && ExcludedAppsStore.IsDefaultBlocked(name))
      && !store.IsBlocked("notepad"), "");
    check("default safeguards cannot be removed or stored as a removable exclusion",
     store.Add(" CODE.exe ") == ExcludedAppAddResult.AlreadyProtected &&
      !store.Remove("code") && store.IsBlocked("CODE") && !File.Exists(path), "");
    check("custom app blocks immediately, survives restart, and matches case-insensitively",
     store.Add("  ExCeL.ExE ") == ExcludedAppAddResult.Added && store.IsBlocked("excel")
      && !store.IsBlocked("excelhelper") && !store.IsBlocked("notepad")
      && new ExcludedAppsStore(path).IsBlocked("EXCEL"), "");
    check("names may contain spaces and Unicode; only explicit names are saved",
     store.Add("Мой Редактор.EXE") == ExcludedAppAddResult.Added
      && store.IsBlocked("МОЙ РЕДАКТОР")
      && new ExcludedAppsStore(path).SavedApps().SequenceEqual(new[] { "excel", "мой редактор" }), "");
    byte[] before = File.ReadAllBytes(path);
    check("duplicate and invalid application names do not rewrite the list",
     store.Add("excel") == ExcludedAppAddResult.Duplicate
      && store.Add("") == ExcludedAppAddResult.Invalid
      && store.Add(".exe") == ExcludedAppAddResult.Invalid
      && store.Add("..") == ExcludedAppAddResult.Invalid
      && store.Add(@"C:\Tools\MyApp.exe") == ExcludedAppAddResult.Invalid
      && store.Add("folder/app") == ExcludedAppAddResult.Invalid
      && store.Add("bad:name") == ExcludedAppAddResult.Invalid
      && store.Add("two\nlines") == ExcludedAppAddResult.Invalid
      && store.Add(new string('a', 251)) == ExcludedAppAddResult.Invalid
      && before.SequenceEqual(File.ReadAllBytes(path)), "");
    using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) {
     check("failed app add and removal leave both live and persistent state unchanged",
      store.Add("newapp.exe") == ExcludedAppAddResult.SaveFailed && !store.IsBlocked("newapp")
       && !store.Remove("excel") && store.IsBlocked("excel"), "");
     var inaccessible = new ExcludedAppsStore(path);
     check("unreadable exclusion file fails closed without allowing destructive changes",
      inaccessible.LoadFailed && inaccessible.IsBlocked("notepad")
       && inaccessible.Add("newapp") == ExcludedAppAddResult.SaveFailed
       && !inaccessible.Remove("excel"), "");
    }
    check("failed app writes preserve exact file bytes and remove temporary files",
     before.SequenceEqual(File.ReadAllBytes(path)) && Directory.GetFiles(folder).Length == 1, "");
    check("removing custom exclusion allows correction immediately and after restart",
     store.Remove("EXCEL") && !store.IsBlocked("excel") && store.IsBlocked("code")
      && !new ExcludedAppsStore(path).IsBlocked("excel"), "");
    check("double executable extension remains a distinct canonical process name",
     store.Add("sample.exe.exe") == ExcludedAppAddResult.Added
      && store.IsBlocked("sample.exe") && !store.IsBlocked("sample")
      && new ExcludedAppsStore(path).IsBlocked("sample.exe")
      && store.Remove("sample.exe"), "");
    File.WriteAllLines(path, new[] { "editor", @"C:\bad\app.exe" }, new UTF8Encoding(false));
    var malformed = new ExcludedAppsStore(path);
    check("malformed file fails closed rather than losing existing user protections",
     malformed.LoadFailed && malformed.IsBlocked("notepad") && malformed.IsBlocked("editor")
      && !malformed.Remove("editor"), "");
   }
   catch (Exception error) { check("excluded app fixture", false, error.ToString()); }
   finally {
    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
    Directory.Delete(folder);
   }
  }
 }
}
