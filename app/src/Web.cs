// Démarrage commun des vues web (WebView2).
using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SimplerTasks
{
    static class Web
    {
        public static async Task Start(WebView2 view)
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
            view.CoreWebView2.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs e) { Log.Write("Moteur web arrêté : " + e.ProcessFailedKind); };
        }

        public static string Resource(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }
    }
}
