// Éléments communs de l'interface : couleurs, mise à l'échelle, appels Windows, journal.
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SimplerTasks
{
    static class Ui
    {
        public static readonly Color Ink = Color.FromArgb(0x1c, 0x27, 0x33);
        public static readonly Color Muted = Color.FromArgb(0x64, 0x74, 0x8b);
        public static readonly Color Line = Color.FromArgb(0xdb, 0xe2, 0xea);
        public static readonly Color Soft = Color.FromArgb(0xf4, 0xf7, 0xf9);
        public static readonly Color Accent = Color.FromArgb(0x0f, 0x76, 0x6e);
        public static readonly Color Alert = Color.FromArgb(0xb4, 0x53, 0x09);

        static float scale = 1f;

        public static void InitScale()
        {
            try { SetProcessDPIAware(); }
            catch (Exception) { /* absent hors Windows */ }
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
        }

        // Taille prévue à 100 %, adaptée à la mise à l'échelle de l'écran.
        public static int S(int px) { return (int)Math.Round(px * scale); }

        public static Font Font(float size, FontStyle style) { return new Font("Segoe UI", size, style); }

        public static Button Button(string text, bool primary)
        {
            Button b = new Button { Text = text, FlatStyle = FlatStyle.Flat, AutoSize = true, Cursor = Cursors.Hand };
            b.MinimumSize = new Size(S(90), S(32));
            b.BackColor = primary ? Accent : Color.White;
            b.ForeColor = primary ? Color.White : Ink;
            b.FlatAppearance.BorderColor = primary ? Accent : Line;
            return b;
        }

        public static void Prepare(Form f)
        {
            f.Font = Font(9.75f, FontStyle.Regular);
            f.BackColor = Color.White;
            f.ForeColor = Ink;
            f.TopMost = true;
            f.ShowInTaskbar = false;
            f.AutoScaleMode = AutoScaleMode.None;
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr w, string l);

        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);

        public static void AllowForeground()
        {
            try { AllowSetForegroundWindow(-1); }
            catch (Exception) { /* absent hors Windows */ }
        }

        public const int WmHotkey = 0x0312;

        public static bool RegisterToggleKey(IntPtr window, int id)
        {
            try { return RegisterHotKey(window, id, 0x1 | 0x2, (uint)Keys.Space); }   // Alt + Ctrl
            catch (Exception) { return false; }
        }

        public static void UnregisterToggleKey(IntPtr window, int id)
        {
            try { UnregisterHotKey(window, id); }
            catch (Exception) { /* absent hors Windows */ }
        }

        public static void BringToFront(IntPtr window)
        {
            try { SetForegroundWindow(window); }
            catch (Exception) { /* absent hors Windows */ }
        }

        // Texte grisé affiché dans un champ vide.
        public static void Placeholder(TextBox box, string text)
        {
            box.HandleCreated += delegate
            {
                try { SendMessage(box.Handle, 0x1501, (IntPtr)1, text); }
                catch (Exception) { /* absent hors Windows */ }
            };
        }
    }

    // Journal dans le dossier temporaire de l'utilisateur, toujours accessible en écriture.
    static class Log
    {
        public static readonly string FilePath = Path.Combine(Path.GetTempPath(), "SimplerTasks.log");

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
}
