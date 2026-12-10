// Tests de la logique, exécutés par build.sh avec mono.
using System;
using System.IO;
using System.Linq;
using System.Text;
using SimplerTasks;

static class Tests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (!ok) { failures++; Console.WriteLine("ÉCHEC : " + what); }
    }

    static int Main()
    {
        DateTime today = new DateTime(2026, 12, 10);

        Data d = new Data();
        Topic a = d.Add("  Éléphant <b> & \"accents\" ", false, today);
        Topic b = d.Add("Déjà fait", true, today);
        Topic c = d.Add("C", false, today);
        Topic e = d.Add("D", false, today);
        Topic f = d.Add("E", false, today);
        Check(a.Title == "Éléphant <b> & \"accents\"", "titre nettoyé");
        Check(b.Status == Status.Termine && b.Done == "2026-12-10", "ajout déjà fait");

        // Priorités
        Check(d.ToggleStar(a) && d.ToggleStar(c) && d.ToggleStar(e), "trois priorités");
        Check(!d.ToggleStar(f) && !f.Star, "quatrième priorité refusée");
        Check(!d.ToggleStar(b), "pas de priorité sur un sujet terminé");
        e.SetStatus(Status.Termine, today);
        Check(!e.Star && d.ToggleStar(f), "terminer libère une priorité");

        // Couleurs des dates
        int[] days = { -1, 0, 2, 3, 7, 8 };
        DueLevel[] levels = { DueLevel.Late, DueLevel.Soon, DueLevel.Soon, DueLevel.Week, DueLevel.Week, DueLevel.Far };
        for (int i = 0; i < days.Length; i++)
        {
            c.Due = Dates.ToIso(today.AddDays(days[i]));
            Check(Dates.Level(c, today) == levels[i], "niveau à " + days[i] + " jours");
        }
        b.Due = "2026-12-01";
        Check(Dates.Level(b, today) == DueLevel.None, "pas de couleur sur un sujet terminé");

        // Revue
        a.SetStatus(Status.Bloque, today);
        a.Alert = "Besoin d'aide\r\nvite";
        b.Alert = "ancienne alerte";
        c.Due = "2027-01-08";
        string html = Review.Html(d);
        Check(html.Contains("Éléphant &lt;b&gt; &amp; &quot;accents&quot;"), "texte échappé");
        Check(html.Contains("data-color=\"red\"") && html.Contains(">BLOQUÉ</span>"), "statut dans le tableau");
        Check(html.Contains("Besoin d'aide<br>vite") && !html.Contains("ancienne alerte"), "alertes des sujets ouverts seulement");
        Check(html.Contains("C (prévu le 08/01/2027)"), "à venir avec date");
        Check(html.Contains("<li>Déjà fait</li>"), "réalisé récemment");
        d.MarkReviewed();
        Check(!Review.Html(d).Contains("Déjà fait") && !Review.Text(d).Contains("Déjà fait"), "retiré après la revue");

        // Presse-papiers : les positions sont des octets
        byte[] clip = Review.ClipboardHtml("<p>é à ç</p>");
        string all = Encoding.UTF8.GetString(clip);
        int start = Position(all, "StartFragment:"), end = Position(all, "EndFragment:");
        Check(Encoding.UTF8.GetString(clip, start, end - start) == "<p>é à ç</p>", "positions du fragment");
        Check(Position(all, "EndHTML:") == clip.Length, "fin du HTML");
        Check(Encoding.UTF8.GetString(clip, Position(all, "StartHTML:"), 6) == "<html>", "début du HTML");

        // Fiche
        var fields = new System.Collections.Generic.Dictionary<string, object> {
            { "title", " Nouveau titre " }, { "status", 4 }, { "due", "2027-02-01" }, { "goal", "but" }, { "now", "" }, { "next", null }, { "alert", "" }, { "notes", "n\nm" } };
        Check(d.Update(f.Id, fields, today), "fiche enregistrée");
        Check(f.Title == "Nouveau titre" && f.Status == Status.Termine && !f.Star && f.Due == "2027-02-01" && f.Next == "" && f.Notes == "n\nm", "contenu de la fiche");
        fields["title"] = "  ";
        Check(!d.Update(f.Id, fields, today) && f.Title == "Nouveau titre", "titre vide refusé");
        fields["title"] = "x"; fields["status"] = 99; fields["due"] = "pas une date";
        Check(d.Update(f.Id, fields, today) && f.Status == Status.Termine && f.Due == "", "valeurs invalides ignorées");
        Check(!d.Update("inconnu", fields, today), "sujet inconnu");
        Check(ViewState.Releases("# T\r\n## [1.0.0] — x\r\n### A\r\n- un\r\n  suite\r\n- deux\r\n").Count == 1, "notes de version");

        // Enregistrement
        string folder = Path.Combine(Path.GetTempPath(), "st-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            Store store = new Store(Path.Combine(folder, "SimplerTasks.xml"));
            Check(store.Load().Topics.Count == 0 && store.Warning == null, "premier lancement");
            a.Notes = "ligne 1\nligne 2 — é";
            store.Save(d);
            store.Save(d);
            Check(File.Exists(store.FilePath + ".bak"), "copie de secours");
            Data back = store.Load();
            Check(back.Topics.Count == d.Topics.Count, "nombre de sujets relus");
            Check(back.Topics[0].Notes == a.Notes && back.Topics[0].Title == a.Title && back.Topics[0].Status == Status.Bloque, "contenu relu");
            Check(back.Topics[0].Goal == "" && back.Topics.Single(t => t.Title == "Déjà fait").Reviewed, "champs vides et indicateurs");

            File.WriteAllText(store.FilePath, "<cassé");
            Data recovered = store.Load();
            Check(recovered.Topics.Count == d.Topics.Count && store.Warning != null, "reprise de la copie de secours");
            Check(Directory.GetFiles(folder, "*.illisible-*").Length == 1, "fichier illisible conservé");
        }
        finally { Directory.Delete(folder, true); }

        Console.WriteLine(failures == 0 ? "Tests : tout passe." : "Tests : " + failures + " échec(s).");
        return failures == 0 ? 0 : 1;
    }

    static int Position(string header, string key)
    {
        return int.Parse(header.Substring(header.IndexOf(key) + key.Length, 10));
    }
}
