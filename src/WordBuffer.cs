using System;

namespace Pravka {
 // Keeps only the current word. Native focus changes use the HWND pair;
 // ambiguous logical focus changes within one generic HWND suppress a fragment.
 internal sealed class WordBuffer {
  readonly char[] text = new char[32];
  int length;
  IntPtr window, focus;
  bool skip, shortcut;

  public int Length { get { return length; } }

  public void Reset() {
   if (length > 0) Array.Clear(text, 0, length);
   length = 0; window = IntPtr.Zero; focus = IntPtr.Zero;
   skip = false; shortcut = false;
  }

  public void FocusNotification() {
   // Deliberately empty. WinEvent callbacks can arrive after the first physical
   // key. PushLetter/Take compare the actual HWND pair synchronously instead.
  }

  internal void SuppressSameTarget(IntPtr currentWindow, IntPtr currentFocus) {
   if (length > 0 && Same(currentWindow,currentFocus)) MarkUnknownEdit(currentWindow,currentFocus);
  }

  bool Same(IntPtr currentWindow, IntPtr currentFocus) {
   return window == currentWindow && focus == currentFocus;
  }

  void Start(IntPtr currentWindow, IntPtr currentFocus) {
   window = currentWindow; focus = currentFocus;
  }

  public void MarkShortcut(IntPtr currentWindow, IntPtr currentFocus) {
   Reset(); Start(currentWindow, currentFocus); skip = true; shortcut = true;
  }

  public void MarkUnknownEdit(IntPtr currentWindow, IntPtr currentFocus) {
   Reset(); Start(currentWindow, currentFocus); skip = true;
  }

  public void PushLetter(char value, IntPtr currentWindow, IntPtr currentFocus) {
   if ((length > 0 || skip) && !Same(currentWindow, currentFocus)) Reset();
   if (skip) return;
   if (length == 0) Start(currentWindow, currentFocus);
   if (length < text.Length) text[length++] = value;
   else MarkUnknownEdit(currentWindow, currentFocus);
  }

  public void Backspace(IntPtr currentWindow, IntPtr currentFocus) {
   if ((length > 0 || skip) && !Same(currentWindow, currentFocus)) Reset();
   if (length > 0) text[--length] = '\0';
   else if (shortcut) { skip = false; shortcut = false; Start(currentWindow, currentFocus); }
   else MarkUnknownEdit(currentWindow, currentFocus);
  }

  public string Take(IntPtr currentWindow, IntPtr currentFocus, out bool blocked) {
   bool same = length == 0 || Same(currentWindow, currentFocus);
   string result = same && length != 0 ? new string(text, 0, length) : "";
   blocked = skip || !same;
   Reset();
   return result;
  }
 }
}
