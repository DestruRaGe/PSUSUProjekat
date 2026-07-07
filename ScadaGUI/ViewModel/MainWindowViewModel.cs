using DataConcentrator;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace ScadaGUI.ViewModel
{
    // ViewModel za MainWindow - ovde je sva "logika" glavnog prozora, a MainWindow.xaml
    // samo prikazuje podatke preko Binding-a (klasican MVVM pristup, kao u vezbama 7-8).
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private Tag selectedTag;
        private string latestAlarmMessage;

        // lista svih tagova koja se prikazuje u DataGrid-u - ObservableCollection
        // sama obavestava UI kad se doda/ukloni element (ne treba rucno rezveznje)
        public ObservableCollection<Tag> Tags { get; set; }

        // trenutno selektovan red u tabeli - vezano za DataGrid.SelectedItem
        public Tag SelectedTag
        {
            get { return selectedTag; }
            set { selectedTag = value; OnPropertyChanged(nameof(SelectedTag)); }
        }

        // tekst poruke poslednjeg alarma - prikazuje se u donjem delu prozora
        public string LatestAlarmMessage
        {
            get { return latestAlarmMessage; }
            set { latestAlarmMessage = value; OnPropertyChanged(nameof(LatestAlarmMessage)); }
        }

        // Sve komande na dugmadima u MainWindow.xaml
        public RelayCommand AddCommand { get; }
        public RelayCommand RemoveCommand { get; }
        public RelayCommand DetailsCommand { get; }
        public RelayCommand WriteCommand { get; }
        public RelayCommand ToggleScanCommand { get; }
        public RelayCommand ReportCommand { get; }
        public RelayCommand ExportConfigCommand { get; }
        public RelayCommand ImportConfigCommand { get; }

        public MainWindowViewModel()
        {
            // pokrece PLC Simulator (lazy singleton) cim se aplikacija podigne,
            // da ne cekamo da korisnik prvi put nesto uradi
            var warmup = PLC.Instance;

            // ucitavamo sve postojece tagove iz baze u kolekciju koju UI prikazuje
            List<Tag> tagsFromDb = ContextClass.Instance.Tags.ToList();
            Tags = new ObservableCollection<Tag>(tagsFromDb);

            foreach (Tag tag in Tags)
            {
                WireUpTag(tag);
            }

            // Za svaku komandu prosledjujemo metodu koja se izvrsava (OnAdd, OnRemove...)
            // a za neke i uslov kada dugme sme da se klikne (npr Remove samo ako je nesto selektovano)
            AddCommand = new RelayCommand(OnAdd);
            RemoveCommand = new RelayCommand(OnRemove, param => SelectedTag != null);
            DetailsCommand = new RelayCommand(OnDetails, param => SelectedTag is AnalogInput);
            WriteCommand = new RelayCommand(OnWrite, param => SelectedTag is AnalogOutput || SelectedTag is DigitalOutput);
            ToggleScanCommand = new RelayCommand(OnToggleScan, param => SelectedTag is AnalogInput || SelectedTag is DigitalInput);
            ReportCommand = new RelayCommand(OnReport);
            ExportConfigCommand = new RelayCommand(OnExportConfig);
            ImportConfigCommand = new RelayCommand(OnImportConfig);

            Logger.Log("Aplikacija pokrenuta.");
        }

        // Kad se ucita/doda novi tag, treba ga "provuci" kroz ovu metodu da bi:
        // - AnalogInput mogao da javi kada mu se alarm aktivira (event)
        // - ako je OnScan=true, odmah pokrenula nit za skeniranje
        private void WireUpTag(Tag tag)
        {
            if (tag is AnalogInput ai)
            {
                ai.AlarmActivated += OnAlarmActivated;
                if (ai.OnScan)
                {
                    ai.StartScan();
                }
            }
            else if (tag is DigitalInput di)
            {
                if (di.OnScan)
                {
                    di.StartScan();
                }
            }
        }

        // Ovo se poziva iz pozadinske niti (scan thread) kada se neki alarm aktivira!
        // Zato MORAMO da predjemo na UI nit preko Dispatcher.BeginInvoke - WPF ne dozvoljava
        // da se elementi interfejsa (ili cak podaci vezani za njih) menjaju direktno iz druge niti.
        private void OnAlarmActivated(string alarmName)
        {
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                Alarm alarm = ContextClass.Instance.Alarms.Find(alarmName);
                if (alarm == null)
                {
                    return;
                }

                // pravimo istorijski zapis o aktiviranju i cuvamo ga u bazu
                ActivatedAlarm activatedAlarm = new ActivatedAlarm(alarm);
                ContextClass.Instance.ActivatedAlarms.Add(activatedAlarm);
                ContextClass.Instance.SaveChanges();

                LatestAlarmMessage = $"{activatedAlarm.Timestamp:HH:mm:ss} - [{activatedAlarm.TagName}] {activatedAlarm.Message}";
                Logger.Log($"Alarm '{alarm.Name}' aktiviran na tagu '{alarm.TagName}': {alarm.Message}");
            }));
        }

        // Otvara AddWindow za dodavanje novog taga ili alarma (prosledjujemo listu
        // postojecih AI tagova jer je ona potrebna ako korisnik bira da pravi Alarm)
        private void OnAdd(object parameter)
        {
            AddWindow window = new AddWindow(Tags.OfType<AnalogInput>().ToList());

            // ShowDialog() blokira dok se prozor ne zatvori; DialogResult==true znaci da je uspesno dodato
            if (window.ShowDialog() == true && window.CreatedTag != null)
            {
                WireUpTag(window.CreatedTag);
                Tags.Add(window.CreatedTag);
            }
        }

        // Uklanja selektovani tag - prvo gasi njegovu scan nit (ako je ima), pa tek onda brise iz baze
        private void OnRemove(object parameter)
        {
            if (SelectedTag == null)
            {
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Da li ste sigurni da zelite da uklonite tag '{SelectedTag.Name}'?",
                "Uklanjanje taga", MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            if (SelectedTag is AnalogInput ai)
            {
                ai.StopScan();
            }
            else if (SelectedTag is DigitalInput di)
            {
                di.StopScan();
            }

            // brisanje AnalogInput-a ce EF automatski (cascade delete) obrisati i njegove alarme
            ContextClass.Instance.Tags.Remove(SelectedTag);
            ContextClass.Instance.SaveChanges();

            Logger.Log($"Tag '{SelectedTag.Name}' uklonjen.");

            Tags.Remove(SelectedTag);
            SelectedTag = null;
        }

        // "Details" dugme - otvara prozor sa alarmima samo ako je selektovan AI tag
        private void OnDetails(object parameter)
        {
            if (!(SelectedTag is AnalogInput ai))
            {
                return;
            }

            AlarmsWindow window = new AlarmsWindow(ai);
            window.ShowDialog();
        }

        // "Write" dugme - otvara mali prozor za upis vrednosti u AO ili DO tag
        private void OnWrite(object parameter)
        {
            WriteValueWindow window = new WriteValueWindow(SelectedTag);

            if (window.ShowDialog() == true)
            {
                Logger.Log($"Upisana vrednost {window.EnteredValue} u tag '{SelectedTag.Name}'.");
            }
        }

        // Ukljucuje/iskljucuje skeniranje za selektovani ulazni tag (AI ili DI)
        private void OnToggleScan(object parameter)
        {
            if (SelectedTag is AnalogInput ai)
            {
                if (ai.OnScan)
                {
                    ai.StopScan();
                }
                else
                {
                    ai.StartScan();
                }

                Logger.Log($"Scan za tag '{ai.Name}' postavljen na {ai.OnScan}.");
            }
            else if (SelectedTag is DigitalInput di)
            {
                if (di.OnScan)
                {
                    di.StopScan();
                }
                else
                {
                    di.StartScan();
                }

                Logger.Log($"Scan za tag '{di.Name}' postavljen na {di.OnScan}.");
            }
        }

        // Generise .txt izvestaj - trazi sve AI tagove cija je trenutna vrednost
        // u opsegu (HighLimit+LowLimit)/2 +- 5, tacno kako pise u zadatku
        private void OnReport(object parameter)
        {
            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "Text fajl (*.txt)|*.txt",
                FileName = $"Report_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"SCADA Report - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("Analogni ulazi cija je vrednost u opsegu (HighLimit+LowLimit)/2 +- 5:");
            sb.AppendLine();

            foreach (AnalogInput ai in Tags.OfType<AnalogInput>())
            {
                double target = (ai.HighLimit + ai.LowLimit) / 2;

                if (ai.CurrentValue >= target - 5 && ai.CurrentValue <= target + 5)
                {
                    sb.AppendLine($"{ai.Name} ({ai.Description}) - trenutna vrednost: {ai.CurrentValue.ToString(CultureInfo.InvariantCulture)} {ai.Units}");
                }
            }

            try
            {
                File.WriteAllText(dialog.FileName, sb.ToString());
                Logger.Log($"Generisan report fajl '{dialog.FileName}'.");
                MessageBox.Show("Report je uspesno generisan.", "Report", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.LogError("Generisanje reporta", ex);
                MessageBox.Show($"Greska prilikom generisanja reporta: {ex.Message}", "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Dodatna funkcionalnost - export svih tagova u JSON preko TagConfigService
        private void OnExportConfig(object parameter)
        {
            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "JSON fajl (*.json)|*.json",
                FileName = "TagConfig.json"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                TagConfigService.ExportToJson(dialog.FileName);
                MessageBox.Show("Konfiguracija je uspesno eksportovana.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.LogError("Export konfiguracije", ex);
                MessageBox.Show($"Greska prilikom eksportovanja: {ex.Message}", "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Dodatna funkcionalnost - import tagova iz JSON fajla, preskace tagove koji vec postoje (po imenu)
        private void OnImportConfig(object parameter)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "JSON fajl (*.json)|*.json"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                List<Tag> imported = TagConfigService.ImportFromJson(dialog.FileName);
                int added = 0;

                foreach (Tag tag in imported)
                {
                    if (Tags.Any(t => t.Name == tag.Name))
                    {
                        continue; // tag sa ovim imenom vec postoji, ne dupliramo
                    }

                    ContextClass.Instance.Tags.Add(tag);
                    WireUpTag(tag);
                    Tags.Add(tag);
                    added++;
                }

                ContextClass.Instance.SaveChanges();

                MessageBox.Show($"Uvezeno je {added} novih tagova.", "Import", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.LogError("Import konfiguracije", ex);
                MessageBox.Show($"Greska prilikom uvoza: {ex.Message}", "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Poziva se iz MainWindow.Window_Closing - gasimo sve scan niti i PLC simulator
        // pre nego sto se aplikacija zatvori (da ne ostanu "zombi" niti u pozadini)
        public void OnClosing()
        {
            foreach (Tag tag in Tags)
            {
                if (tag is AnalogInput ai)
                {
                    ai.StopScan();
                }
                else if (tag is DigitalInput di)
                {
                    di.StopScan();
                }
            }

            if (PLC.instance != null)
            {
                PLC.instance.Abort();
            }

            ContextClass.Instance.SaveChanges();
            Logger.Log("Aplikacija zatvorena.");
        }

        #region INotifyPropertyChanged Members

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string property)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }

        #endregion
    }
}
