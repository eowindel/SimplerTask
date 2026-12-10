// La page de revue : mêmes sections et même HTML que la maquette. Tout le format Confluence est ici.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SimplerTasks
{
    public static class Review
    {
        public static string Label(Status s)
        {
            switch (s)
            {
                case Status.EnCours: return "En cours";
                case Status.EnAttente: return "En attente";
                case Status.Bloque: return "Bloqué";
                case Status.Termine: return "Terminé";
                default: return "À venir";
            }
        }

        // Nom de couleur Confluence, fond et texte.
        public static string[] Pill(Status s)
        {
            switch (s)
            {
                case Status.EnCours: return new[] { "blue", "#deebff", "#0747a6" };
                case Status.EnAttente: return new[] { "yellow", "#fff0b3", "#172b4d" };
                case Status.Bloque: return new[] { "red", "#ffebe6", "#bf2600" };
                case Status.Termine: return new[] { "green", "#e3fcef", "#006644" };
                default: return new[] { "neutral", "#dfe1e6", "#253858" };
            }
        }

        static string Esc(string s)
        {
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;")
                    .Replace("\r\n", "<br>").Replace("\n", "<br>");
        }

        static string List(IEnumerable<string> items)
        {
            string body = string.Concat(items.Select(i => "<li>" + i + "</li>").ToArray());
            return body.Length > 0 ? "<ul>" + body + "</ul>" : "<p>Rien à signaler.</p>";
        }

        static string Upcoming(Topic t)
        {
            return t.Title + (t.Due.Length > 0 ? " (prévu le " + Dates.Short(t.Due, true) + ")" : "");
        }

        static IEnumerable<Topic> Alerts(Data d) { return d.Topics.Where(t => t.IsOpen && t.Alert.Trim().Length > 0); }

        public static string Html(Data d)
        {
            StringBuilder h = new StringBuilder();
            h.Append("<h3>Mes 3 priorités</h3>").Append(List(d.Priorities().Select(t => Esc(t.Title))));
            h.Append("<h3>Activités en cours</h3><table border=\"1\" cellpadding=\"5\" style=\"border-collapse:collapse\"><tbody>");
            h.Append("<tr><th>Sujet</th><th>Objectif</th><th>Statut</th><th>Ce que je fais actuellement</th><th>Prochaine étape</th></tr>");
            foreach (Topic t in d.Active())
            {
                string[] pill = Pill(t.Status);
                h.Append("<tr><td>").Append(Esc(t.Title)).Append("</td><td>").Append(Esc(t.Goal)).Append("</td><td>");
                h.Append("<span data-node-type=\"status\" data-color=\"").Append(pill[0]).Append("\" style=\"background-color:")
                 .Append(pill[1]).Append(";color:").Append(pill[2]).Append(";font-weight:bold\">")
                 .Append(Label(t.Status).ToUpperInvariant()).Append("</span>");
                h.Append("</td><td>").Append(Esc(t.Now)).Append("</td><td>").Append(Esc(t.Next)).Append("</td></tr>");
            }
            h.Append("</tbody></table>");
            h.Append("<h3>Arbitrages / alertes</h3>").Append(List(Alerts(d).Select(t => "<strong>" + Esc(t.Title) + "</strong> : " + Esc(t.Alert))));
            h.Append("<h3>Réalisé récemment</h3>").Append(List(d.Recent().Select(t => Esc(t.Title))));
            h.Append("<h3>À venir</h3>").Append(List(d.Upcoming().Select(t => Esc(Upcoming(t)))));
            return h.ToString();
        }

        public static string Text(Data d)
        {
            StringBuilder s = new StringBuilder();
            Section(s, "Mes 3 priorités", d.Priorities().Select(t => t.Title));
            Section(s, "Activités en cours", d.Active().Select(t => string.Join(" | ", new[] { t.Title, t.Goal, Label(t.Status), t.Now, t.Next })));
            Section(s, "Arbitrages / alertes", Alerts(d).Select(t => t.Title + " : " + t.Alert));
            Section(s, "Réalisé récemment", d.Recent().Select(t => t.Title));
            Section(s, "À venir", d.Upcoming().Select(t => Upcoming(t)));
            return s.ToString();
        }

        static void Section(StringBuilder s, string title, IEnumerable<string> lines)
        {
            s.Append(title).Append("\r\n");
            foreach (string line in lines) s.Append("- ").Append(line.Replace("\r\n", " ").Replace("\n", " ")).Append("\r\n");
            s.Append("\r\n");
        }

        public static string Document(string fragment)
        {
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Ma revue</title><style>"
                 + "body{font:14px 'Segoe UI',sans-serif;margin:16px;color:#1c2733}h3{margin:18px 0 6px}"
                 + "table{border-collapse:collapse;width:100%}th,td{border:1px solid #dbe2ea;padding:5px 8px;text-align:left;vertical-align:top}"
                 + "th{background:#f4f7f9}</style></head><body>" + fragment + "</body></html>";
        }

        // Format « HTML » du presse-papiers Windows : un en-tête dont les positions sont comptées en octets UTF-8.
        public static byte[] ClipboardHtml(string fragment)
        {
            const string header = "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n";
            const string before = "<html><head><meta charset=\"utf-8\"></head><body><!--StartFragment-->";
            const string after = "<!--EndFragment--></body></html>";
            int startHtml = string.Format(header, 0, 0, 0, 0).Length;
            int startFragment = startHtml + Encoding.UTF8.GetByteCount(before);
            int endFragment = startFragment + Encoding.UTF8.GetByteCount(fragment);
            int endHtml = endFragment + Encoding.UTF8.GetByteCount(after);
            return Encoding.UTF8.GetBytes(string.Format(header, startHtml, endHtml, startFragment, endFragment) + before + fragment + after);
        }
    }
}
