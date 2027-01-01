using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace Pravka {
 public sealed class Decision {
  public string Text, Suggestion, Kind;
  public Decision(string text, string kind, string suggestion) { Text = text; Kind = kind; Suggestion = suggestion; }
 }

 public sealed class Engine {
  struct WordEntry {
   public readonly string Text; public readonly long Frequency;
   public WordEntry(string text, long frequency) { Text = text; Frequency = frequency; }
  }
  sealed class Candidate {
   public string Text; public long Frequency; public int Distance, Order; public double Score;
  }

  // Frequency words are recognized directly by the trie; retain only extras.
  readonly HashSet<string> recognized = new HashSet<string>(StringComparer.Ordinal);
  readonly WordEntry[] entries;
  readonly CandidateIndex index;
  // Only bounded transient fuzzy results keyed by an ephemeral keyed digest,
  // not raw typed fragments or a persisted history; every Check still validates
  // the current toggles, user exceptions, recognition and casing before lookup.
  const int CacheCapacity = 256;
  readonly Dictionary<string,Candidate[]> cache = new Dictionary<string,Candidate[]>(StringComparer.Ordinal);
  readonly Queue<string> cacheOrder = new Queue<string>();
  readonly object cacheGate = new object();
  readonly byte[] cacheSecret = CreateCacheSecret();
  readonly Dictionary<string,string> known = new Dictionary<string,string>(StringComparer.Ordinal);
  readonly ExceptionStore exceptions;
  readonly int dictionaryCount;
  public int Count { get { return dictionaryCount; } }

  public Engine(string root) : this(root, Path.Combine(root, "exceptions.txt")) { }

  internal Engine(string root, string exceptionPath) {
   exceptions = new ExceptionStore(exceptionPath);
   var words = new Dictionary<string,long>(StringComparer.Ordinal);
   DictionaryData.Load(root,
    (word, frequency) => words[word] = frequency,
    word => { if (!words.ContainsKey(word)) recognized.Add(word); },
    (word, replacement) => known[word] = replacement);
   dictionaryCount = words.Count + recognized.Count;
   entries = words.Select(item => new WordEntry(item.Key, item.Value)).ToArray();
   index = new CandidateIndex(entries.Select(item => item.Text).ToArray());
  }

  public bool Ignore(string input) { return exceptions.Remember(input); }
  internal ExceptionAddResult AddException(string input) { return exceptions.Add(input); }
  internal void IgnoreForSession(string input) { exceptions.IgnoreForSession(input); }
  internal string[] SavedExceptions() { return exceptions.SavedWords(); }
  internal bool RemoveException(string word) { return exceptions.Remove(word); }

  internal static bool Cyrillic(char value) { return value >= 'а' && value <= 'я' || value == 'ё'; }

  public static string Flip(string input) {
   const string en = "`qwertyuiop[]asdfghjkl;'zxcvbnm,.";
   const string ru = "ёйцукенгшщзхъфывапролджэячсмитьбю";
   var result = new StringBuilder(input.Length);
   foreach (char original in input) {
    char lower = Char.ToLowerInvariant(original), output;
    int index = en.IndexOf(lower);
    if (index >= 0) output = ru[index];
    else {
     index = ru.IndexOf(lower);
     if (index < 0) return input;
     output = en[index];
    }
    result.Append(Char.IsUpper(original) ? Char.ToUpperInvariant(output) : output);
   }
   return result.ToString();
  }

  static string MatchCase(string input, string output) {
   if (input.All(Char.IsUpper)) return output.ToUpperInvariant();
   if (Char.IsUpper(input[0])) return Char.ToUpperInvariant(output[0]) + output.Substring(1);
   return output;
  }

  long Frequency(string value) { int id = index.FindExact(value); return id < 0 ? 0 : entries[id].Frequency; }
  bool Recognized(string value) { return recognized.Contains(value) || index.FindExact(value) >= 0; }

  static readonly string[] RussianRows = { "йцукенгшщзхъ", "фывапролджэ", "ячсмитьбю" };
  static readonly string[] EnglishRows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
  static bool Neighbours(char a, char b) {
   string[] rows = Cyrillic(a) ? RussianRows : EnglishRows;
   int ar = -1, br = -1, ac = 0, bc = 0;
   for (int row = 0; row < rows.Length; row++) {
    int column = rows[row].IndexOf(a); if (column >= 0) { ar = row; ac = column; }
    column = rows[row].IndexOf(b); if (column >= 0) { br = row; bc = column; }
   }
   return ar >= 0 && br >= 0 && Math.Abs(ar - br) <= 1 && Math.Abs(ac - bc) <= 1;
  }

  static double TypingBoost(string input, string candidate) {
   if (input.Length == candidate.Length) {
    int first = -1, differences = 0;
    for (int i = 0; i < input.Length; i++) if (input[i] != candidate[i]) { if (first < 0) first = i; differences++; }
    if (differences == 1 && Neighbours(input[first], candidate[first])) return 2.8;
    if (differences == 2 && first + 1 < input.Length
     && input[first] == candidate[first + 1] && input[first + 1] == candidate[first]) return 4.0;
   }
   if (input.Length == candidate.Length + 1) {
    for (int i = 1; i < input.Length; i++) if (input[i] == input[i - 1] && input.Remove(i, 1) == candidate) return 2.5;
   }
   return 1.0;
  }

  // Keep the original ranking distance as a final check on indexed candidates.
  internal static int Distance(string a, string b, int limit, int[] older, int[] previous, int[] current) {
   if (Math.Abs(a.Length - b.Length) > limit) return limit + 1;
   int n = b.Length;
   for (int j = 0; j <= n; j++) previous[j] = j;
   for (int i = 1; i <= a.Length; i++) {
    current[0] = i;
    int from = Math.Max(1, i - limit), to = Math.Min(n, i + limit), rowBest = limit + 1;
    for (int j = 1; j < from; j++) current[j] = limit + 1;
    for (int j = from; j <= to; j++) {
     int value = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
     if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
      value = Math.Min(value, older[j - 2] + 1);
     current[j] = value; if (value < rowBest) rowBest = value;
    }
    for (int j = to + 1; j <= n; j++) current[j] = limit + 1;
    if (rowBest > limit) return limit + 1;
    int[] swap = older; older = previous; previous = current; current = swap;
   }
   return previous[n];
  }

  static byte[] CreateCacheSecret() {
   byte[] key = new byte[32];
   using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(key);
   return key;
  }

  string CacheKey(string input) {
   using (var mac = new HMACSHA256(cacheSecret)) return Convert.ToBase64String(mac.ComputeHash(Encoding.Unicode.GetBytes(input)));
  }

  Candidate[] Nearby(string input, int limit) {
   string key = limit == 2 ? CacheKey(input) : null;
   Candidate[] cached;
   if (limit == 2) lock (cacheGate) if (cache.TryGetValue(key, out cached)) return cached;
   var best = new List<Candidate>(4);
   int capacity = input.Length + limit + 2;
   int[] older = new int[capacity], previous = new int[capacity], current = new int[capacity];
   index.Visit(input, limit, order => {
    WordEntry entry = entries[order];
    int distance = Distance(input, entry.Text, limit, older, previous, current);
    if (distance == 0 || distance > limit) return;
    double score = entry.Frequency * TypingBoost(input, entry.Text) / (distance == 1 ? 1.0 : 7.0);
    // Previous bucket traversal was by length, then dictionary insertion order.
    // Use that exact order on equal scores instead of the trie's traversal order.
    int position = 0;
    while (position < best.Count) {
     Candidate other = best[position];
     if (score > other.Score || (score == other.Score &&
      (entry.Text.Length < other.Text.Length || (entry.Text.Length == other.Text.Length && order < other.Order)))) break;
     position++;
    }
    if (position >= 3) return;
    best.Insert(position, new Candidate { Text = entry.Text, Frequency = entry.Frequency, Distance = distance, Score = score, Order = order });
    if (best.Count > 3) best.RemoveAt(3);
   });
   Candidate[] result = best.ToArray();
   if (limit == 2) lock (cacheGate) {
    if (cache.TryGetValue(key, out cached)) return cached;
    if (cache.Count == CacheCapacity) cache.Remove(cacheOrder.Dequeue());
    cache.Add(key, result); cacheOrder.Enqueue(key);
   }
   return result;
  }

  public Decision Check(string input, bool spelling, bool layout) {
   var unchanged = new Decision(input, "none", null);
   if (String.IsNullOrEmpty(input) || input.Length < 3 || input.Length > 32 || !input.All(Char.IsLetter)) return unchanged;
   string word = input.ToLowerInvariant();
   if (exceptions.Contains(word)) return unchanged;
   if (word.Any(Cyrillic) && word.Any(c => c >= 'a' && c <= 'z')) return unchanged;

   if (spelling && input.Length > 2 && Char.IsUpper(input[0]) && Char.IsUpper(input[1])
    && input.Skip(2).All(Char.IsLower)) {
    string fixedCaps = Char.ToUpperInvariant(word[0]) + word.Substring(1);
    if (Recognized(word)) return new Decision(fixedCaps, "caps", null);
   }
   if (input.Skip(1).Any(Char.IsUpper) && !input.All(Char.IsUpper)) return unchanged;

   string replacement;
   if (spelling && known.TryGetValue(word, out replacement))
    return new Decision(MatchCase(input, replacement), "typo", null);
   if (Recognized(word)) return unchanged;

   string flipped = Flip(word);
   long flippedFrequency = flipped == word ? 0 : Frequency(flipped);
   if (layout && flippedFrequency >= (word.Length <= 3 ? 5000 : 300))
    return new Decision(MatchCase(input, flipped), "layout", null);

   // Short words are highly ambiguous without sentence context. They are only
   // corrected through the reviewed correction table; fuzzy matching starts at 6.
   if (!spelling || word.Length < 6 || input.All(Char.IsUpper)) return unchanged;
   Candidate[] candidates = Nearby(word, word.Length >= 5 ? 2 : 1);
   if (candidates.Length == 0) return unchanged;
   Candidate first = candidates[0];
   double second = candidates.Length > 1 ? candidates[1].Score : 0;
   bool keepsNegation = !(word.StartsWith("не") || word.StartsWith("ни"))
    || first.Text.StartsWith(word.Substring(0, 2));
   // Automatic changes need a recognizable physical typing pattern: a nearby
   // key, a transposition, a doubled letter, or one omitted letter. Other close
   // dictionary matches stay suggestions because they are often valid names or
   // a different inflection that cannot be resolved without sentence context.
   // Missing-letter guesses are substantially more ambiguous in English
   // (for example, one input can be one deletion away from several tenses).
   // Keep them automatic only for Russian and leave English ambiguity as a hint.
   bool omittedLetter = Cyrillic(word[0]) && first.Distance == 1 && first.Text.Length == word.Length + 1;
   bool clearTypingPattern = TypingBoost(word, first.Text) > 1.0 || omittedLetter;
   double requiredLead = omittedLetter ? 20.0 : 2.8;
   bool confident = keepsNegation && clearTypingPattern && (first.Distance == 1
    ? first.Score >= 1400 && (second == 0 || first.Score >= second * requiredLead)
    : first.Score >= 3500 && (second == 0 || first.Score >= second * 5.0));
   if (confident) return new Decision(MatchCase(input, first.Text), "typo", null);
   return new Decision(input, "none", MatchCase(input, first.Text));
  }
 }
}
