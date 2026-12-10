// Point d'entrée : une seule instance, emplacement des données, journal.
using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

// Ces attributs deviennent les « détails » du fichier, lus par Porta[b]l Apps.
[assembly: AssemblyTitle("SimplerTasks")]
[assembly: AssemblyProduct("SimplerTasks")]
[assembly: AssemblyDescription("Noter ses sujets à la volée et préparer sa revue d'activité.")]
[assembly: AssemblyCompany("casarou")]
[assembly: AssemblyCopyright("© 2026 casarou — Licence MIT")]
[assembly: AssemblyVersion("0.3.0.0")]
[assembly: AssemblyFileVersion("0.3.0.0")]
[assembly: AssemblyInformationalVersion("0.3.0")]

namespace SimplerTasks
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log.Write("ERREUR : " + e.ExceptionObject); };
            Log.Write("Démarrage " + Application.ProductVersion + " depuis " + Application.ExecutablePath);
            try { Run(); }
            catch (Exception ex) { Log.Fail(ex); }
        }

        static void Run()
        {
            bool first;
            using (Mutex mutex = new Mutex(true, @"Local\SimplerTasks", out first))
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SimplerTasks.Afficher"))
            {
                // Déjà lancé : on demande à la première instance de se montrer.
                // Cette instance, lancée par l'utilisateur, lui cède le droit de prendre le premier plan.
                if (!first) { Ui.AllowForeground(); show.Set(); return; }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log.Fail(e.Exception); };
                Ui.InitScale();

                Store store = new Store(Path.Combine(DataFolder(), "SimplerTasks.xml"));
                Data data = store.Load();
                if (store.Warning != null) MessageBox.Show(store.Warning, "SimplerTasks");

                MainForm form = new MainForm(store, data);
                IntPtr handle = form.Handle;   // nécessaire pour recevoir la demande d'affichage
                RegisteredWaitHandle wait = ThreadPool.RegisterWaitForSingleObject(show,
                    delegate { form.BeginInvoke((MethodInvoker)delegate { form.Reveal(); }); }, null, Timeout.Infinite, false);

                Application.Run(form);
                wait.Unregister(null);
                Log.Write("Fermeture normale");
            }
        }

        // À côté du programme ; dans le profil si ce dossier est en lecture seule.
        static string DataFolder()
        {
            string beside = Application.StartupPath;
            if (File.Exists(Path.Combine(beside, "SimplerTasks.xml"))) return beside;
            try
            {
                string probe = Path.Combine(beside, "SimplerTasks.essai");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return beside;
            }
            catch (Exception ex)
            {
                Log.Write("Dossier du programme en lecture seule : " + ex.Message);
                string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SimplerTasks");
                Directory.CreateDirectory(profile);
                return profile;
            }
        }
    }
}
