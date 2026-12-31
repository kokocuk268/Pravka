using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Pravka {
 static class EngineOptimizationTests {
  internal static void Run(Action<string,bool,string> state) {
   // Exhaustively compare the trie against the original bounded pairwise
   // distance over all short words in a small alphabet, for each limit.
   var words = new List<string>();
   Expand(words, String.Empty, "abc", 6);
   Expand(words, String.Empty, "абв", 5);
   string[] dictionary = words.ToArray();
   var index = new CandidateIndex(dictionary);
   state("compact trie exact lookup returns original IDs", dictionary.Select((word, i) => index.FindExact(word) == i).All(value => value) && index.FindExact("not-in-test") == -1, "");
   bool exact = true;
   string mismatch = "";
   int queries = 0;
   foreach (string input in dictionary) {
    if (input.Length < 4) continue;
    for (int limit = 1; limit <= 2; limit++) {
     var actual = new HashSet<int>();
     index.Visit(input, limit, i => actual.Add(i));
     var expected = new HashSet<int>();
     int[] older = new int[input.Length + limit + 2], previous = new int[older.Length], current = new int[older.Length];
     for (int i = 0; i < dictionary.Length; i++) {
      string entry = dictionary[i];
      if (Engine.Cyrillic(input[0]) == Engine.Cyrillic(entry[0])
       && Engine.Distance(input, entry, limit, older, previous, current) <= limit) expected.Add(i);
     }
     // The trie may be conservative if the old band cutoff rejects a match;
     // every legacy candidate must be returned and final ranking rechecks it.
     if (!expected.IsSubsetOf(actual)) {
      exact = false;
      mismatch = input + ", limit=" + limit;
      break;
     }
     queries++;
    }
    if (!exact) break;
   }
   state("candidate trie contains every legacy match", exact, exact ? "queries=" + queries : mismatch);

   string folder = Path.Combine(Path.GetTempPath(), "pravka-index-test-" + Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(Path.Combine(folder, "data"));
   try {
    File.WriteAllText(Path.Combine(folder, "data", "en_50k.txt"), "computer 50000\n", Encoding.UTF8);
    File.WriteAllText(Path.Combine(folder, "data", "ru_50k.txt"), "компьютер 50000\n", Encoding.UTF8);
    var engine = new Engine(folder);
    Decision first = engine.Check("compuetr", true, true);
    Decision upper = engine.Check("Compuetr", true, true);
    state("cache preserves output casing and returns independent decisions",
     first.Text == "computer" && upper.Text == "Computer" && !Object.ReferenceEquals(first, upper), "");
    first.Text = "modified";
    state("cache does not retain mutable decisions", engine.Check("compuetr", true, true).Text == "computer", "");
    state("cached fuzzy result obeys current spelling toggle", engine.Check("compuetr", false, true).Text == "compuetr", "");
    state("cached fuzzy result obeys saved exception", engine.Ignore("compuetr") && engine.Check("compuetr", true, true).Text == "compuetr", "");
    state("removing saved exception restores cached fuzzy correction",
     engine.RemoveException("compuetr") && engine.Check("compuetr", true, true).Text == "computer", "");
    engine.IgnoreForSession("compuetr");
    state("cached fuzzy result obeys session exception", engine.Check("compuetr", true, true).Text == "compuetr", "");
   }
   catch (Exception error) { state("candidate cache fixture", false, error.ToString()); }
   finally {
    File.Delete(Path.Combine(folder, "data", "en_50k.txt"));
    File.Delete(Path.Combine(folder, "data", "ru_50k.txt"));
    File.Delete(Path.Combine(folder, "exceptions.txt"));
    Directory.Delete(Path.Combine(folder, "data"));
    Directory.Delete(folder);
   }
  }

  static void Expand(List<string> words, string prefix, string alphabet, int depth) {
   if (prefix.Length >= 3) words.Add(prefix);
   if (prefix.Length >= depth) return;
   foreach (char letter in alphabet) Expand(words, prefix + letter, alphabet, depth);
  }
 }
}
