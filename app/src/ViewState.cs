// Ce que la page de la colonne doit afficher.
using System;
using System.Collections.Generic;
using System.Linq;

namespace SimplerTasks
{
    public static class ViewState
    {
        public static Dictionary<string, object> Build(Data data, DateTime today, string version, bool unread)
        {
            List<object> sections = new List<object>();
            Add(sections, "Priorités", "priority", data.Priorities(), today);
            Add(sections, "En cours", "active", data.Active().Where(t => !t.Star), today);
            Add(sections, "À venir", "upcoming", data.Upcoming().Where(t => !t.Star), today);
            Add(sections, "Terminé depuis la dernière revue", "done", data.Recent(), today);
            return new Dictionary<string, object>
            {
                { "sections", sections },
                { "counts", data.Active().Count() + " en cours · " + data.Upcoming().Count() + " à venir" },
                { "version", version },
                { "unread", unread },
                { "animations", data.Settings.Animations },
                { "statuses", Enum.GetValues(typeof(Status)).Cast<Status>().Select(s => Review.Label(s)).ToList() }
            };
        }

        // Notes de version : « ## » une version, « ### » une rubrique, « - » une puce.
        public static List<object> Releases(string changelog)
        {
            List<object> releases = new List<object>();
            List<object> groups = null;
            List<string> items = null;
            foreach (string raw in changelog.Split(new[] { '\n' }))
            {
                string line = raw.TrimEnd(new[] { '\r' });
                if (line.StartsWith("## "))
                {
                    groups = new List<object>();
                    items = null;
                    releases.Add(new Dictionary<string, object> { { "title", line.Substring(3).Replace("[", "").Replace("]", "") }, { "groups", groups } });
                }
                else if (groups != null && line.StartsWith("### "))
                {
                    items = new List<string>();
                    groups.Add(new Dictionary<string, object> { { "title", line.Substring(4) }, { "items", items } });
                }
                else if (items != null && line.StartsWith("- ")) items.Add(line.Substring(2));
                else if (items != null && items.Count > 0 && line.Trim().Length > 0) items[items.Count - 1] += " " + line.Trim();
            }
            return releases;
        }

        static void Add(List<object> sections, string title, string kind, IEnumerable<Topic> topics, DateTime today)
        {
            List<object> items = topics.Select(t => (object)new Dictionary<string, object>
            {
                { "id", t.Id },
                { "title", t.Title },
                { "star", t.Star },
                { "label", Review.Label(t.Status) },
                { "color", Review.Pill(t.Status)[0] },
                { "due", t.IsOpen ? Dates.Short(t.Due, false) : "" },
                { "level", Dates.Level(t, today).ToString().ToLowerInvariant() },
                { "alert", t.IsOpen ? t.Alert.Trim() : "" },
                { "next", t.IsOpen ? t.Next.Trim() : "" },
                { "fields", new Dictionary<string, object>
                    {
                        { "title", t.Title }, { "status", (int)t.Status }, { "due", t.Due }, { "goal", t.Goal },
                        { "now", t.Now }, { "next", t.Next }, { "alert", t.Alert }, { "notes", t.Notes }
                    } }
            }).ToList();
            if (items.Count > 0) sections.Add(new Dictionary<string, object> { { "title", title }, { "kind", kind }, { "items", items } });
        }
    }
}
