using System;

namespace Pravka {
 // A compact immutable prefix trie. One flat dynamic-programming buffer per
 // query shares prefix work across dictionary words; no approximate prefilter.
 sealed class CandidateIndex {
  struct Node {
   internal int Child, Sibling, Terminal;
   internal char Letter;
  }
  readonly Node[] nodes;

  internal CandidateIndex(string[] words) {
   int[] ordered = new int[words.Length];
   for (int i = 0; i < ordered.Length; i++) ordered[i] = i;
   Array.Sort(ordered, (a, b) => StringComparer.Ordinal.Compare(words[a], words[b]));
   // Count the exact size first, avoiding large transient growable arrays and
   // a second copy of the complete trie on the large-object heap.
   string previous = String.Empty;
   int count = 1, maxLength = 0;
   foreach (int i in ordered) {
    string word = words[i];
    if (word.Length < 3) continue;
    count += word.Length - CommonPrefix(previous, word);
    maxLength = Math.Max(maxLength, word.Length);
    previous = word;
   }
   nodes = new Node[count];
   int[] path = new int[maxLength + 1];
   previous = String.Empty;
   int next = 1;
   foreach (int i in ordered) {
    string word = words[i];
    if (word.Length < 3) continue;
    int prefix = CommonPrefix(previous, word);
    for (int j = prefix; j < word.Length; j++) {
     int parent = path[j], id = next++;
     nodes[id] = new Node { Letter = word[j], Sibling = nodes[parent].Child };
     nodes[parent].Child = id;
     path[j + 1] = id;
    }
    nodes[path[word.Length]].Terminal = i + 1;
    previous = word;
   }
  }

  static int CommonPrefix(string a, string b) {
   int prefix = 0;
   while (prefix < a.Length && prefix < b.Length && a[prefix] == b[prefix]) prefix++;
   return prefix;
  }

  internal int FindExact(string input) {
   int parent = 0;
   foreach (char letter in input) {
    int child = nodes[parent].Child;
    while (child != 0 && nodes[child].Letter != letter) child = nodes[child].Sibling;
    if (child == 0) return -1;
    parent = child;
   }
   return nodes[parent].Terminal - 1;
  }

  internal void Visit(string input, int limit, Action<int> found) {
   int width = input.Length + 1, maxDepth = input.Length + limit;
   int[] rows = new int[width * (maxDepth + 1)];
   for (int j = 0; j < width; j++) rows[j] = j;
   bool cyrillic = Engine.Cyrillic(input[0]);
   for (int child = nodes[0].Child; child != 0; child = nodes[child].Sibling)
    if (Engine.Cyrillic(nodes[child].Letter) == cyrillic)
     Traverse(child, 1, '\0', input, limit, width, maxDepth, rows, found);
  }

  // Banded optimal string alignment (restricted Damerau-Levenshtein), with
  // substitution, insertion, deletion and adjacent transposition. A prefix
  // with no row value within the limit cannot reach a valid terminal.
  void Traverse(int id, int depth, char parent, string input, int limit, int width, int maxDepth, int[] rows, Action<int> found) {
   Node node = nodes[id];
   int n = input.Length, row = depth * width, prior = row - width;
   int from = Math.Max(1, depth - limit), to = Math.Min(n, depth + limit);
   int outside = limit + 1;
   rows[row] = depth;
   if (from > 1) rows[row + from - 1] = outside;
   if (to < n) rows[row + to + 1] = outside;
   int best = Math.Min(depth, outside);
   for (int j = from; j <= to; j++) {
    int value = Math.Min(Math.Min(rows[prior + j] + 1, rows[row + j - 1] + 1),
     rows[prior + j - 1] + (node.Letter == input[j - 1] ? 0 : 1));
    if (depth > 1 && j > 1 && node.Letter == input[j - 2] && parent == input[j - 1])
     value = Math.Min(value, rows[prior - width + j - 2] + 1);
    rows[row + j] = value;
    if (value < best) best = value;
   }
   if (best > limit) return;
   if (node.Terminal != 0 && n >= from && n <= to && rows[row + n] <= limit) found(node.Terminal - 1);
   if (depth >= maxDepth) return;
   for (int child = node.Child; child != 0; child = nodes[child].Sibling)
    Traverse(child, depth + 1, node.Letter, input, limit, width, maxDepth, rows, found);
  }
 }
}
