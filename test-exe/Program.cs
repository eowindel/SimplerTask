// Programme de test SimplerTasks : vérifie qu'un .exe « maison » fonctionne sur le poste.
// Volontairement écrit en C# 5 : compile avec mcs (Linux) comme avec le csc fourni avec Windows.
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// Ces attributs deviennent les « détails » du fichier, lus par Porta[b]l Apps.
[assembly: AssemblyTitle("SimplerTasks Test")]
[assembly: AssemblyProduct("SimplerTasks Test")]
[assembly: AssemblyDescription("Vérifie que SimplerTasks pourra fonctionner sur ce poste.")]
[assembly: AssemblyCompany("casarou")]
[assembly: AssemblyCopyright("© 2026 casarou — Licence MIT")]
[assembly: AssemblyVersion("0.1.2.0")]
[assembly: AssemblyFileVersion("0.1.2.0")]
[assembly: AssemblyInformationalVersion("0.1.2")]

namespace SimplerTasksTest
{
    // Journal de démarrage, dans le dossier temporaire de l'utilisateur (toujours accessible en écriture).
    static class Log
    {
        static readonly string FilePath = Path.Combine(Path.GetTempPath(), "TestSimplerTasks.log");

        public static void Write(string message)
        {
            try { File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine); }
            catch (Exception) { /* le journal ne doit jamais empêcher le programme de tourner */ }
        }

        public static void Fail(Exception ex)
        {
            Write("ERREUR : " + ex);
            MessageBox.Show(ex.Message + "\n\nDétails : " + FilePath, "SimplerTasks – erreur");
        }
    }

    class MainForm : Form
    {
        const int HotkeyId = 1;
        const int WmHotkey = 0x0312;
        const uint ModAlt = 0x1, ModControl = 0x2;

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        readonly NotifyIcon tray = new NotifyIcon();
        readonly Label results = new Label();
        readonly Button badge = new Button();
        readonly string changelog;
        readonly string version;
        readonly string seenFile;

        public MainForm()
        {
            changelog = ReadChangelog();
            version = Application.ProductVersion;
            seenFile = Path.Combine(Application.StartupPath, "TestSimplerTasks.vu");

            Text = "SimplerTasks – test";
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;

            // Colonne collée au bord droit de l'écran principal
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(380, area.Height);
            Location = new Point(area.Right - Width, area.Top);

            Panel head = new Panel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(12, 10, 12, 8) };
            Label title = new Label { Text = "SimplerTasks", AutoSize = true, Location = new Point(12, 14), Font = new Font(Font, FontStyle.Bold) };
            badge.FlatStyle = FlatStyle.Flat;
            badge.Size = new Size(70, 27);
            badge.Location = new Point(115, 10);
            badge.Click += delegate { ShowNotes(); };
            Button hide = new Button { Text = "Masquer", Dock = DockStyle.Right, Width = 90, FlatStyle = FlatStyle.Flat };
            hide.Click += delegate { Hide(); };
            head.Controls.Add(title);
            head.Controls.Add(badge);
            head.Controls.Add(hide);

            results.Dock = DockStyle.Fill;
            results.Padding = new Padding(14);

            Button quit = new Button { Text = "Quitter le test", Dock = DockStyle.Bottom, Height = 36, FlatStyle = FlatStyle.Flat };
            quit.Click += delegate { Close(); };

            LinkLabel footer = new LinkLabel
            {
                Text = "© 2026 casarou · Licence MIT\ncasarou.com · contact@casarou.com",
                Dock = DockStyle.Bottom,
                Height = 48,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.25f)
            };
            footer.Links.Clear();
            AddLink(footer, "casarou.com", "https://casarou.com");
            AddLink(footer, "contact@casarou.com", "mailto:contact@casarou.com");
            footer.LinkClicked += delegate(object s, LinkLabelLinkClickedEventArgs e)
            {
                try { System.Diagnostics.Process.Start((string)e.Link.LinkData); }
                catch (Exception) { MessageBox.Show((string)e.Link.LinkData, "Adresse"); }
            };

            Controls.Add(results);
            Controls.Add(head);
            Controls.Add(quit);
            Controls.Add(footer);

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Afficher", null, delegate { Reveal(); });
            menu.Items.Add("Quitter", null, delegate { Close(); });
            // ExtractAssociatedIcon échoue sur un chemin réseau (\\serveur\...) : icône standard dans ce cas.
            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception ex) { Log.Write("Icône non lue : " + ex.Message); tray.Icon = SystemIcons.Application; }
            tray.Text = "SimplerTasks – test";
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Reveal(); };
            tray.Visible = true;
            Icon = tray.Icon;

            RefreshBadge();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            bool hotkey = RegisterHotKey(Handle, HotkeyId, ModControl | ModAlt, (uint)Keys.Space);

            results.Text =
                "RÉSULTATS DU TEST\n\n" +
                "✔  Le programme se lance.\n\n" +
                (hotkey
                    ? "✔  Raccourci Ctrl+Alt+Espace réservé.\n     Appuie dessus pour masquer puis réafficher.\n\n"
                    : "✘  Ctrl+Alt+Espace est déjà pris par un autre logiciel.\n\n") +
                (CanWrite()
                    ? "✔  Écriture possible à côté du programme.\n\n"
                    : "✘  Écriture impossible à côté du programme.\n\n") +
                "À VÉRIFIER À LA MAIN\n\n" +
                "•  La fenêtre reste devant les autres.\n" +
                "•  « Masquer » ne laisse que l'icône près de l'horloge.\n" +
                "•  Avec un raccourci dans shell:startup, le programme\n     se lance à l'ouverture de Windows.\n\n" +
                "Windows : " + Environment.OSVersion.Version + "\n" +
                ".NET : " + Environment.Version;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
            {
                if (Visible) Hide(); else Reveal();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            UnregisterHotKey(Handle, HotkeyId);
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosed(e);
        }

        // Souligne « text » dans le pied de page et lui associe une adresse.
        static void AddLink(LinkLabel label, string text, string url)
        {
            // Le dernier emplacement : « casarou.com » figure aussi dans l'adresse de contact.
            int start = text.Contains("@") ? label.Text.IndexOf(text) : label.Text.IndexOf("\n" + text) + 1;
            label.Links.Add(start, text.Length, url);
        }

        void Reveal()
        {
            Show();
            Activate();
        }

        bool CanWrite()
        {
            try
            {
                string probe = Path.Combine(Application.StartupPath, "TestSimplerTasks.tmp");
                File.WriteAllText(probe, "test");
                File.Delete(probe);
                return true;
            }
            catch (Exception) { return false; }
        }

        static string ReadChangelog()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("CHANGELOG.md"))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                return r.ReadToEnd();
        }

        // « 0.1.0 » devient « v0.1 ».
        static string ShortVersion(string v)
        {
            return "v" + (v.EndsWith(".0") && v.Split(new[] { '.' }).Length == 3 ? v.Substring(0, v.Length - 2) : v);
        }

        void RefreshBadge()
        {
            bool unread = true;
            try { unread = File.ReadAllText(seenFile).Trim() != version; }
            catch (Exception) { /* jamais ouvert, ou lecture impossible */ }
            badge.Text = ShortVersion(version) + (unread ? " ●" : "");
        }

        void ShowNotes()
        {
            StringBuilder text = new StringBuilder();
            bool inRelease = false;
            foreach (string raw in changelog.Split(new[] { '\n' }))
            {
                string line = raw.TrimEnd('\r');
                if (line.StartsWith("## ")) { inRelease = true; text.AppendLine(line.Substring(3).Replace("[", "").Replace("]", "")); }
                else if (!inRelease) continue;
                else if (line.StartsWith("### ")) text.AppendLine().AppendLine(line.Substring(4).ToUpper());
                else if (line.StartsWith("- ")) text.AppendLine("•  " + line.Substring(2));
                else if (line.Trim().Length > 0) text.AppendLine("    " + line.Trim());
            }

            using (Form notes = new Form())
            {
                notes.Text = "Notes de version";
                notes.Font = Font;
                notes.Size = new Size(480, 360);
                notes.StartPosition = FormStartPosition.CenterScreen;
                notes.TopMost = true;
                notes.MinimizeBox = notes.MaximizeBox = false;
                TextBox box = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, Text = text.ToString() };
                box.Select(0, 0);
                Button close = new Button { Text = "Fermer", Dock = DockStyle.Bottom, Height = 34, DialogResult = DialogResult.OK };
                notes.Controls.Add(box);
                notes.Controls.Add(close);
                notes.AcceptButton = notes.CancelButton = close;
                notes.ShowDialog(this);
            }

            try { File.WriteAllText(seenFile, version); }
            catch (Exception) { /* le point restera affiché */ }
            RefreshBadge();
        }

        [STAThread]
        static void Main()
        {
            Log.Write("Démarrage depuis " + Application.ExecutablePath);
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Log.Fail(e.Exception); };
                MainForm form = new MainForm();
                form.Shown += delegate { Log.Write("Fenêtre affichée en " + form.Bounds); };
                Application.Run(form);
                Log.Write("Fermeture normale");
            }
            catch (Exception ex) { Log.Fail(ex); }
        }
    }
}
