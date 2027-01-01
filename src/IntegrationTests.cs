using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;

namespace Pravka {
 static class IntegrationTests {
  sealed class Harness : Form {
   readonly string root;
   readonly RichTextBox editor;
   readonly TextBox generic;
   readonly TextBox dummy, password, readOnly;
   ExcludedAppsStore exclusions;
   string exclusionPath, exceptionPath;
   readonly List<string> lines = new List<string>();
   Controller controller;
   int failed;

   public Harness(string applicationRoot) {
    root = applicationRoot;
    Text = "Pravka integration test";
    FormBorderStyle = FormBorderStyle.None;
    ShowInTaskbar = false;
    TopMost = true;
    StartPosition = FormStartPosition.Manual;
    Location = new Point(40, 40);
    ClientSize = new Size(240, 190);
    Opacity = 0.08;
    dummy = new TextBox { Location = new Point(2, 2), Size = new Size(20, 20) };
    editor = new RichTextBox { Location = new Point(25, 2), Size = new Size(200, 80) };
    generic = new TextBox { Location = new Point(25, 88), Size = new Size(200, 40) };
    password = new TextBox { Location = new Point(25, 130), Size = new Size(200, 25), UseSystemPasswordChar = true };
    readOnly = new TextBox { Location = new Point(25, 157), Size = new Size(200, 25), ReadOnly = true, Text = "read only" };
    Controls.Add(dummy); Controls.Add(editor); Controls.Add(generic); Controls.Add(password); Controls.Add(readOnly);
    Shown += (s, e) => BeginInvoke((Action)RunScenarios);
   }

   void Check(string name, bool ok, string details) {
    if (!ok) failed++;
    lines.Add((ok ? "PASS" : "FAIL") + " | " + name + (String.IsNullOrEmpty(details) ? "" : " | " + details));
   }

   void Pump() { Application.DoEvents(); }

   bool WaitForLanguage(ushort language) {
    DateTime limit = DateTime.UtcNow.AddSeconds(1);
    while (DateTime.UtcNow < limit) {
     Pump();
     if (Native.CurrentLanguage(Handle) == language) return true;
     Thread.Sleep(10);
    }
    return Native.CurrentLanguage(Handle) == language;
   }

   bool WaitForGenericFocus(IntPtr expected) {
    // The Windows accessibility provider may not announce a new text field
    // immediately after a native focus change. Verify the provider is ready
    // before synthetic typing; real input is still fail-closed when uncertain.
    DateTime deadline = DateTime.UtcNow.AddSeconds(2);
    while (DateTime.UtcNow < deadline) {
     var probe = Task.Run(() => {
      try {
       var element = AutomationElement.FocusedElement;
       return element != null && element.Current.HasKeyboardFocus && !element.Current.IsPassword
        && element.Current.NativeWindowHandle == expected.ToInt32();
      } catch { return false; }
     });
     while (!probe.IsCompleted && DateTime.UtcNow < deadline) { Pump(); Thread.Sleep(10); }
     if (probe.IsCompleted && probe.Result) return true;
     Pump(); Thread.Sleep(20);
    }
    return false;
   }

   void RequireTestFocus() {
    if (Native.GetForegroundWindow() != Handle)
     throw new InvalidOperationException("Integration test stopped: test window is not foreground.");
   }

   void Key(ushort value) {
    RequireTestFocus();
    if (!Native.SendPhysicalKey(value)) throw new Exception("SendInput failed for VK " + value);
    Pump();
   }

   void ChordAltShift() {
    RequireTestFocus();
    Native.SendPhysicalKeyEvent(0x12, false); Pump();
    Native.SendPhysicalKeyEvent(0x10, false); Pump();
    Native.SendPhysicalKeyEvent(0x10, true); Pump();
    Native.SendPhysicalKeyEvent(0x12, true); Pump();
   }

   void SelectAllAndDelete() {
    RequireTestFocus();
    Native.SendPhysicalKeyEvent(0x11, false); Pump();
    try { Key(0x41); }
    finally { Native.SendPhysicalKeyEvent(0x11, true); Pump(); }
    Key(0x08); Pump();
   }

   void TypePhysical(string keys) {
    foreach (char value in keys) Key((ushort)Char.ToUpperInvariant(value));
    Key(0x20);
   }

   void SelectLanguage(ushort language) {
    Native.RequestKeyboardLanguage(Handle, language); Pump();
   }

   void RunScenarios() {
    bool caps = (Native.GetKeyState(0x14) & 1) != 0;
    try {
     Activate(); BringToFront(); Native.SetForegroundWindow(Handle); dummy.Focus(); Pump();
     exclusionPath = Path.Combine(Path.GetTempPath(), "pravka-integration-exclusions-" + Guid.NewGuid().ToString("N") + ".txt");
     exclusions = new ExcludedAppsStore(exclusionPath);
     exceptionPath = Path.Combine(Path.GetTempPath(), "pravka-integration-exceptions-" + Guid.NewGuid().ToString("N") + ".txt");
     controller = new Controller(this, new Engine(root, exceptionPath), exclusions, true);

     Activate(); BringToFront(); editor.Focus(); Native.FocusForTest(Handle, editor.Handle); Pump();
     Check("test field has keyboard focus", Native.GetForegroundWindow() == Handle && Native.Focus(Handle) == editor.Handle,
      "foreground=" + Native.GetForegroundWindow() + ", form=" + Handle + ", focus=" + Native.Focus(Handle));

     RequireTestFocus();
     if (caps) Key(0x14);
     controller.ResetState(); editor.Clear(); SelectLanguage(0x0409); editor.Focus(); Pump();
     TypePhysical("ghbdtn"); Pump();
     Check("ghbdtn is replaced", editor.Text == "привет ", editor.Text);
     Check("ghbdtn switches layout to RU", WaitForLanguage(0x0419), Native.CurrentLanguage(Handle).ToString("x4"));

     controller.ResetState(); editor.Clear();
     dummy.Focus(); Pump(); editor.Focus();
     // Reproduce the real failure: an input-language hotkey and a late focus
     // notification immediately before the first word.
     ChordAltShift(); SelectLanguage(0x0409);
     controller.TestFocusNotification();
     TypePhysical("xnj");
     Pump();
     Check("first word after focus and Alt+Shift", editor.Text == "что ", editor.Text);
     Check("layout switched to RU", WaitForLanguage(0x0419), Native.CurrentLanguage(Handle).ToString("x4"));

     TypePhysical("ltkftim"); Pump();
     Check("next physical word uses RU layout", editor.Text == "что делаешь ", editor.Text);

     controller.ResetState(); editor.Clear(); SelectLanguage(0x0419); editor.Focus(); Pump();
     TypePhysical("hello"); Pump();
     Check("reverse layout correction", editor.Text == "hello ", editor.Text);
     Check("layout switched to EN", WaitForLanguage(0x0409), Native.CurrentLanguage(Handle).ToString("x4"));

     controller.ResetState(); editor.Clear(); SelectLanguage(0x0409); editor.Focus(); Pump();
     TypePhysical("wrold"); Pump();
     Check("English typo is replaced", editor.Text == "world ", editor.Text);
     Check("typo keeps EN layout", Native.CurrentLanguage(Handle) == 0x0409, Native.CurrentLanguage(Handle).ToString("x4"));
     Check("successful corrections counted by kind", controller.Statistics.Layouts == 3 && controller.Statistics.Typos == 1 && controller.Corrections == 4 && controller.Statistics.Undone == 0, "");

     SelectAllAndDelete();
     Check("Ctrl+A Backspace clears instead of undoing", editor.Text == "", editor.Text);
     TypePhysical("xnj"); Pump();
     Check("word still corrects after Ctrl+A Backspace", editor.Text == "что ", editor.Text);
     Check("layout still switches after Ctrl+A Backspace", WaitForLanguage(0x0419), Native.CurrentLanguage(Handle).ToString("x4"));

     controller.ResetState(); generic.Text = ""; SelectLanguage(0x0409);
     generic.Focus(); Native.FocusForTest(Handle, generic.Handle); Pump();
     Native.GenericForTest = generic.Handle;
     Check("accessibility provider confirms generic test focus", WaitForGenericFocus(generic.Handle), "");
     TypePhysical("ghbdtn"); Pump();
     Check("generic accessibility field is replaced", generic.Text == "привет ", generic.Text + " | status=" + controller.Status+" | diagnostic="+controller.IntegrationDiagnostic);
     Check("generic field switches layout to RU", WaitForLanguage(0x0419), Native.CurrentLanguage(Handle).ToString("x4"));
     Native.GenericForTest = IntPtr.Zero;

     editor.Clear(); SelectLanguage(0x0409);
     editor.Focus(); Native.FocusForTest(Handle, editor.Handle); Pump();
     int beforePause = controller.Corrections;
     controller.Enabled = false; controller.ResetState();
     TypePhysical("ghbdtn"); Pump();
     Check("disabled controller passes text unchanged", editor.Text == "ghbdtn " && controller.Corrections == beforePause,
      editor.Text + " | corrections=" + controller.Corrections + "/" + beforePause);
     editor.Clear(); SelectLanguage(0x0409);
     Key(0x47); Key(0x48); Key(0x42); // Partial word typed while paused.
     controller.Enabled = true; controller.ResetState(true);
     Key(0x44); Key(0x54); Key(0x4E); Key(0x20); Pump();
     Check("resuming does not replace a partial word", editor.Text == "ghbdtn " && controller.Corrections == beforePause,
      editor.Text + " | corrections=" + controller.Corrections + "/" + beforePause);
     TypePhysical("ghbdtn"); Pump();
     Check("next complete word corrects after resume", editor.Text == "ghbdtn привет " && controller.Corrections == beforePause + 1,
      editor.Text + " | corrections=" + controller.Corrections + "/" + beforePause);

     int beforeProtected = controller.Corrections;
     controller.ResetState(); password.Clear(); SelectLanguage(0x0409);
     password.Focus(); Native.FocusForTest(Handle, password.Handle); Pump();
     TypePhysical("ghbdtn"); Pump();
     Check("password field is never autocorrected", password.Text == "ghbdtn " && controller.Corrections == beforeProtected, "");
     Check("password field keeps original keyboard layout", Native.CurrentLanguage(Handle) == 0x0409, "");
     password.Clear();
     controller.ResetState(); readOnly.Focus(); Native.FocusForTest(Handle, readOnly.Handle); Pump();
     TypePhysical("ghbdtn"); Pump();
     Check("read-only field is never autocorrected", readOnly.Text == "read only" && controller.Corrections == beforeProtected, "");

     const string app = "pravka"; // Logical identity of this harness only.
     Check("custom exclusion saved", exclusions.Add(app) == ExcludedAppAddResult.Added, "");
     controller.ResetState(); editor.Clear(); SelectLanguage(0x0409); editor.Focus(); Native.FocusForTest(Handle,editor.Handle); Pump();
     TypePhysical("ghbdtn"); Pump();
     Check("custom excluded app remains unchanged", editor.Text == "ghbdtn " && controller.Corrections == beforeProtected, editor.Text);
     Check("custom exclusion removed", exclusions.Remove(app), "");
     controller.ResetState(); editor.Clear(); SelectLanguage(0x0409);
     Thread.Sleep(2100); Pump(); TypePhysical("ghbdtn"); Pump();
     Check("typing after idle and removing exclusion still corrects", editor.Text == "привет " && controller.Corrections == beforeProtected+1, editor.Text);
     int applied = controller.Corrections;
     Key(0x08); Pump();
     Check("successful undo counted separately", editor.Text == "ghbdtn " && controller.Statistics.Undone == 1 && controller.Corrections == applied, editor.Text);
     controller.Statistics.Reset();
     Check("reset clears counters without changing application state", controller.Enabled && controller.Corrections == 0 && controller.Statistics.Undone == 0, "");
     controller.ResetState(); editor.Clear(); SelectLanguage(0x0409); TypePhysical("becuase"); Pump();
     Check("new correction counted after stats reset", editor.Text == "because " && controller.Statistics.Typos == 1 && controller.Corrections == 1, editor.Text);
    }
    catch (Exception error) {
     failed++; lines.Add("FAIL | integration exception | " + error);
    }
    finally {
     if (caps != ((Native.GetKeyState(0x14) & 1) != 0)) try { Key(0x14); } catch { }
     Native.GenericForTest = IntPtr.Zero;
     if (controller != null) { controller.Dispose(); controller = null; }
     if (exclusionPath != null) try { File.Delete(exclusionPath); } catch { }
     if (exceptionPath != null) try { File.Delete(exceptionPath); } catch { }
     lines.Add("Failed: " + failed);
     Close();
    }
   }

   public int Failed { get { return failed; } }
   public string[] Report { get { return lines.ToArray(); } }
  }

  public static int Run(string root, string output) {
   var harness = new Harness(root);
   Application.Run(harness);
   File.WriteAllLines(output, harness.Report, Encoding.UTF8);
   return harness.Failed == 0 ? 0 : 1;
  }
 }
}
