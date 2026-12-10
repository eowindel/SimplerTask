// Données et règles de SimplerTasks, sans aucune interface : testables hors Windows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace SimplerTasks
{
    public enum Status { AVenir, EnCours, EnAttente, Bloque, Termine }

    public enum DueLevel { None, Far, Week, Soon, Late }

    public class Topic
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Title = "";
        public Status Status = Status.AVenir;
        public bool Star;
        public string Goal = "";
        public string Now = "";
        public string Next = "";
        public string Alert = "";
        public string Notes = "";
        public string Due = "";      // aaaa-mm-jj, ou vide
        public string Done = "";     // aaaa-mm-jj, ou vide
        public bool Reviewed;        // terminé et déjà présenté dans une revue

        public bool IsOpen { get { return Status != Status.Termine; } }
        public bool IsActive { get { return Status == Status.EnCours || Status == Status.EnAttente || Status == Status.Bloque; } }

        public Topic Clone() { return (Topic)MemberwiseClone(); }

        public void SetStatus(Status status, DateTime today)
        {
            if (status == Status) return;
            Status = status;
            Reviewed = false;
            Done = status == Status.Termine ? Dates.ToIso(today) : "";
            if (status == Status.Termine) Star = false;
        }
    }

    public class Settings
    {
        public string Screen = "";   // nom de l'écran choisi, vide = principal
        public bool Animations = true;
    }

    public class Data
    {
        public int Schema = 1;
        public Settings Settings = new Settings();
        public List<Topic> Topics = new List<Topic>();

        public const int MaxStars = 3;

        public IEnumerable<Topic> Priorities() { return Topics.Where(t => t.IsOpen && t.Star); }
        public IEnumerable<Topic> Active() { return Topics.Where(t => t.IsActive); }
        public IEnumerable<Topic> Upcoming() { return Topics.Where(t => t.Status == Status.AVenir); }
        public IEnumerable<Topic> Recent() { return Topics.Where(t => !t.IsOpen && !t.Reviewed); }

        public Topic Add(string title, bool alreadyDone, DateTime today)
        {
            Topic t = new Topic { Title = title.Trim() };
            if (alreadyDone) t.SetStatus(Status.Termine, today);
            Topics.Add(t);
            return t;
        }

        // Faux si le sujet ne peut pas devenir une priorité (limite atteinte ou sujet terminé).
        public bool ToggleStar(Topic t)
        {
            if (!t.Star && (!t.IsOpen || Priorities().Count() >= MaxStars)) return false;
            t.Star = !t.Star;
            return true;
        }

        // Applique la fiche saisie dans la colonne. Faux si le sujet n'existe plus ou si le titre est vide.
        public bool Update(string id, IDictionary<string, object> fields, DateTime today)
        {
            Topic t = Topics.FirstOrDefault(x => x.Id == id);
            string title = Field(fields, "title");
            if (t == null || title.Length == 0) return false;
            t.Title = title;
            t.Goal = Field(fields, "goal");
            t.Now = Field(fields, "now");
            t.Next = Field(fields, "next");
            t.Alert = Field(fields, "alert");
            t.Notes = Field(fields, "notes");
            DateTime date;
            t.Due = Dates.TryParse(Field(fields, "due"), out date) ? Dates.ToIso(date) : "";
            int status;
            if (int.TryParse(Field(fields, "status"), out status) && Enum.IsDefined(typeof(Status), status))
                t.SetStatus((Status)status, today);
            return true;
        }

        static string Field(IDictionary<string, object> fields, string name)
        {
            object value;
            return fields.TryGetValue(name, out value) && value != null ? value.ToString().Trim() : "";
        }

        public void MarkReviewed()
        {
            foreach (Topic t in Recent().ToList()) t.Reviewed = true;
        }
    }

    public static class Dates
    {
        public static string ToIso(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }

        public static bool TryParse(string iso, out DateTime d)
        {
            return DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
        }

        // « 08/01 » ou « 08/01/2027 ».
        public static string Short(string iso, bool year)
        {
            DateTime d;
            return TryParse(iso, out d) ? d.ToString(year ? "dd'/'MM'/'yyyy" : "dd'/'MM", CultureInfo.InvariantCulture) : "";
        }

        public static DueLevel Level(Topic t, DateTime today)
        {
            DateTime d;
            if (!t.IsOpen || !TryParse(t.Due, out d)) return DueLevel.None;
            int days = (d - today.Date).Days;
            if (days < 0) return DueLevel.Late;
            if (days <= 2) return DueLevel.Soon;
            return days <= 7 ? DueLevel.Week : DueLevel.Far;
        }
    }

    // Fichier XML, écrit d'abord à côté puis substitué : une coupure ne laisse jamais un fichier à moitié écrit.
    public class Store
    {
        public readonly string FilePath;
        public string Warning;   // à montrer à l'utilisateur après le chargement

        public Store(string filePath) { FilePath = filePath; }

        string Backup { get { return FilePath + ".bak"; } }

        public Data Load()
        {
            Warning = null;
            if (!File.Exists(FilePath) && !File.Exists(Backup)) return new Data();

            // Une erreur d'accès (fichier verrouillé…) remonte telle quelle : le contenu n'est pas en cause.
            if (File.Exists(FilePath))
            {
                try { return Read(FilePath); }
                catch (InvalidOperationException)
                {
                    string aside = FilePath + ".illisible-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    File.Move(FilePath, aside);
                    Warning = "Le fichier de données était illisible. Il a été mis de côté :\n" + aside;
                }
            }

            if (File.Exists(Backup))
            {
                try
                {
                    Data data = Read(Backup);
                    Warning = (Warning == null ? "Fichier de données absent." : Warning) + "\n\nLa copie de secours a été reprise.";
                    return data;
                }
                catch (InvalidOperationException) { Warning += "\n\nLa copie de secours est illisible aussi."; }
            }
            return new Data();
        }

        static Data Read(string path)
        {
            using (FileStream stream = File.OpenRead(path))
                return (Data)new XmlSerializer(typeof(Data)).Deserialize(stream);
        }

        public void Save(Data data)
        {
            string temp = FilePath + ".tmp";
            using (FileStream stream = File.Create(temp))
            {
                new XmlSerializer(typeof(Data)).Serialize(stream, data);
                stream.Flush(true);
            }
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, Backup);
            else File.Move(temp, FilePath);
        }
    }
}
