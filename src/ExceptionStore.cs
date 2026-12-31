using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Pravka {
 enum ExceptionAddResult { Added, Duplicate, Invalid, SaveFailed }
 sealed class ExceptionStore {
  readonly object gate = new object();
  readonly HashSet<string> saved = new HashSet<string>(StringComparer.Ordinal);
  readonly HashSet<string> session = new HashSet<string>(StringComparer.Ordinal);
  readonly string path;

  internal ExceptionStore(string path) {
   this.path = path;
   if (!File.Exists(path)) return;
   foreach (string line in File.ReadAllLines(path, Encoding.UTF8)) {
    string word = Normalize(line);
    if (word != null) saved.Add(word);
   }
  }

  static string Normalize(string input) {
   if (String.IsNullOrWhiteSpace(input)) return null;
   string word = input.Trim().ToLowerInvariant();
   return word.All(Char.IsLetter) ? word : null;
  }

  internal bool Contains(string input) {
   string word = Normalize(input);
   lock (gate) return word != null && (saved.Contains(word) || session.Contains(word));
  }

  internal string[] SavedWords() {
   lock (gate) return saved.OrderBy(word => word, StringComparer.Ordinal).ToArray();
  }

  internal void IgnoreForSession(string input) {
   string word = Normalize(input);
   if (word != null) lock (gate) session.Add(word);
  }

  // Manual additions are explicit persistent changes, not temporary undo state.
  // Never claim success or change this session if the file cannot be saved.
  internal ExceptionAddResult Add(string input) {
   string word = Normalize(input);
   if (word == null || word.Length < 3 || word.Length > 32) return ExceptionAddResult.Invalid;
   lock (gate) {
    if (saved.Contains(word)) return ExceptionAddResult.Duplicate;
    var updated = new HashSet<string>(saved, StringComparer.Ordinal);
    updated.Add(word);
    if (!TrySave(updated)) return ExceptionAddResult.SaveFailed;
    saved.Add(word);
    session.Remove(word);
    return ExceptionAddResult.Added;
   }
  }

  internal bool Remember(string input) {
   string word = Normalize(input);
   if (word == null) return false;
   lock (gate) {
    if (saved.Contains(word)) return true;
    var updated = new HashSet<string>(saved, StringComparer.Ordinal);
    updated.Add(word);
    if (!TrySave(updated)) {
     // Keep the immediate undo respected even when the disk is unavailable.
     session.Add(word);
     return false;
    }
    saved.Add(word);
    return true;
   }
  }

  internal bool Remove(string input) {
   string word = Normalize(input);
   if (word == null) return false;
   lock (gate) {
    if (!saved.Contains(word)) return false;
    var updated = new HashSet<string>(saved, StringComparer.Ordinal);
    updated.Remove(word);
    if (!TrySave(updated)) return false;
    saved.Remove(word);
    session.Remove(word);
    return true;
   }
  }

  // Write into the same directory, then replace atomically. Failed saves never
  // truncate the previous file or change the in-memory persistent set.
  bool TrySave(HashSet<string> words) {
   string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
   try {
    File.WriteAllLines(temporary, words.OrderBy(word => word, StringComparer.Ordinal), Encoding.UTF8);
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
