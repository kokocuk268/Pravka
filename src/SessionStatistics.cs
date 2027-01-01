using System;

namespace Pravka {
 // Counts only successful edits. Nothing is serialized and no word, application
 // name or other input is retained. The controller and dialog share the UI thread.
 internal sealed class SessionStatistics {
  internal int Typos { get; private set; }
  internal int Layouts { get; private set; }
  internal int Capitals { get; private set; }
  internal int Undone { get; private set; }
  internal int Total { get { return Typos + Layouts + Capitals; } }

  internal void RecordApplied(string kind) {
   if (Total == Int32.MaxValue) return;
   switch (kind) {
    case "typo": Typos++; break;
    case "layout": Layouts++; break;
    case "caps": Capitals++; break;
   }
  }

  internal void RecordUndo() {
   if (Undone < Total) Undone++;
  }

  internal void Reset() { Typos = Layouts = Capitals = Undone = 0; }

  internal static void Test(Action<string,bool,string> check) {
   var stats = new SessionStatistics();
   check("session counters start empty", stats.Total == 0 && stats.Undone == 0, "");
   stats.RecordApplied("typo"); stats.RecordApplied("layout"); stats.RecordApplied("caps"); stats.RecordApplied("typo");
   check("session counts distinguish correction kinds", stats.Total == 4 && stats.Typos == 2 && stats.Layouts == 1 && stats.Capitals == 1, "");
   stats.RecordApplied("none"); stats.RecordApplied(null);
   check("unchanged or unknown decisions do not count", stats.Total == 4, "");
   stats.RecordUndo(); check("undo is separate from applied count", stats.Total == 4 && stats.Undone == 1, "");
   stats.Reset(); stats.RecordUndo();
   check("reset clears all categories, and undo cannot exceed total", stats.Total == 0 && stats.Undone == 0 && stats.Typos == 0 && stats.Layouts == 0 && stats.Capitals == 0, "");
   stats.RecordApplied("layout"); stats.RecordUndo(); stats.RecordUndo();
   check("new session count resumes after reset", stats.Total == 1 && stats.Layouts == 1 && stats.Undone == 1, "");
  }
 }
}
