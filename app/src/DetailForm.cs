// La fiche d'un sujet. On travaille sur une copie, appliquée à l'enregistrement.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace SimplerTasks
{
    class DetailForm : Form
    {
        readonly Topic topic;
        readonly Action changed;
        readonly TableLayoutPanel grid = new TableLayoutPanel();
        readonly TextBox title, goal, now, next, alert, notes;
        readonly ComboBox status = new ComboBox();
        readonly DateTimePicker due = new DateTimePicker();

        public DetailForm(Data data, Topic topic, Action changed)
        {
            this.topic = topic;
            this.changed = changed;

            Ui.Prepare(this);
            Text = "Détail du sujet";
            ClientSize = new Size(Ui.S(520), Math.Min(Ui.S(620), Screen.PrimaryScreen.WorkingArea.Height - Ui.S(60)));
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = MaximizeBox = false;

            grid.Dock = DockStyle.Fill;
            grid.AutoScroll = true;
            grid.ColumnCount = 1;
            grid.Padding = new Padding(Ui.S(12));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            title = Field("Sujet", topic.Title, 1);

            Label("Statut");
            status.DropDownStyle = ComboBoxStyle.DropDownList;
            status.Dock = DockStyle.Top;
            foreach (Status s in Enum.GetValues(typeof(Status))) status.Items.Add(Review.Label(s));
            status.SelectedIndex = (int)topic.Status;
            grid.Controls.Add(status);

            Label("Date prévisionnelle (cocher pour en fixer une)");
            due.Format = DateTimePickerFormat.Short;
            due.ShowCheckBox = true;
            due.Width = Ui.S(180);
            DateTime date;
            bool hasDate = Dates.TryParse(topic.Due, out date);
            due.Value = hasDate ? date : DateTime.Today;
            due.Checked = hasDate;
            grid.Controls.Add(due);

            goal = Field("Objectif", topic.Goal, 2);
            now = Field("Ce que je fais actuellement", topic.Now, 2);
            next = Field("Prochaine étape", topic.Next, 2);
            alert = Field("⚠ Arbitrage ou alerte (laisser vide si aucun)", topic.Alert, 2);
            notes = Field("Notes personnelles (jamais copiées dans la revue)", topic.Notes, 4);

            FlowLayoutPanel buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(Ui.S(8)) };
            Button save = Ui.Button("Enregistrer", true);
            save.Click += delegate { Apply(null); };
            Button cancel = Ui.Button("Annuler", false);
            cancel.Click += delegate { Close(); };
            Button done = Ui.Button("Marquer terminé", false);
            done.Click += delegate { Apply(Status.Termine); };
            Button delete = Ui.Button("Supprimer", false);
            delete.Click += delegate
            {
                if (MessageBox.Show(this, "Supprimer « " + topic.Title + " » ?", "SimplerTasks", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                data.Topics.Remove(topic);
                changed();
                Close();
            };
            buttons.Controls.AddRange(new Control[] { save, cancel, done, delete });
            CancelButton = cancel;

            Controls.Add(grid);
            Controls.Add(buttons);
        }

        void Label(string text)
        {
            grid.Controls.Add(new Label { Text = text, AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(3, Ui.S(8), 3, 0) });
        }

        TextBox Field(string label, string value, int lines)
        {
            Label(label);
            TextBox box = new TextBox { Dock = DockStyle.Top, Text = value.Replace("\r\n", "\n").Replace("\n", "\r\n") };
            if (lines > 1)
            {
                box.Multiline = true;
                box.AcceptsReturn = true;
                box.ScrollBars = ScrollBars.Vertical;
                box.Height = Ui.S(18 * lines + 8);
            }
            grid.Controls.Add(box);
            return box;
        }

        void Apply(Status? forced)
        {
            if (title.Text.Trim().Length == 0) { MessageBox.Show(this, "Le sujet doit avoir un titre.", "SimplerTasks"); return; }
            topic.Title = title.Text.Trim();
            topic.Goal = goal.Text.Trim();
            topic.Now = now.Text.Trim();
            topic.Next = next.Text.Trim();
            topic.Alert = alert.Text.Trim();
            topic.Notes = notes.Text.Trim();
            topic.Due = due.Checked ? Dates.ToIso(due.Value) : "";
            topic.SetStatus(forced.HasValue ? forced.Value : (Status)status.SelectedIndex, DateTime.Today);
            changed();
            Close();
        }
    }
}
