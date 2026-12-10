// La fenêtre de revue (affichée par ui/review.html) : aperçu, copie vers Confluence, « Revue faite ».
using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SimplerTasks
{
    class ReviewForm : Form
    {
        readonly WebView2 view = new WebView2();
        readonly Action reviewed;
        readonly string html, text;

        public ReviewForm(Data data, Action reviewed)
        {
            this.reviewed = reviewed;
            html = Review.Html(data);
            text = Review.Text(data);

            Ui.Prepare(this);
            Text = "Ma revue";
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Ui.S(960), area.Width - Ui.S(60)), Math.Min(Ui.S(660), area.Height - Ui.S(80)));
            StartPosition = FormStartPosition.CenterScreen;

            view.Dock = DockStyle.Fill;
            view.DefaultBackgroundColor = Color.FromArgb(0xf5, 0xf7, 0xfa);
            Controls.Add(view);
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                await Web.Start(view);
                view.CoreWebView2.WebMessageReceived += Received;
                view.NavigateToString(Web.Resource("review.html").Replace("<!--PAGE-->", html));
                view.Focus();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;   // fenêtre refermée pendant le démarrage
                Log.Fail(ex);
                Close();
            }
        }

        void Received(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string message = e.TryGetWebMessageAsString();
            BeginInvoke((MethodInvoker)delegate
            {
                if (message == "copy") Copy();
                else if (message == "browser") OpenInBrowser();
                else if (message == "done") { reviewed(); Close(); }
                else if (message == "close") Close();
            });
        }

        void Say(string message)
        {
            view.ExecuteScriptAsync("say(" + new JavaScriptSerializer().Serialize(message) + ")");
        }

        void Copy()
        {
            try
            {
                DataObject data = new DataObject();
                data.SetData(DataFormats.Html, false, new MemoryStream(Review.ClipboardHtml(html)));
                data.SetData(DataFormats.UnicodeText, text);
                Clipboard.SetDataObject(data, true);
                Say("Copié. Colle dans Confluence avec Ctrl+V.");
            }
            catch (Exception ex)
            {
                Log.Write("Copie impossible : " + ex);
                Say("La copie a échoué : " + ex.Message);
            }
        }

        void OpenInBrowser()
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
