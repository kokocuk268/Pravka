using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using L = Pravka.Localization;

namespace Pravka {
 public sealed class Controller : IDisposable {
  readonly Form ui;
  readonly Engine engine;
  readonly ExcludedAppsStore excludedApps;
  readonly IntPtr integrationWindow;
  readonly Native.Hook keyProc, mouseProc;
  readonly Native.WinEvent focusProc;
  readonly System.Windows.Forms.Timer probeTimer, fallbackTimer, feedbackTimer;
  // WinEvents drive probes; a cheap watchdog only refreshes on a changed
  // native target or when the background snapshot is old.
  const int ProbeDelayMs = 100, FallbackMs = 2000, IdleRefreshMs = 12000;
  bool disposed, pendingProbe;
  volatile bool probing;
  int probeGeneration;
  IntPtr observedWindow, observedFocus;
  DateTime lastProbeStarted;
  IntPtr keyHook, mouseHook, focusHook, foregroundHook;
  readonly WordBuffer buffer = new WordBuffer();
  bool shiftHeld;
  DateTime importantUntil;
  Permit permit;
  Undo undo;

  public bool Enabled = true, Spelling = true, Layout = true;
  internal readonly SessionStatistics Statistics = new SessionStatistics();
  public int Corrections { get { return Statistics.Total; } }
  internal string IntegrationDiagnostic;
  internal bool ExclusionsUnavailable { get { return excludedApps != null && excludedApps.LoadFailed; } }
  Func<string> statusMessage = () => L.Text("status.checking");
  Func<string> feedbackMessage;
  public string Status {
   get {
    if (!Enabled) return L.Text("status.paused");
    if (ExclusionsUnavailable) return L.Text("status.exclusionsUnavailable");
    return feedbackMessage != null && DateTime.UtcNow < importantUntil ? feedbackMessage() : statusMessage();
   }
  }
  public Action<string> Suggest;
  public Action Changed;

  sealed class Permit { public IntPtr Window, Focus; public DateTime Time; public string App; public int[] ElementId; public bool ViaUiAutomation; }
  sealed class Undo { public string Before, After, Delimiter; public Permit Target; public IntPtr LayoutBefore; public bool ChangedLayout; }

  public Controller(Form form, Engine correctionEngine) : this(form, correctionEngine, null) { }

  internal Controller(Form form, Engine correctionEngine, ExcludedAppsStore exclusions) : this(form, correctionEngine, exclusions, false) { }

  // The integration harness uses a process name blocked by a running production
  // Pravka instance. Only the harness window may be processed by that controller.
  internal Controller(Form form, Engine correctionEngine, ExcludedAppsStore exclusions, bool integrationTest) {
   ui = form; engine = correctionEngine; excludedApps = exclusions;
   integrationWindow = integrationTest ? form.Handle : IntPtr.Zero;
   keyProc = Keys; mouseProc = Mouse; focusProc = FocusEvent;
   probeTimer = new System.Windows.Forms.Timer { Interval = ProbeDelayMs };
   probeTimer.Tick += (s, e) => { probeTimer.Stop(); Probe(); };
   fallbackTimer = new System.Windows.Forms.Timer { Interval = FallbackMs };
   fallbackTimer.Tick += (s, e) => CheckFallback();
   feedbackTimer = new System.Windows.Forms.Timer { Interval = 2000 };
   feedbackTimer.Tick += (s, e) => {
    feedbackTimer.Stop();
    if (DateTime.UtcNow < importantUntil) { feedbackTimer.Start(); return; }
    feedbackMessage = null;
    NotifyChanged();
   };
   keyHook = Native.SetWindowsHookEx(13, keyProc, Native.GetModuleHandle(null), 0);
   mouseHook = Native.SetWindowsHookEx(14, mouseProc, Native.GetModuleHandle(null), 0);
   focusHook = Native.SetWinEventHook(0x8005, 0x8005, IntPtr.Zero, focusProc, 0, 0, 0);
   foregroundHook = Native.SetWinEventHook(3, 3, IntPtr.Zero, focusProc, 0, 0, 0);
   if (keyHook == IntPtr.Zero || mouseHook == IntPtr.Zero)
    throw new Exception(L.Text("error.hook", Marshal.GetLastWin32Error()));
   fallbackTimer.Start(); QueueProbe();
  }

  void Reset(bool clearUndo = true) { buffer.Reset(); if (clearUndo) undo = null; }
  public void ResetState(bool skipCurrentFragment = false) {
   Reset(); InvalidatePermit();
   feedbackMessage = null;
   feedbackTimer.Stop();
   // Resuming in the middle of a word must not autocorrect only its suffix.
   if (skipCurrentFragment && Enabled) {
    IntPtr window = Native.GetForegroundWindow();
    buffer.MarkUnknownEdit(window, Native.Focus(window));
   }
   if (Enabled) { fallbackTimer.Start(); QueueProbe(); }
   else { fallbackTimer.Stop(); probeTimer.Stop(); pendingProbe = false; }
  }

  void NotifyChanged() { if (Changed != null) Changed(); }

  void Feedback(Func<string> message) {
   feedbackMessage = message;
   importantUntil = DateTime.UtcNow.AddSeconds(2);
   feedbackTimer.Stop(); feedbackTimer.Start();
   NotifyChanged();
  }

  void InvalidatePermit() { permit = null; probeGeneration++; }

  void QueueProbe() {
   if (disposed || !Enabled) return;
   pendingProbe = true;
   // Coalesce bursts of focus/mouse notifications and never launch overlapping UIA calls.
   if (!probing && !probeTimer.Enabled) probeTimer.Start();
  }

  void CheckFallback() {
   if (disposed || !Enabled) return;
   IntPtr window = Native.GetForegroundWindow(), focus = Native.Focus(window);
   if (window != observedWindow || focus != observedFocus) {
    InvalidatePermit(); buffer.FocusNotification(); QueueProbe();
   }
   else if (DateTime.UtcNow - lastProbeStarted >= TimeSpan.FromMilliseconds(IdleRefreshMs)) QueueProbe();
  }

  void FocusEvent(IntPtr h, uint e, IntPtr w, int o, int c, uint t, uint time) {
   // Browser fields can share a native HWND. A genuine same-target focus
   // notification while typing may be a password-to-text or text-to-text
   // transition. Do not repair a partial word from the previous element.
   if (e == 0x8005 && w != IntPtr.Zero && buffer.Length > 0) {
    IntPtr window = Native.GetForegroundWindow(), focus = Native.Focus(window);
    if (window == observedWindow && focus == observedFocus && !Native.IsNativeEdit(focus))
     buffer.SuppressSameTarget(window,focus);
   }
   InvalidatePermit(); buffer.FocusNotification(); QueueProbe();
  }
  internal void TestFocusNotification() { FocusEvent(IntPtr.Zero, 0, IntPtr.Zero, 0, 0, 0, 0); }
  IntPtr Mouse(int n, IntPtr w, IntPtr l) {
   if (n >= 0 && (w.ToInt32() == 0x201 || w.ToInt32() == 0x204 || w.ToInt32() == 0x207 || w.ToInt32() == 0x20A)) {
    InvalidatePermit(); Reset(); QueueProbe();
   }
   return Native.CallNextHookEx(mouseHook, n, w, l);
  }

  bool SameTarget(Permit value, IntPtr window, IntPtr focus) {
   return Enabled && value != null && DateTime.UtcNow - value.Time < TimeSpan.FromSeconds(1)
    && window == value.Window && focus == value.Focus;
  }

  // Check actual editability, not merely the foreground HWND. Browser focus
  // can move between controls sharing one native handle, so writes and undo
  // always revalidate the active UIA element instead of trusting a cached permit.
  Permit InspectTarget(IntPtr window, IntPtr focus, out Func<string> status) {
   status = () => L.Text("status.unsupported");
   if (ExclusionsUnavailable) { status = () => L.Text("status.exclusionsUnavailable"); return null; }
   if (window == IntPtr.Zero || focus == IntPtr.Zero || (integrationWindow != IntPtr.Zero && window != integrationWindow)) return null;
   try {
    uint id; Native.GetWindowThreadProcessId(window, out id);
    string app;
    using (Process process = Process.GetProcessById((int)id)) app = process.ProcessName.ToLowerInvariant();
    if (integrationWindow != IntPtr.Zero) { using (Process own = Process.GetCurrentProcess()) if (id != own.Id) return null; app = "pravka"; }
    if (excludedApps != null ? excludedApps.IsBlocked(app) : ExcludedAppsStore.IsDefaultBlocked(app)) {
     status = () => L.Text("status.blocked", app); return null;
    }
    bool safe = false, viaUiAutomation = false;
    int[] elementId = null;
    if (Native.IsRichEdit(focus)) {
     const int Password = 0x20, ReadOnly = 0x800, Disabled = 0x08000000;
     int style = Native.GetWindowLong(focus, -16);
     if ((style & (Password | ReadOnly | Disabled)) != 0) {
      status = () => L.Text("status.waiting", Friendly(app)); return null;
     }
     safe = true;
    }
    if (!safe) {
     viaUiAutomation = true;
     AutomationElement element = AutomationElement.FocusedElement;
     if (integrationWindow != IntPtr.Zero) IntegrationDiagnostic = element == null ? "UIA element null" : String.Format("pid={0}/{1}; enabled={2}; focus={3}; password={4}; type={5}", element.Current.ProcessId,id,element.Current.IsEnabled,element.Current.HasKeyboardFocus,element.Current.IsPassword,element.Current.ControlType.ProgrammaticName);
     if (element != null && element.Current.ProcessId == id && element.Current.IsEnabled && element.Current.HasKeyboardFocus && !element.Current.IsPassword) {
      var type = element.Current.ControlType;
      safe = type == ControlType.Edit || type == ControlType.Document;
      object pattern;
      if (element.TryGetCurrentPattern(ValuePattern.Pattern, out pattern) && ((ValuePattern)pattern).Current.IsReadOnly) safe = false;
      if (safe) {
       // Some providers do not offer a stable runtime ID. They may still
       // support correction, but not a safely identified undo.
       try { elementId = element.GetRuntimeId(); } catch { }
      }
     }
    }
    if (safe && Native.GetForegroundWindow() == window && Native.Focus(window) == focus) {
     status = () => L.Text("status.active", Friendly(app));
     return new Permit { Window = window, Focus = focus, Time = DateTime.UtcNow, App = app, ElementId = elementId, ViaUiAutomation = viaUiAutomation };
    }
    status = () => L.Text("status.waiting", Friendly(app));
   } catch (Exception error) { if (integrationWindow != IntPtr.Zero) IntegrationDiagnostic = error.ToString(); status = () => L.Text("status.unsafe"); }
   return null;
  }

  Permit ImmediateTarget(IntPtr window, IntPtr focus) {
   if (!Enabled) return null;
   probeGeneration++;
   observedWindow = window; observedFocus = focus;
   lastProbeStarted = DateTime.UtcNow;
   Func<string> status;
   Permit result = InspectTarget(window, focus, out status);
   permit = result;
   string previous = statusMessage();
   statusMessage = status;
   if (previous != statusMessage()) NotifyChanged();
   return result;
  }

  static bool SameEdit(Permit before, Permit after) {
   if (before == null || after == null || before.Window != after.Window || before.Focus != after.Focus || before.App != after.App) return false;
   // Non-native controls can share an HWND, so Backspace must only undo
   // inside the same UI Automation element that received the correction.
   if (!before.ViaUiAutomation && !after.ViaUiAutomation) return true;
   return before.ViaUiAutomation && after.ViaUiAutomation && before.ElementId != null && after.ElementId != null
    && System.Linq.Enumerable.SequenceEqual(before.ElementId, after.ElementId);
  }

  void Probe() {
   if (disposed || !Enabled || !pendingProbe || probing) return;
   pendingProbe = false;
   probing = true;
   IntPtr window = Native.GetForegroundWindow(), focus = Native.Focus(window);
   observedWindow = window; observedFocus = focus;
   lastProbeStarted = DateTime.UtcNow;
   int generation = probeGeneration;
   Task.Run(() => {
    Func<string> status;
    Permit result = InspectTarget(window, focus, out status);
    try {
     if (!ui.IsDisposed) ui.BeginInvoke((Action)(() => {
      probing = false;
      if (disposed) return;
      if (Enabled && generation == probeGeneration &&
       Native.GetForegroundWindow() == window && Native.Focus(window) == focus) {
       permit = result;
       statusMessage = status;
       NotifyChanged();
      }
      else if (Enabled && (Native.GetForegroundWindow() != window || Native.Focus(window) != focus)) pendingProbe = true;
      if (pendingProbe) QueueProbe();
     }));
     else probing = false;
    } catch { probing = false; }
   });
  }

  static string Friendly(string app) {
   if (app == "notepad") return L.Text("app.notepad");
   if (app == "pravka") return L.Text("app.test");
   if (app == "chrome") return "Chrome";
   if (app == "msedge") return "Edge";
   if (app == "telegram") return "Telegram";
   if (app == "winword") return "Word";
   return app;
  }

  IntPtr Keys(int n, IntPtr message, IntPtr data) {
   if (n < 0) return Native.CallNextHookEx(keyHook, n, message, data);
   var key = (Native.Kbd)Marshal.PtrToStructure(data, typeof(Native.Kbd));
   if (key.extra.ToUInt64() == Native.Mark) return Native.CallNextHookEx(keyHook, n, message, data);
   bool down = message.ToInt32() == 0x100 || message.ToInt32() == 0x104;
   if (key.vk == 16 || key.vk == 160 || key.vk == 161) {
    shiftHeld = down;
    if (down && (Native.Down(0x11) || Native.Down(0x12))) Reset();
    return Native.CallNextHookEx(keyHook, n, message, data);
   }
   if (!down) return Native.CallNextHookEx(keyHook, n, message, data);

   try {
    // When paused, pass all input through and retain no partial word or undo state.
    if (!Enabled) { Reset(); return Native.CallNextHookEx(keyHook, n, message, data); }
    IntPtr window = Native.GetForegroundWindow(), focus = Native.Focus(window);
    if (integrationWindow != IntPtr.Zero && window != integrationWindow) { Reset(); return Native.CallNextHookEx(keyHook, n, message, data); }
    bool modifierKey = key.vk == 17 || key.vk == 162 || key.vk == 163 || key.vk == 18 || key.vk == 164 || key.vk == 165 || key.vk == 91 || key.vk == 92;
    if (modifierKey) {
     if ((key.vk == 17 || key.vk == 162 || key.vk == 163 || key.vk == 18 || key.vk == 164 || key.vk == 165) && Native.Down(0x10)) Reset();
     return Native.CallNextHookEx(keyHook, n, message, data);
    }
    if (Native.Modifiers()) {
     // A shortcut such as Ctrl+A starts a different edit operation. Keeping the
     // previous replacement here made the following Backspace undo an old word
     // and permanently add it to exceptions instead of deleting the selection.
     undo = null;
     // Alt+Shift/Ctrl+Shift contain only modifier keys. Win+Space is also a
     // layout gesture and must not cause the next word to be skipped.
     if (key.vk == 0x20 && (Native.Down(0x5B) || Native.Down(0x5C))) Reset();
     else buffer.MarkShortcut(window, focus);
     return Native.CallNextHookEx(keyHook, n, message, data);
    }

    if (key.vk == 8) {
     if (undo != null && Enabled && undo.Target.Window == window && undo.Target.Focus == focus && !Native.Down(16)
      && SameEdit(undo.Target, ImmediateTarget(window, focus))) {
      var value = undo; undo = null; Reset(false);
      if (Native.ReplaceBeforeCaret(window, focus, value.After.Length + value.Delimiter.Length, value.Before + value.Delimiter)) {
       if (value.ChangedLayout && value.LayoutBefore != IntPtr.Zero) Native.RequestKeyboardLayout(window, value.LayoutBefore);
       Statistics.RecordUndo();
       bool saved = engine.Ignore(value.Before);
       Feedback(() => L.Text(saved ? "status.undo_saved" : "status.undo_session"));
       return new IntPtr(1);
      }
     }
     undo = null;
     buffer.Backspace(window, focus);
     return Native.CallNextHookEx(keyHook, n, message, data);
    }

    char character;
    bool hasCharacter = Native.TryCharacter(key, window, shiftHeld, out character);
    if (hasCharacter && Char.IsLetter(character)) {
     // Refresh while the user is typing rather than polling every 120 ms in the tray.
     if (!SameTarget(permit, window, focus) && DateTime.UtcNow - lastProbeStarted >= TimeSpan.FromSeconds(1)) QueueProbe();
     undo = null;
     buffer.PushLetter(character, window, focus);
     return Native.CallNextHookEx(keyHook, n, message, data);
    }

    bool delimiter = hasCharacter && (Char.IsWhiteSpace(character) || ".,!?;:…)]}".IndexOf(character) >= 0);
    if (delimiter) {
     bool blocked; string input = buffer.Take(window, focus, out blocked), ending = character.ToString();
     undo = null;
     // Empty, suppressed, or too-short tokens cannot be corrected; skip UIA entirely.
     if (blocked || input.Length < 3) return Native.CallNextHookEx(keyHook, n, message, data);
     // Validate before passing a token to the engine: a browser password field
     // may share the same HWND as the previously permitted text field.
     Permit target = ImmediateTarget(window, focus);
     if (target != null) {
      var decision = engine.Check(input, Spelling, Layout);
      if (decision.Text == input && decision.Suggestion == null)
       return Native.CallNextHookEx(keyHook, n, message, data);
      IntPtr layoutBefore = Native.CurrentKeyboardLayout(window);
      bool replaced = CorrectionFlow.Apply(decision, input, ending,
       (remove, replacement) => Native.ReplaceBeforeCaret(window, focus, remove, replacement),
       language => Native.RequestKeyboardLanguage(window, language));
      if (replaced) {
       undo = new Undo { Before = input, After = decision.Text, Delimiter = ending, Target = target,
        LayoutBefore = layoutBefore, ChangedLayout = decision.Kind == "layout" };
       Statistics.RecordApplied(decision.Kind); Feedback(() => L.Text("status.corrected", input, decision.Text));
       return new IntPtr(1);
      }
      if (decision.Suggestion != null && Suggest != null) Suggest(decision.Suggestion);
     }
     return Native.CallNextHookEx(keyHook, n, message, data);
    }

    undo = null;
    if (key.vk == 13 || key.vk == 9) Reset(); else buffer.MarkUnknownEdit(window, focus);
   } catch { Reset(); }
   return Native.CallNextHookEx(keyHook, n, message, data);
  }

  public void Dispose() {
   disposed = true;
   probeTimer.Stop(); probeTimer.Dispose();
   fallbackTimer.Stop(); fallbackTimer.Dispose();
   feedbackTimer.Stop(); feedbackTimer.Dispose();
   Native.UnhookWindowsHookEx(keyHook); Native.UnhookWindowsHookEx(mouseHook);
   Native.UnhookWinEvent(focusHook); Native.UnhookWinEvent(foregroundHook);
   Reset(); permit = null;
  }
 }
}
