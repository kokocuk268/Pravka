using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Pravka {
 enum ExcludedAppAddResult { Added, Duplicate, Invalid, AlreadyProtected, SaveFailed }

 // Only explicitly entered process names are stored. No running-process log,
 // executable paths or keyboard content are ever written by this store.
 sealed class ExcludedAppsStore {
  static readonly HashSet<string> Defaults = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
   "cmd", "conhost", "powershell", "pwsh", "windowsterminal", "mintty", "wsl", "bash",
   "devenv", "code", "idea64", "studio64", "rider64", "pycharm64", "webstorm64", "clion64",
   "regedit", "taskmgr", "credentialuibroker", "keepass", "keepassxc", "1password", "bitwarden"
  };

  readonly object gate = new object();
  readonly HashSet<string> saved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  readonly string path;
  public bool LoadFailed { get; private set; }

  internal ExcludedAppsStore(string path) {
   this.path = path;
   try {
    foreach (string line in File.ReadAllLines(path, new UTF8Encoding(false, true))) {
     if (String.IsNullOrWhiteSpace(line)) continue;
     string name = NormalizeProcessName(line);
     if (name == null) { LoadFailed = true; break; }
     if (!Defaults.Contains(name)) saved.Add(name);
    }
   }
   catch (FileNotFoundException) { }
   catch (DirectoryNotFoundException) { }
   catch (IOException) { LoadFailed = true; }
   catch (UnauthorizedAccessException) { LoadFailed = true; }
   catch (System.Security.SecurityException) { LoadFailed = true; }
   catch (DecoderFallbackException) { LoadFailed = true; }
  }

  // Process.ProcessName is already extension-less. Stored names are canonical
  // process names; user input may optionally end in .exe.
  static string NormalizeProcessName(string value) {
   if (String.IsNullOrWhiteSpace(value)) return null;
   string name = value.Trim();
   if (name.Length > 250 || name == "." || name == ".." ||
       name.EndsWith(".", StringComparison.Ordinal) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
       name.Any(Char.IsControl)) return null;
   return name.ToLowerInvariant();
  }

  static string NormalizeInput(string value) {
   if (String.IsNullOrWhiteSpace(value)) return null;
   string name = value.Trim();
   if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
   return NormalizeProcessName(name);
  }

  internal static bool IsDefaultBlocked(string processName) {
   return processName != null && Defaults.Contains(processName);
  }

  // If a user's exclusion file is unreadable or malformed, fail closed. No
  // correction may go into an application the user could have excluded.
  internal bool IsBlocked(string processName) {
   if (LoadFailed || String.IsNullOrEmpty(processName) || IsDefaultBlocked(processName)) return true;
   lock (gate) return saved.Contains(processName);
  }

  internal string[] SavedApps() {
   lock (gate) return saved.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
  }

  internal ExcludedAppAddResult Add(string input) {
   string name = NormalizeInput(input);
   if (name == null) return ExcludedAppAddResult.Invalid;
   if (Defaults.Contains(name)) return ExcludedAppAddResult.AlreadyProtected;
   if (LoadFailed) return ExcludedAppAddResult.SaveFailed;
   lock (gate) {
    if (saved.Contains(name)) return ExcludedAppAddResult.Duplicate;
    var updated = new HashSet<string>(saved, StringComparer.OrdinalIgnoreCase);
    updated.Add(name);
    if (!TrySave(updated)) return ExcludedAppAddResult.SaveFailed;
    saved.Add(name);
    return ExcludedAppAddResult.Added;
   }
  }

  internal bool Remove(string processName) {
   string name = NormalizeProcessName(processName);
   if (name == null || LoadFailed || Defaults.Contains(name)) return false;
   lock (gate) {
    if (!saved.Contains(name)) return false;
    var updated = new HashSet<string>(saved, StringComparer.OrdinalIgnoreCase);
    updated.Remove(name);
    if (!TrySave(updated)) return false;
    saved.Remove(name);
    return true;
   }
  }

  bool TrySave(HashSet<string> names) {
   string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
   try {
    File.WriteAllLines(temporary, names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase), new UTF8Encoding(false));
    if (File.Exists(path)) File.Replace(temporary, path, null);
    else File.Move(temporary, path);
    return true;
   }
   catch (IOException) { return false; }
   catch (UnauthorizedAccessException) { return false; }
   catch (System.Security.SecurityException) { return false; }
   finally {
    try { if (File.Exists(temporary)) File.Delete(temporary); }
    catch (IOException) { }
    catch (UnauthorizedAccessException) { }
    catch (System.Security.SecurityException) { }
   }
  }
 }
}
