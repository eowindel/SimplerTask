// La colonne : liste des sujets, saisie rapide, icône près de l'horloge.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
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

        readonly ListBox list = new ListBox();
        readonly TextBox capture = new TextBox();
        readonly Label counts = new Label();
        readonly Label notice = new Label();
        readonly Button badge;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Timer clock = new Timer();
        readonly ToolTip tips = new ToolTip();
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
            Padding = new Padding(1, 0, 0, 0);
            BackColor = Ui.Line;

            // En-tête
            TableLayoutPanel head = Panel(4);
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            head.Controls.Add(new Label { Text = "Mes sujets", AutoSize = true, Anchor = AnchorStyles.Left, Font = Ui.Font(11f, FontStyle.Bold) }, 0, 0);
            badge = Ui.Button("", false);
            badge.AutoSize = false;
            badge.MinimumSize = Size.Empty;
            badge.Size = new Size(Ui.S(60), Ui.S(26));
            badge.Anchor = AnchorStyles.Left;
            badge.Font = Ui.Font(8.25f, FontStyle.Bold);
            badge.Click += delegate { ShowNotes(); };
            head.Controls.Add(badge, 1, 0);
            counts.AutoSize = true;
            counts.Anchor = AnchorStyles.Right;
            counts.ForeColor = Ui.Muted;
            counts.Font = Ui.Font(8.25f, FontStyle.Regular);
            head.Controls.Add(counts, 2, 0);
            Button hide = Ui.Button("Masquer", false);
            hide.Anchor = AnchorStyles.Right;
            hide.Click += delegate { HideAll(); };
            tips.SetToolTip(hide, "Avant un partage d'écran. Ctrl+Alt+Espace pour réafficher.");
            head.Controls.Add(hide, 3, 0);

            // Liste
            list.Dock = DockStyle.Fill;
            list.BorderStyle = BorderStyle.None;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = Ui.S(34);
            list.IntegralHeight = false;
            list.DrawItem += DrawRow;
            list.MouseClick += ClickRow;
            list.KeyDown += delegate(object s, KeyEventArgs e)
            {
                Topic t = list.SelectedItem as Topic;
                if (t != null && e.KeyCode == Keys.Enter) { OpenDetail(t); e.SuppressKeyPress = true; }
            };
            list.Resize += delegate { list.Invalidate(); };

            // Bas de colonne
            TableLayoutPanel foot = Panel(1);
            foot.Dock = DockStyle.Bottom;
            foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            notice.AutoSize = true;
            notice.ForeColor = Ui.Alert;
            notice.Visible = false;
            capture.Dock = DockStyle.Top;
            capture.Font = Ui.Font(11f, FontStyle.Regular);
            Ui.Placeholder(capture, "Noter… puis Entrée");
            capture.KeyDown += CaptureKey;
            Label hint = new Label { Text = "Entrée : à venir · Ctrl+Entrée : déjà fait", AutoSize = true, ForeColor = Ui.Muted, Font = Ui.Font(8.25f, FontStyle.Regular) };
            Button prepare = Ui.Button("Préparer la revue", true);
            prepare.Dock = DockStyle.Top;
            prepare.Click += delegate { OpenReview(); };
            foot.Controls.Add(notice);
            foot.Controls.Add(capture);
            foot.Controls.Add(hint);
            foot.Controls.Add(prepare);

            LinkLabel footer = Footer();

            Panel middle = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0, Ui.S(4), 0, 0) };
            middle.Controls.Add(list);
            // L'ordre d'ajout fixe l'empilement : le centre d'abord, puis les bords.
            Controls.Add(middle);
            Controls.Add(head);
            Controls.Add(foot);
            Controls.Add(footer);

            BuildTray();
            RefreshBadge();
            RefreshList();
            Dock_();

            // Les dates changent de couleur au fil des jours, même sans action.
            clock.Interval = 60000;
            clock.Tick += delegate { if (shownDay != DateTime.Today) { shownDay = DateTime.Today; RefreshList(); } };
            clock.Start();
            SystemEvents.DisplaySettingsChanged += ScreensChanged;
        }

        static TableLayoutPanel Panel(int columns)
        {
            return new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = columns,
                BackColor = Color.White,
                Padding = new Padding(Ui.S(8))
            };
        }

        static LinkLabel Footer()
        {
            const string text = "© 2026 casarou · Licence MIT\ncasarou.com · contact@casarou.com";
            LinkLabel footer = new LinkLabel
            {
                Text = text,
                Dock = DockStyle.Bottom,
                Height = Ui.S(40),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.White,
                ForeColor = Ui.Muted,
                LinkColor = Ui.Accent,
                Font = Ui.Font(8f, FontStyle.Regular)
            };
            footer.Links.Clear();
            footer.Links.Add(text.IndexOf("\ncasarou.com") + 1, "casarou.com".Length, "https://casarou.com");
            footer.Links.Add(text.IndexOf("contact@"), "contact@casarou.com".Length, "mailto:contact@casarou.com");
            footer.LinkClicked += delegate(object s, LinkLabelLinkClickedEventArgs e)
            {
                try { System.Diagnostics.Process.Start((string)e.Link.LinkData); }
                catch (Exception) { MessageBox.Show((string)e.Link.LinkData, "Adresse"); }
            };
            return footer;
        }

        // ---------- Liste ----------

        public void RefreshList()
        {
            int top = list.TopIndex;
            list.BeginUpdate();
            list.Items.Clear();
            Section("PRIORITÉS", data.Priorities());
            Section("EN COURS", data.Active().Where(t => !t.Star));
            Section("À VENIR", data.Upcoming().Where(t => !t.Star));
            Section("TERMINÉ DEPUIS LA DERNIÈRE REVUE", data.Recent());
            if (list.Items.Count == 0) list.Items.Add("Note ton premier sujet en bas.");
            if (top < list.Items.Count) list.TopIndex = top;
            list.EndUpdate();
            counts.Text = data.Active().Count() + " en cours · " + data.Upcoming().Count() + " à venir";
        }

        void Section(string title, IEnumerable<Topic> topics)
        {
            List<Topic> found = topics.ToList();
            if (found.Count == 0) return;
            list.Items.Add(title);
            foreach (Topic t in found) list.Items.Add(t);
        }

        void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Graphics g = e.Graphics;
            Rectangle r = e.Bounds;
            object item = list.Items[e.Index];
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            string header = item as string;
            bool selected = header == null && (e.State & DrawItemState.Selected) != 0;
            using (Brush back = new SolidBrush(selected ? Ui.Soft : Color.White)) g.FillRectangle(back, r);

            if (header != null)
            {
                using (Font bold = Ui.Font(7.75f, FontStyle.Bold))
                    TextRenderer.DrawText(g, header, bold, new Rectangle(r.X + Ui.S(10), r.Y + Ui.S(6), r.Width, r.Height - Ui.S(6)), Ui.Muted, flags);
                return;
            }

            Topic t = (Topic)item;
            using (Font star = Ui.Font(11f, FontStyle.Regular))
                TextRenderer.DrawText(g, t.Star ? "★" : "☆", star, new Rectangle(r.X + Ui.S(6), r.Y, Ui.S(24), r.Height), t.Star ? Ui.Accent : Ui.Muted, flags);

            int right = r.Right - Ui.S(8);
            using (Font small = Ui.Font(7.75f, FontStyle.Bold))
            {
                string[] pill = Review.Pill(t.Status);
                right = Chip(g, Review.Label(t.Status).ToUpperInvariant(), small, ColorTranslator.FromHtml(pill[1]), ColorTranslator.FromHtml(pill[2]), right, r);

                if (t.IsOpen && t.Due.Length > 0)
                {
                    DueLevel level = Dates.Level(t, DateTime.Today);
                    Color back = level == DueLevel.Late ? Color.FromArgb(0xbf, 0x26, 0x00)
                               : level == DueLevel.Soon ? Color.FromArgb(0xff, 0xcf, 0x99)
                               : level == DueLevel.Week ? Color.FromArgb(0xff, 0xf0, 0xb3)
                               : Color.White;
                    Color fore = level == DueLevel.Late ? Color.White : level == DueLevel.Far ? Ui.Muted : Ui.Ink;
                    right = Chip(g, Dates.Short(t.Due, false), small, back, fore, right, r);
                }

                if (t.IsOpen && t.Alert.Trim().Length > 0)
                {
                    right -= Ui.S(20);
                    TextRenderer.DrawText(g, "⚠", list.Font, new Rectangle(right, r.Y, Ui.S(20), r.Height), Ui.Alert, flags);
                }
            }

            int left = r.X + Ui.S(32);
            TextRenderer.DrawText(g, t.Title, list.Font, new Rectangle(left, r.Y, Math.Max(0, right - left - Ui.S(4)), r.Height), Ui.Ink, flags | TextFormatFlags.EndEllipsis);
        }

        // Dessine une pastille collée à « right » et rend la nouvelle limite droite.
        static int Chip(Graphics g, string text, Font font, Color back, Color fore, int right, Rectangle row)
        {
            Size size = TextRenderer.MeasureText(text, font);
            Rectangle box = new Rectangle(right - size.Width - Ui.S(4), row.Y + (row.Height - size.Height - Ui.S(2)) / 2, size.Width + Ui.S(4), size.Height + Ui.S(2));
            using (Brush b = new SolidBrush(back)) g.FillRectangle(b, box);
            TextRenderer.DrawText(g, text, font, box, fore, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
            return box.Left - Ui.S(5);
        }

        void ClickRow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int index = list.IndexFromPoint(e.Location);
            if (index < 0 || !list.GetItemRectangle(index).Contains(e.Location)) return;
            Topic t = list.Items[index] as Topic;
            if (t == null) return;

            if (e.X >= Ui.S(32)) { OpenDetail(t); return; }
            if (data.ToggleStar(t)) { Save(); RefreshList(); }
            else Notify(t.IsOpen ? "Déjà 3 priorités : retires-en une d'abord." : "Un sujet terminé ne peut pas être prioritaire.");
        }

        // ---------- Actions ----------

        void CaptureKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; capture.Clear(); return; }
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (capture.Text.Trim().Length == 0) return;
            Topic added = data.Add(capture.Text, e.Control, DateTime.Today);
            capture.Clear();
            Save();
            RefreshList();
            list.TopIndex = Math.Max(0, list.Items.IndexOf(added) - 3);
        }

        void Notify(string message)
        {
            notice.Text = message;
            notice.Visible = message.Length > 0;
            if (message.Length == 0) return;
            Timer t = new Timer { Interval = 5000 };
            t.Tick += delegate { t.Dispose(); notice.Visible = false; };
            t.Start();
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
            capture.Focus();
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

        void RefreshBadge()
        {
            bool unread = true;
            try { unread = File.ReadAllText(SeenFile).Trim() != Application.ProductVersion; }
            catch (Exception) { /* jamais ouvert, ou lecture impossible */ }
            badge.Text = ShortVersion(Application.ProductVersion) + (unread ? " ●" : "");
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
            RefreshBadge();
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
            capture.Focus();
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
