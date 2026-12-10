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
                { "animations", data.Settings.Animations }
            };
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
                { "next", t.IsOpen ? t.Next.Trim() : "" }
            }).ToList();
            if (items.Count > 0) sections.Add(new Dictionary<string, object> { { "title", title }, { "kind", kind }, { "items", items } });
        }
    }
}
