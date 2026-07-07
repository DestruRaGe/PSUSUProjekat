using DataConcentrator;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace ScadaGUI
{
    /// <summary>
    /// Interaction logic for AlarmsWindow.xaml
    /// </summary>
    // Ovaj prozor se otvara klikom na "Details" dugme za neki AI tag.
    // Prikazuje sve alarme tog taga i dozvoljava dodavanje/acknowledge/uklanjanje.
    public partial class AlarmsWindow : Window
    {
        private readonly AnalogInput tag;

        // lokalna kopija alarma za prikaz u DataGrid-u (ObservableCollection da se UI sam osvezi)
        private readonly ObservableCollection<Alarm> alarms;

        public AlarmsWindow(AnalogInput tag)
        {
            InitializeComponent();

            this.tag = tag;
            titleText.Text = $"Alarms for {tag.Name} ({tag.Description})";

            alarms = new ObservableCollection<Alarm>(tag.Alarms);
            alarmsGrid.ItemsSource = alarms;
        }

        // Otvara AddWindow vec podesen na "Alarm" tip i ovaj konkretan tag
        private void AddAlarm_Click(object sender, RoutedEventArgs e)
        {
            AddWindow window = new AddWindow(tag) { Owner = this };

            if (window.ShowDialog() == true)
            {
                // ponovo popunjavamo listu iz tag.Alarms (tamo je novi alarm vec dodat u AddWindow-u)
                alarms.Clear();
                foreach (Alarm alarm in tag.Alarms)
                {
                    alarms.Add(alarm);
                }
            }
        }

        // Prevodi selektovani alarm iz Active u Acknowledged stanje (zuto umesto crveno)
        private void Acknowledge_Click(object sender, RoutedEventArgs e)
        {
            if (!(alarmsGrid.SelectedItem is Alarm alarm))
            {
                MessageBox.Show("Izaberite alarm.", "Acknowledge", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (alarm.State != eAlarmState.Active)
            {
                return; // ima smisla samo ako je trenutno Active
            }

            alarm.State = eAlarmState.Acknowledged;
            ContextClass.Instance.SaveChanges();

            // obavestavamo tag da mu se promenila boja signalizacije u glavnoj tabeli
            tag.NotifyAlarmZoneColorChanged();

            Logger.Log($"Alarm '{alarm.Name}' acknowledge-ovan na tagu '{tag.Name}'.");
        }

        // Brise selektovani alarm i iz baze i iz kolekcije taga
        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (!(alarmsGrid.SelectedItem is Alarm alarm))
            {
                MessageBox.Show("Izaberite alarm.", "Remove", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Da li ste sigurni da zelite da uklonite alarm '{alarm.Name}'?",
                "Uklanjanje alarma", MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            tag.Alarms.Remove(alarm);
            ContextClass.Instance.Alarms.Remove(alarm);
            ContextClass.Instance.SaveChanges();

            tag.NotifyAlarmZoneColorChanged();

            Logger.Log($"Alarm '{alarm.Name}' uklonjen sa taga '{tag.Name}'.");

            alarms.Remove(alarm);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
