// Aperçu de la revue, copie vers Confluence et « Revue faite ».
using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace SimplerTasks
{
    class ReviewForm : Form
    {
        readonly Label info = new Label();

        public ReviewForm(Data data, Action reviewed)
        {
            string html = Review.Html(data);
            string text = Review.Text(data);

            Ui.Prepare(this);
            Text = "Ma revue";
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Ui.S(940), area.Width - Ui.S(60)), Math.Min(Ui.S(640), area.Height - Ui.S(80)));
            StartPosition = FormStartPosition.CenterScreen;

            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(Ui.S(8)) };
            Button copy = Ui.Button("Copier pour Confluence", true);
            copy.Click += delegate { Copy(html, text); };
            Button browser = Ui.Button("Ouvrir dans le navigateur", false);
            browser.Click += delegate { OpenInBrowser(html); };
            Button done = Ui.Button("Revue faite", false);
            done.Click += delegate
            {
                if (MessageBox.Show(this, "Retirer les sujets terminés de « Réalisé récemment » ?", "Revue faite", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                reviewed();
                Close();
            };
            info.AutoSize = true;
            info.ForeColor = Ui.Muted;
            info.Margin = new Padding(Ui.S(8), Ui.S(10), 0, 0);
            bar.Controls.AddRange(new Control[] { copy, browser, done, info });

            Control preview;
            try
            {
                preview = new WebBrowser
                {
                    DocumentText = Review.Document(html),
                    AllowWebBrowserDrop = false,
                    IsWebBrowserContextMenuEnabled = false
                };
            }
            catch (Exception ex)
            {
                // Sans composant web, l'aperçu en texte suffit : la copie reste complète.
                Log.Write("Aperçu web indisponible : " + ex.Message);
                preview = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Text = text };
            }
            preview.Dock = DockStyle.Fill;

            Controls.Add(preview);
            Controls.Add(bar);
        }

        void Copy(string html, string text)
        {
            try
            {
                DataObject data = new DataObject();
                data.SetData(DataFormats.Html, false, new MemoryStream(Review.ClipboardHtml(html)));
                data.SetData(DataFormats.UnicodeText, text);
                Clipboard.SetDataObject(data, true);
                info.Text = "Copié. Colle dans Confluence avec Ctrl+V.";
            }
            catch (Exception ex)
            {
                Log.Write("Copie impossible : " + ex);
                info.Text = "La copie a échoué : " + ex.Message;
            }
        }

        void OpenInBrowser(string html)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "SimplerTasks-revue.html");
                File.WriteAllText(path, Review.Document(html), Encoding.UTF8);
                System.Diagnostics.Process.Start(path);
            }
            catch (Exception ex) { Log.Fail(ex); }
        }
    }
}
