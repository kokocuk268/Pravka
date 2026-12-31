using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Pravka {
 static class ExceptionStoreTests {
  internal static void Run(Action<string,bool,string> state) {
   string folder = Path.Combine(Path.GetTempPath(), "pravka-exceptions-test-" + Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(folder);
   string path = Path.Combine(folder, "exceptions.txt");
   try {
    File.WriteAllLines(path, new[] { "  ПрВиЕт  ", "ПРВИЕТ", "wrold", "not-a-word", "" }, Encoding.UTF8);
    var store = new ExceptionStore(path);
    state("exceptions normalize and deduplicate existing words", store.SavedWords().SequenceEqual(new[] { "wrold", "првиет" }), "");
    store.IgnoreForSession("temporary");
    state("session exceptions are not listed or persisted",
     store.Contains("TEMPORARY") && !store.SavedWords().Contains("temporary") && !new ExceptionStore(path).Contains("temporary"), "");
    state("exceptions remember one normalized word", store.Remember("  BECUASE  ") && store.Remember("becuase")
     && new ExceptionStore(path).SavedWords().SequenceEqual(new[] { "becuase", "wrold", "првиет" }), "");
    state("invalid exception does not change file", !store.Remember("abc123") && !store.Remember("  ")
     && !store.Remove("missing") && store.SavedWords().Length == 3, "");
    store.IgnoreForSession("wrold");
    state("removing one saved word restores checking immediately and after restart",
     store.Remove("WROLD") && !store.Contains("wrold") && store.Contains("temporary")
     && new ExceptionStore(path).SavedWords().SequenceEqual(new[] { "becuase", "првиет" }), "");
    byte[] before = File.ReadAllBytes(path);
    using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) {
     bool remembered = store.Remember("failedsave");
     bool removed = store.Remove("becuase");
     state("failed writes preserve saved exceptions and immediate undo", !remembered && !removed
      && store.Contains("failedsave") && !store.SavedWords().Contains("failedsave") && store.Contains("becuase"), "");
    }
    state("failed writes preserve previous file and clean temporary files",
     before.SequenceEqual(File.ReadAllBytes(path)) && Directory.GetFiles(folder).Length == 1, "");
    state("exceptions remain writable after failure", store.Remove("becuase") && store.Remove("првиет")
     && new ExceptionStore(path).SavedWords().Length == 0, "");
    var fresh = new ExceptionStore(Path.Combine(folder, "fresh.txt"));
    state("first exception creates persistent file", fresh.Remember("first")
     && new ExceptionStore(Path.Combine(folder, "fresh.txt")).Contains("first"), "");
   }
   catch (Exception error) { state("exceptions fixture", false, error.ToString()); }
   finally {
    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
    Directory.Delete(folder);
   }
  }
 }
}
