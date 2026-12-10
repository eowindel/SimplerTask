// La colonne (affichée par ui/column.html), l'icône près de l'horloge et le raccourci clavier.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace SimplerTasks
{
    class MainForm : Form
    {
        const int HotkeyId = 1;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "SimplerTasks";

        readonly Store store;
        Data data;

        readonly WebView2 view = new WebView2();
        bool ready;
        string pendingNotice = "";
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Timer clock = new Timer();
        DetailForm detail;
        ReviewForm review;
        bool quitting;
        DateTime shownDay = DateTime.Today;

        public MainForm(Store store, Data data)
        {
            this.store = store;
            this.data = data;

            Ui.Prepare(this);
            Text = "SimplerTasks";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;

            view.Dock = DockStyle.Fill;
            view.DefaultBackgroundColor = Color.FromArgb(0xf5, 0xf7, 0xfa);
            Controls.Add(view);

            BuildTray();
            Dock_();

            // Les dates changent de couleur au fil des jours, même sans action.
            clock.Interval = 60000;
            clock.Tick += delegate { if (shownDay != DateTime.Today) { shownDay = DateTime.Today; RefreshList(); } };
            clock.Start();
            SystemEvents.DisplaySettingsChanged += ScreensChanged;
        }

        // ---------- Colonne (page web) ----------

        async void StartView()
        {
            try
            {
                // Le profil du moteur web va dans le profil Windows, pas à côté du programme.
                string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimplerTasks", "WebView2");
                CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, profile);
                await view.EnsureCoreWebView2Async(environment);
                CoreWebView2Settings settings = view.CoreWebView2.Settings;
                settings.AreDevToolsEnabled = false;
                settings.AreBrowserAcceleratorKeysEnabled = false;
                settings.IsZoomControlEnabled = false;
                settings.IsStatusBarEnabled = false;
                view.CoreWebView2.WebMessageReceived += Received;
                view.CoreWebView2.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs f) { Log.Write("Moteur web arrêté : " + f.ProcessFailedKind); };
                view.NavigateToString(Resource("column.html")
                    .Replace("/*THREE*/", Resource("three.min.js"))
                    .Replace("/*FX*/", Resource("effects.js")));
            }
            catch (Exception ex)
            {
                Log.Fail(new InvalidOperationException("L'affichage n'a pas pu démarrer (WebView2). La version 0.2.0 reste utilisable avec les mêmes données.\n\n" + ex.Message, ex));
                quitting = true;
                Close();
            }
        }

        static string Resource(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }

        void Received(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string[] message = e.TryGetWebMessageAsString().Split(new[] { '\n' });
            // Les fenêtres s'ouvrent après le retour au moteur web, qui n'accepte pas d'être bloqué ici.
            BeginInvoke((MethodInvoker)delegate { Handle_(message); });
        }

        void Handle_(string[] message)
        {
            switch (message[0])
            {
                case "ready": ready = true; RefreshList(); Notify(pendingNotice); FocusCapture(); break;
                case "hide": HideAll(); break;
                case "notes": ShowNotes(); break;
                case "review": OpenReview(); break;
                case "add":
                    if (message.Length < 3 || message[2].Trim().Length == 0) return;
                    data.Add(message[2], message[1] == "1", DateTime.Today);
                    Save();
                    RefreshList();
                    break;
                case "star":
                case "open":
                    Topic t = data.Topics.FirstOrDefault(x => x.Id == message[1]);
                    if (t == null) return;
                    if (message[0] == "open") OpenDetail(t);
                    else if (data.ToggleStar(t)) { Save(); RefreshList(); }
                    else Notify(t.IsOpen ? "Déjà 3 priorités : retires-en une d'abord." : "Un sujet terminé ne peut pas être prioritaire.");
                    break;
                case "link":
                    if (message[1] != "https://casarou.com" && message[1] != "mailto:contact@casarou.com") return;
                    try { System.Diagnostics.Process.Start(message[1]); }
                    catch (Exception) { MessageBox.Show(this, message[1], "Adresse"); }
                    break;
            }
        }

        public void RefreshList()
        {
            if (!ready) return;
            string state = new JavaScriptSerializer().Serialize(ViewState.Build(data, DateTime.Today, ShortVersion(Application.ProductVersion), Unread()));
            view.ExecuteScriptAsync("render(" + state + ")");
        }

        void FocusCapture()
        {
            if (!ready) return;
            view.Focus();
            view.ExecuteScriptAsync("focusCapture()");
        }

        // ---------- Actions ----------

        void Notify(string message)
        {
            if (!ready) { pendingNotice = message; return; }
            if (message.Length > 0) view.ExecuteScriptAsync("notify(" + new JavaScriptSerializer().Serialize(message) + ")");
        }

        bool Save()
        {
            try { store.Save(data); return true; }
            catch (Exception ex)
            {
                Log.Write("Enregistrement impossible : " + ex);
                MessageBox.Show(this, "Impossible d'enregistrer :\n" + ex.Message + "\n\nFichier : " + store.FilePath, "SimplerTasks");
                return false;
            }
        }

        void OpenDetail(Topic t)
        {
            if (detail != null && !detail.IsDisposed) detail.Close();
            detail = new DetailForm(data, t, delegate { Save(); RefreshList(); });
            detail.Show(this);
        }

        void OpenReview()
        {
            if (review != null && !review.IsDisposed) review.Close();
            review = new ReviewForm(data, delegate { data.MarkReviewed(); Save(); RefreshList(); });
            review.Show(this);
        }

        // ---------- Affichage ----------

        public void Reveal()
        {
            Dock_();
            Show();
            foreach (Form f in OwnedForms) f.Show();
            Activate();
            Ui.BringToFront(Handle);
            FocusCapture();
        }

        void HideAll()
        {
            foreach (Form f in OwnedForms) f.Hide();
            Hide();
        }

        // Colle la colonne au bord droit de l'écran choisi, ou de l'écran principal s'il n'est plus branché.
        void Dock_()
        {
            Screen screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == data.Settings.Screen) ?? Screen.PrimaryScreen;
            Rectangle area = screen.WorkingArea;
            int width = Math.Min(Ui.S(380), area.Width);
            Bounds = new Rectangle(area.Right - width, area.Top, width, area.Height);
        }

        void ScreensChanged(object sender, EventArgs e)
        {
            if (IsHandleCreated) BeginInvoke((MethodInvoker)delegate { Dock_(); });
        }

        void NextScreen()
        {
            Screen[] screens = Screen.AllScreens;
            int current = Array.FindIndex(screens, s => s.Bounds.Contains(Bounds.Location));
            data.Settings.Screen = screens[(current + 1) % screens.Length].DeviceName;
            Save();
            Reveal();
        }

        void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Afficher (Ctrl+Alt+Espace)", null, delegate { Reveal(); });
            menu.Items.Add("Passer sur l'autre écran", null, delegate { NextScreen(); });
            ToolStripMenuItem startup = new ToolStripMenuItem("Lancer au démarrage de Windows");
            startup.Click += delegate { SetStartup(!StartsWithWindows()); };
            menu.Opening += delegate { startup.Checked = StartsWithWindows(); };
            menu.Items.Add(startup);
            ToolStripMenuItem animations = new ToolStripMenuItem("Animations 3D");
            animations.Click += delegate { data.Settings.Animations = !data.Settings.Animations; Save(); RefreshList(); };
            menu.Opening += delegate { animations.Checked = data.Settings.Animations; };
            menu.Items.Add(animations);
            menu.Items.Add("Ouvrir le dossier des données", null, delegate
            {
                try { System.Diagnostics.Process.Start(Path.GetDirectoryName(store.FilePath)); }
                catch (Exception ex) { Log.Fail(ex); }
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quitter", null, delegate { quitting = true; Close(); });

            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception ex) { Log.Write("Icône non lue : " + ex.Message); tray.Icon = SystemIcons.Application; }
            Icon = tray.Icon;
            tray.Text = "SimplerTasks";
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Reveal(); };
            tray.Visible = true;
        }

        static string StartupCommand() { return "\"" + Application.ExecutablePath + "\""; }

        static bool StartsWithWindows()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key != null && (key.GetValue(RunName) as string) == StartupCommand();
            }
            catch (Exception) { return false; }
        }

        void SetStartup(bool on)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) key.SetValue(RunName, StartupCommand());
                    else key.DeleteValue(RunName, false);
                }
                Notify(on ? "SimplerTasks se lancera avec Windows." : "Lancement automatique désactivé.");
            }
            catch (Exception ex) { Log.Fail(ex); }
        }

        // ---------- Version ----------

        string SeenFile { get { return Path.Combine(Path.GetDirectoryName(store.FilePath), "SimplerTasks.vu"); } }

        // « 0.2.0 » devient « v0.2 ».
        static string ShortVersion(string v)
        {
            return "v" + (v.EndsWith(".0") && v.Split(new[] { '.' }).Length == 3 ? v.Substring(0, v.Length - 2) : v);
        }

        bool Unread()
        {
            try { return File.ReadAllText(SeenFile).Trim() != Application.ProductVersion; }
            catch (Exception) { return true; /* jamais ouvert, ou lecture impossible */ }
        }

        void ShowNotes()
        {
            StringBuilder text = new StringBuilder();
            bool inRelease = false;
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CHANGELOG.md"))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.StartsWith("## ")) { inRelease = true; text.AppendLine(line.Substring(3).Replace("[", "").Replace("]", "")); }
                    else if (!inRelease) continue;
                    else if (line.StartsWith("### ")) text.AppendLine().AppendLine(line.Substring(4).ToUpper());
                    else if (line.StartsWith("- ")) text.AppendLine("•  " + line.Substring(2));
                    else if (line.Trim().Length > 0) text.AppendLine("    " + line.Trim());
                }
            }

            using (Form notes = new Form())
            {
                Ui.Prepare(notes);
                notes.Text = "Notes de version";
                notes.ClientSize = new Size(Ui.S(480), Ui.S(360));
                notes.StartPosition = FormStartPosition.CenterScreen;
                notes.MinimizeBox = notes.MaximizeBox = false;
                TextBox box = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, Text = text.ToString() };
                box.Select(0, 0);
                Button close = Ui.Button("Fermer", false);
                close.Dock = DockStyle.Bottom;
                close.DialogResult = DialogResult.OK;
                notes.Controls.Add(box);
                notes.Controls.Add(close);
                notes.AcceptButton = notes.CancelButton = close;
                notes.ShowDialog(this);
            }

            try { File.WriteAllText(SeenFile, Application.ProductVersion); }
            catch (Exception) { /* le point restera affiché */ }
            RefreshList();
        }

        // ---------- Fenêtre ----------

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!Ui.RegisterToggleKey(Handle, HotkeyId)) Notify("Ctrl+Alt+Espace est pris par un autre logiciel.");
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            StartView();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Ui.WmHotkey && m.WParam.ToInt32() == HotkeyId)
            {
                if (Visible) HideAll(); else Reveal();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Alt+F4 masque la colonne ; « Quitter » et l'arrêt de Windows ferment vraiment.
            if (e.CloseReason == CloseReason.UserClosing && !quitting) { e.Cancel = true; HideAll(); }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= ScreensChanged;
            Ui.UnregisterToggleKey(Handle, HotkeyId);
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosed(e);
        }
    }
}
