using System;
using System.Drawing;
using System.Collections.Generic;
using L = Pravka.Localization;
using System.IO;
using System.Windows.Forms;

namespace Pravka {
 sealed class MainForm : Form {
  const string Version = "0.4.4";
  readonly string config;
  readonly float scale;
  readonly Toggle master, spelling, layout;
  readonly Toggle settingsMaster, settingsSpelling, settingsLayout;
  readonly Label status, count, counter, placeholder;
  readonly NavButton homeNav, settingsNav, aboutNav;
  readonly Panel homePage, settingsPage, aboutPage;
  readonly Timer uiTimer;
  readonly ComboBox languageBox;
  readonly List<Action> localized = new List<Action>();
  readonly TimedPause timedPause = new TimedPause();
  ToolStripMenuItem timedPauseMenu, resumeMenu;
  Controller controller;
  NotifyIcon tray;
  Hint hint;
  bool quitting, syncing, managingDialog;

  int U(int value) { return Math.Max(1, (int)Math.Round(value * scale)); }
  Point P(int x, int y) { return new Point(U(x), U(y)); }
  Size Z(int width, int height) { return new Size(U(width), U(height)); }

  Label TextLabel(string text, float size, Color color, FontStyle style, int x, int y, int width, int height) {
   return new Label {
    Text = text, AutoSize = false, Location = P(x, y), Size = Z(width, height),
    ForeColor = color, BackColor = Color.Transparent, Font = new Font("Segoe UI", size, style)
   };
  }

  void Bind(Action update) { localized.Add(update); update(); }

  void BindText(Control control, string key, params object[] args) {
   Bind(() => {
    control.Text = L.Text(key, args);
    control.AccessibleName = control.Text; control.Invalidate();
   });
  }

  Label LocalLabel(string key, float size, Color color, FontStyle style, int x, int y, int width, int height, params object[] args) {
   var label = TextLabel("", size, color, style, x, y, width, height);
   BindText(label, key, args);
   return label;
  }

  void BindToggle(Toggle toggle, string titleKey, string noteKey) {
   Bind(() => toggle.SetLabels(L.Text(titleKey), L.Text(noteKey)));
  }

  ToolStripMenuItem LocalMenu(ToolStripItemCollection items, string key, EventHandler click, params object[] args) {
   var item = new ToolStripMenuItem();
   Bind(() => item.Text = L.Text(key, args));
   if (click != null) item.Click += click;
   items.Add(item);
   return item;
  }

  public MainForm(string root, bool startHidden) : this(root, startHidden, false) { }

  internal MainForm(string root, bool startHidden, bool preview, string previewLanguage = null) {
   config = Path.Combine(root, "settings.txt");
   L.SetLanguage(previewLanguage ?? L.ReadLanguage(config));
   AutoScaleMode = AutoScaleMode.None;
   Font = new Font("Segoe UI", 9F);
   using (Graphics graphics = CreateGraphics()) scale = Math.Max(1F, graphics.DpiX / 96F);

   Bind(() => Text = L.Text("app.name"));
   ForeColor = Palette.Text;
   BackColor = Palette.Window;
   FormBorderStyle = FormBorderStyle.FixedSingle;
   ClientSize = Z(580, 480);
   StartPosition = FormStartPosition.CenterScreen;
   MaximizeBox = false;
   MinimumSize = Size;
   MaximumSize = Size;
   try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { Icon = SystemIcons.Application; }

   var sidebar = new Panel { Location = P(0, 0), Size = Z(100, 480), BackColor = Palette.Sidebar };
   var main = new SoftPanel { Location = P(100, 0), Size = Z(480, 480) };
   Controls.Add(sidebar); Controls.Add(main);

   var sideLogo = new LogoControl { Location = P(29, 17), Size = Z(42, 42) };
   sidebar.Controls.Add(sideLogo);
   sidebar.Controls.Add(LocalLabel("app.name", 10F, Palette.Text, FontStyle.Bold, 22, 64, 60, 20));
   sidebar.Controls.Add(TextLabel("v" + Version, 7.6F, Palette.Muted, FontStyle.Regular, 22, 84, 60, 16));

   homeNav = new NavButton(L.Text("nav.home"), "⌂") { Name = "navHome", Location = P(8, 118), Size = Z(84, 38), Selected = true };
   settingsNav = new NavButton(L.Text("nav.settings"), "⚙") { Location = P(8, 162), Size = Z(84, 38) };
   aboutNav = new NavButton(L.Text("nav.about"), "ⓘ") { Location = P(8, 206), Size = Z(84, 38) };
   BindText(homeNav, "nav.home"); BindText(settingsNav, "nav.settings"); BindText(aboutNav, "nav.about");
   sidebar.Controls.Add(homeNav); sidebar.Controls.Add(settingsNav); sidebar.Controls.Add(aboutNav);
   sidebar.Controls.Add(TextLabel("♥", 11F, Color.FromArgb(120, 135, 173), FontStyle.Regular, 17, 423, 18, 20));
   sidebar.Controls.Add(LocalLabel("sidebar.slogan", 7.3F, Palette.Muted, FontStyle.Regular, 36, 421, 56, 34));

   var hero = new Panel { Location = P(0, 0), Size = Z(480, 88), BackColor = Color.Transparent };
   hero.Controls.Add(new LogoControl { Location = P(14, 16), Size = Z(52, 52) });
   var heroBadge = new Badge { Location = P(78, 10), Size = Z(92, 18) };
   BindText(heroBadge, "hero.badge", Version); hero.Controls.Add(heroBadge);
   hero.Controls.Add(LocalLabel("hero.title", 19F, Palette.Text, FontStyle.Bold, 78, 28, 382, 32));
   hero.Controls.Add(LocalLabel("hero.subtitle", 8.5F, Palette.Muted, FontStyle.Regular, 79, 61, 360, 20));
   hero.Controls.Add(LocalLabel("hero.tag", 7.5F, Color.FromArgb(111, 92, 226), FontStyle.Italic, 374, 10, 88, 18));
   main.Controls.Add(hero);

   var host = new Panel { Location = P(0, 88), Size = Z(480, 392), BackColor = Color.Transparent };
   main.Controls.Add(host);
   homePage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
   settingsPage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
   aboutPage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
   host.Controls.Add(homePage); host.Controls.Add(settingsPage); host.Controls.Add(aboutPage);

   var statusCard = new RoundedPanel { Location = P(14, 3), Size = Z(452, 46), Radius = U(13) };
   statusCard.Controls.Add(new Pulse { Location = P(14, 12), Size = Z(22, 22) });
   status = LocalLabel("status.ready", 10F, Palette.Text, FontStyle.Bold, 49, 5, 382, 20);
   count = LocalLabel("status.initialCount", 7.7F, Palette.Muted, FontStyle.Regular, 49, 25, 280, 16);
   count.AutoEllipsis = true;
   var statistics = new LinkLabel {
    Name = "sessionStatisticsLink", Location = P(331, 25), Size = Z(103, 17),
    BackColor = Color.Transparent, LinkColor = Palette.Accent, ActiveLinkColor = Palette.Accent,
    VisitedLinkColor = Palette.Accent, TextAlign = ContentAlignment.TopRight, Font = new Font("Segoe UI", 7.7F)
   };
   BindText(statistics, "stats.link");
   statistics.LinkClicked += (s, e) => ShowStatistics();
   statusCard.Controls.Add(statistics);
   status.AutoEllipsis = true;
   statusCard.Controls.Add(status); statusCard.Controls.Add(count); homePage.Controls.Add(statusCard);

   master = new Toggle(L.Text("toggle.master"), L.Text("toggle.masterNote"), true, "⌨") {
    Location = P(14, 55), Size = Z(452, 46)
   };
   spelling = new Toggle(L.Text("toggle.spelling"), L.Text("toggle.spellingNote"), true, "Aa") {
    Location = P(14, 107), Size = Z(222, 56)
   };
   layout = new Toggle(L.Text("toggle.layout"), L.Text("toggle.layoutNote"), true, "⚡") {
    Location = P(244, 107), Size = Z(222, 56)
   };
   BindToggle(master, "toggle.master", "toggle.masterNote"); BindToggle(spelling, "toggle.spelling", "toggle.spellingNote"); BindToggle(layout, "toggle.layout", "toggle.layoutNote");
   homePage.Controls.Add(master); homePage.Controls.Add(spelling); homePage.Controls.Add(layout);

   var testCard = new RoundedPanel { Location = P(14, 169), Size = Z(452, 102), Radius = U(13) };
   testCard.Controls.Add(LocalLabel("home.try", 8.5F, Palette.Text, FontStyle.Bold, 12, 7, 245, 18));
   var test = new RichTextBox {
    Location = P(12, 29), Size = Z(428, 47), BorderStyle = BorderStyle.None, Multiline = true,
    DetectUrls = false, BackColor = Color.White, ForeColor = Palette.Text,
    Font = new Font("Segoe UI", 13F), AcceptsTab = false, MaxLength = 1000
   };
   placeholder = LocalLabel("home.placeholder", 9F, Color.FromArgb(153, 165, 195), FontStyle.Regular, 17, 35, 360, 24);
   placeholder.Cursor = Cursors.IBeam;
   testCard.Controls.Add(test); testCard.Controls.Add(placeholder); placeholder.BringToFront();
   testCard.Controls.Add(LocalLabel("home.examples", 7.4F, Palette.Muted, FontStyle.Regular, 13, 80, 338, 16));
   counter = TextLabel("0/1000", 7.4F, Palette.Muted, FontStyle.Regular, 382, 80, 55, 16);
   counter.TextAlign = ContentAlignment.TopRight; testCard.Controls.Add(counter);
   placeholder.Click += (s, e) => test.Focus();
   test.TextChanged += (s, e) => { placeholder.Visible = test.TextLength == 0; counter.Text = test.TextLength + "/1000"; };
   homePage.Controls.Add(testCard);

   var tip = new RoundedPanel { Location = P(14, 277), Size = Z(452, 44), Radius = U(12), Fill = Color.FromArgb(243, 248, 255), Border = Color.FromArgb(216, 229, 252) };
   tip.Controls.Add(TextLabel("💡", 11F, Palette.Accent, FontStyle.Regular, 13, 9, 27, 25));
   tip.Controls.Add(LocalLabel("home.tip", 7.3F, Palette.Text, FontStyle.Regular, 44, 5, 390, 34));
   homePage.Controls.Add(tip);
   AddFooter(homePage);

   settingsPage.Controls.Add(LocalLabel("settings.title", 15F, Palette.Text, FontStyle.Bold, 14, 6, 300, 28));
   settingsPage.Controls.Add(LocalLabel("settings.saved", 8F, Palette.Muted, FontStyle.Regular, 15, 35, 330, 19));
   settingsMaster = new Toggle(L.Text("toggle.master"), L.Text("settings.masterNote"), true, "⌨") { Location = P(14, 62), Size = Z(452, 54) };
   settingsSpelling = new Toggle(L.Text("toggle.spelling"), L.Text("settings.spellingNote"), true, "Aa") { Location = P(14, 123), Size = Z(452, 54) };
   settingsLayout = new Toggle(L.Text("toggle.layout"), L.Text("settings.layoutNote"), true, "⚡") { Location = P(14, 184), Size = Z(452, 54) };
   BindToggle(settingsMaster, "toggle.master", "settings.masterNote"); BindToggle(settingsSpelling, "toggle.spelling", "settings.spellingNote"); BindToggle(settingsLayout, "toggle.layout", "settings.layoutNote");
   settingsPage.Controls.Add(settingsMaster); settingsPage.Controls.Add(settingsSpelling); settingsPage.Controls.Add(settingsLayout);
   var startup = new RoundedPanel { Location = P(14, 246), Size = Z(452, 65), Radius = U(13) };
   startup.Controls.Add(LocalLabel("settings.language", 9F, Palette.Text, FontStyle.Bold, 15, 10, 235, 21));
   languageBox = new ComboBox {
    Name = "languageSelector", Location = P(257, 9), Size = Z(180, 28), DropDownStyle = ComboBoxStyle.DropDownList,
    Font = new Font("Segoe UI", 9F)
   };
   languageBox.Items.AddRange(L.LanguageNames);
   languageBox.SelectedIndex = L.CurrentIndex;
   Bind(() => languageBox.AccessibleName = L.Text("settings.language"));
   startup.Controls.Add(languageBox);
   startup.Controls.Add(LocalLabel("settings.startup", 7.7F, Palette.Muted, FontStyle.Regular, 15, 39, 420, 19));
   settingsPage.Controls.Add(startup); AddFooter(settingsPage);

   aboutPage.Controls.Add(LocalLabel("about.title", 15F, Palette.Text, FontStyle.Bold, 14, 6, 300, 28));
   var aboutCard = new RoundedPanel { Location = P(14, 48), Size = Z(452, 220), Radius = U(15) };
   aboutCard.Controls.Add(new LogoControl { Location = P(18, 18), Size = Z(58, 58) });
   aboutCard.Controls.Add(LocalLabel("about.version", 14F, Palette.Text, FontStyle.Bold, 90, 17, 250, 28, Version));
   aboutCard.Controls.Add(LocalLabel("about.description", 8F, Palette.Muted, FontStyle.Regular, 91, 48, 322, 30));
   aboutCard.Controls.Add(LocalLabel("about.features", 8.5F, Palette.Text, FontStyle.Regular, 19, 92, 407, 94));
   aboutCard.Controls.Add(LocalLabel("about.words", 7.7F, Palette.Muted, FontStyle.Regular, 19, 191, 407, 20));
   aboutPage.Controls.Add(aboutCard); AddFooter(aboutPage);

   homeNav.Click += (s, e) => ShowPage(homePage, homeNav);
   settingsNav.Click += (s, e) => ShowPage(settingsPage, settingsNav);
   aboutNav.Click += (s, e) => ShowPage(aboutPage, aboutNav);

   ReadSettings();
   WirePair(master, settingsMaster); WirePair(spelling, settingsSpelling); WirePair(layout, settingsLayout);
   languageBox.SelectedIndexChanged += (s, e) => ChangeLanguage();

   if (preview) {
    status.Text = L.Text("preview.corrected");
    count.Text = "xnj ltkftim  →  что делаешь";
    test.Text = "что делаешь";
    test.SelectionStart = test.TextLength;
    return;
   }

   var engine = new Engine(root);
   var excludedApps = new ExcludedAppsStore(Path.Combine(root, "excluded-apps.txt"));
   Handle.ToString();
   controller = new Controller(this, engine, excludedApps);
   hint = new Hint();
   controller.Suggest = value => hint.Display(L.Text("hint.maybe", value));
   controller.Changed = RefreshStatus;
   uiTimer = new Timer { Interval = 250 };
   uiTimer.Tick += (s, e) => {
    if (controller == null) return;
    if (timedPause.Expire(DateTime.UtcNow)) Apply(false, true);
   };
   // This timer is only needed during a temporary pause; normally the
   // controller signals visible status changes directly.

   var menu = new ContextMenuStrip();
   LocalMenu(menu.Items, "menu.open", (s, e) => Restore());
   LocalMenu(menu.Items, "stats.title", (s, e) => ShowStatistics());
   LocalMenu(menu.Items, "menu.exceptions", (s, e) => ShowManagementDialog(() => new ExceptionManagerDialog(engine)));
   LocalMenu(menu.Items, "menu.excludedApps", (s, e) => ShowManagementDialog(() => new ExcludedAppsDialog(excludedApps)));
   LocalMenu(menu.Items, "menu.toggle", (s, e) => {
    if (timedPause.UntilUtc.HasValue) ResumeTemporarily();
    else master.Checked = !master.Checked;
   });
   timedPauseMenu = LocalMenu(menu.Items, "menu.timed", null);
   LocalMenu(timedPauseMenu.DropDownItems, "menu.minutes", (s, e) => PauseFor(5), 5);
   LocalMenu(timedPauseMenu.DropDownItems, "menu.minutes", (s, e) => PauseFor(15), 15);
   LocalMenu(timedPauseMenu.DropDownItems, "menu.minutes", (s, e) => PauseFor(30), 30);
   resumeMenu = LocalMenu(menu.Items, "menu.resume", (s, e) => ResumeTemporarily());
   menu.Items.Add(new ToolStripSeparator());
   LocalMenu(menu.Items, "menu.exit", (s, e) => Quit());
   tray = new NotifyIcon { Icon = Icon, Text = L.Text("tray.enabled"), Visible = true, ContextMenuStrip = menu };
   tray.DoubleClick += (s, e) => Restore();
   Apply();
   Shown += (s, e) => { if (startHidden) Hide(); else RefreshStatus(); };
   FormClosing += (s, e) => { if (!quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
  }

  void AddFooter(Panel page) {
   page.Controls.Add(LocalLabel("footer.safety", 7.6F, Palette.Muted, FontStyle.Regular, 15, 329, 210, 22));
   var hide = new ActionButton(L.Text("footer.tray"), false) { Location = P(274, 347), Size = Z(92, 36) };
   BindText(hide, "footer.tray");
   hide.Click += (s, e) => Hide(); page.Controls.Add(hide);
   var exit = new ActionButton(L.Text("footer.quit"), true) { Location = P(372, 347), Size = Z(94, 36) };
   BindText(exit, "footer.quit");
   exit.Click += (s, e) => Quit(); page.Controls.Add(exit);
  }

  void ShowPage(Panel page, NavButton nav) {
   homePage.Visible = page == homePage; settingsPage.Visible = page == settingsPage; aboutPage.Visible = page == aboutPage;
   homeNav.Selected = nav == homeNav; settingsNav.Selected = nav == settingsNav; aboutNav.Selected = nav == aboutNav;
   page.BringToFront();
  }

  internal void ShowPreviewPage(string page) {
   if (page == "settings") ShowPage(settingsPage, settingsNav);
   else if (page == "about") ShowPage(aboutPage, aboutNav);
   else ShowPage(homePage, homeNav);
  }

  void WirePair(Toggle first, Toggle second) {
   first.CheckedChanged += (s, e) => SyncPair(first, second);
   second.CheckedChanged += (s, e) => SyncPair(second, first);
  }

  void SyncPair(Toggle source, Toggle target) {
   if (syncing) return;
   syncing = true; target.Checked = source.Checked; syncing = false;
   if (source == master || source == settingsMaster) timedPause.Cancel();
   Apply();
  }

  void ReadSettings() {
   bool enabled = true, typo = true, autoLayout = true;
   if (File.Exists(config)) foreach (string line in File.ReadAllLines(config)) {
    string[] pair = line.Split('='); if (pair.Length != 2) continue;
    bool value = pair[1] == "true";
    if (pair[0] == "enabled") enabled = value;
    if (pair[0] == "spelling") typo = value;
    if (pair[0] == "layout") autoLayout = value;
   }
   syncing = true;
   master.Checked = settingsMaster.Checked = enabled;
   spelling.Checked = settingsSpelling.Checked = typo;
   layout.Checked = settingsLayout.Checked = autoLayout;
   syncing = false;
  }

  void ChangeLanguage() {
   int index = languageBox.SelectedIndex;
   if (index < 0 || index >= L.Codes.Length || L.CurrentIndex == index) return;
   L.SetLanguage(L.Codes[index]);
   foreach (Action update in localized) update();
   if (hint != null) hint.Hide();
   Apply(true, true);
  }

  void ShowStatistics() {
   if (controller != null) ShowManagementDialog(() => new SessionStatisticsDialog(controller.Statistics));
  }

  void ShowManagementDialog(Func<Form> createDialog) {
   if (managingDialog) return;
   Restore();
   managingDialog = true;
   // Do not autocorrect words or executable names being entered in the
   // management dialogs. Leave the persisted master switch and timed pause alone.
   Apply(false);
   try {
    using (Form dialog = createDialog()) { dialog.Icon = Icon; dialog.ShowDialog(this); }
   }
   finally {
    managingDialog = false;
    if (!quitting && !IsDisposed) Apply(false, true);
   }
  }

  void PauseFor(int minutes) {
   if (!master.Checked) return; // A timed pause must never enable a manually disabled app.
   timedPause.Start(DateTime.UtcNow, minutes);
   Apply(false);
  }

  void ResumeTemporarily() {
   if (!timedPause.UntilUtc.HasValue) return;
   timedPause.Cancel();
   Apply(false, true);
  }

  void RefreshStatus() {
   if (controller == null || !Visible) return;
   if (master.Checked && timedPause.IsActive(DateTime.UtcNow))
    status.Text = L.Text("status.until", timedPause.UntilUtc.Value.ToLocalTime().ToString("HH:mm"));
   else status.Text = master.Checked ? controller.Status : L.Text("status.paused");
   count.Text = L.Text("status.count", controller.Corrections);
  }

  void Apply(bool saveSettings = true, bool skipCurrentFragment = false) {
   DateTime now = DateTime.UtcNow;
   bool temporary = timedPause.IsActive(now);
   if (controller != null) {
    controller.Enabled = !managingDialog && timedPause.AllowsCorrection(master.Checked, now);
    controller.Spelling = spelling.Checked; controller.Layout = layout.Checked;
    controller.ResetState(skipCurrentFragment);
    if (!controller.Enabled && hint != null) hint.Hide();
   }
   if (tray != null) {
    tray.Text = temporary && master.Checked ? L.Text("tray.until", timedPause.UntilUtc.Value.ToLocalTime().ToString("HH:mm"))
     : master.Checked && !managingDialog && (controller == null || !controller.ExclusionsUnavailable) ? L.Text("tray.enabled") : L.Text("tray.paused");
    timedPauseMenu.Enabled = master.Checked;
    resumeMenu.Enabled = temporary && master.Checked;
   }
   if (uiTimer != null) {
    if (temporary && master.Checked) uiTimer.Start();
    else uiTimer.Stop();
   }
   RefreshStatus();
   if (!saveSettings) return;
   try { File.WriteAllLines(config, new[] {
    "enabled=" + master.Checked.ToString().ToLowerInvariant(),
    "spelling=" + spelling.Checked.ToString().ToLowerInvariant(),
    "layout=" + layout.Checked.ToString().ToLowerInvariant(),
    "language=" + L.Current
   }); } catch { }
  }

  void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); RefreshStatus(); }
  void Quit() {
   quitting = true;
   if (controller != null) { controller.Dispose(); controller = null; }
   if (uiTimer != null) uiTimer.Stop();
   if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
   if (hint != null) { hint.Dispose(); hint = null; }
   Close();
  }
  protected override void Dispose(bool disposing) {
   if (disposing) {
    if (controller != null) { controller.Dispose(); controller = null; }
    if (uiTimer != null) uiTimer.Dispose();
    if (tray != null) tray.Dispose();
    if (hint != null) hint.Dispose();
   }
   base.Dispose(disposing);
  }
 }

 sealed class Hint : Form {
  readonly Label label;
  readonly Timer life;
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }
  public Hint() {
   AutoScaleMode = AutoScaleMode.Dpi; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
   BackColor = Color.White; ClientSize = new Size(340, 52);
   label = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Palette.Text, BackColor = Palette.AccentSoft, Font = new Font("Segoe UI Semibold", 10F) };
   Controls.Add(label);
   life = new Timer { Interval = 2400 };
   life.Tick += (s, e) => { Hide(); label.Text = ""; life.Stop(); };
  }
  public void Display(string value) {
   label.Text = value; Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
   Location = new Point(area.Right - Width - 18, area.Bottom - Height - 18);
   Show(); life.Stop(); life.Start();
  }
  protected override void Dispose(bool disposing) { if (disposing) life.Dispose(); base.Dispose(disposing); }
 }
}
