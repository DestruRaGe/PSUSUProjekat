using DataConcentrator;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ScadaGUI
{
    /// <summary>
    /// Interaction logic for AddWindow.xaml
    /// </summary>
    // Ovaj prozor sluzi i za dodavanje TAGA (AI/AO/DI/DO) i za dodavanje ALARMA -
    // sve u jednom prozoru, kao sto trazi zadatak, samo se u zavisnosti od izabranog
    // tipa u combo box-u prikazuju/skrivaju odgovarajuca polja.
    public partial class AddWindow : Window
    {
        // lista postojecih AI tagova - potrebna samo ako korisnik pravi Alarm (mora da izabere za koji AI tag vezuje alarm)
        private readonly List<AnalogInput> availableAiTags;

        // Rezultat konstruisanja - popunjen samo kada je kreiran novi Tag.
        // Za Alarm ostaje null jer se alarm dodaje direktno u kolekciju vec postojeceg AI taga,
        // pa ne treba da se dodaje novi red u glavnu tabelu tagova.
        public Tag CreatedTag { get; private set; }

        public AddWindow(List<AnalogInput> availableAiTags)
        {
            InitializeComponent();

            this.availableAiTags = availableAiTags ?? new List<AnalogInput>();
            alarmTagCombo.ItemsSource = this.availableAiTags;

            UpdatePanelsVisibility();
        }

        // Preklopljeni (overload) konstruktor - otvara prozor VEC podeseno za dodavanje
        // alarma nad konkretnim AI tagom (koristi se iz AlarmsWindow-a, dugme "Add alarm").
        // ": this(...)" znaci da se prvo izvrsi gornji konstruktor, pa tek onda ovaj kod ispod.
        public AddWindow(AnalogInput presetTag) : this(new List<AnalogInput> { presetTag })
        {
            // trazimo stavku "Alarm" u combo box-u i selektujemo je programski
            foreach (ComboBoxItem item in typeCombo.Items)
            {
                if (item.Content.ToString() == "Alarm")
                {
                    typeCombo.SelectedItem = item;
                    break;
                }
            }

            // korisnik ne sme da menja tip niti tag - zato sto smo vec u kontekstu konkretnog AI-a
            typeCombo.IsEnabled = false;
            alarmTagCombo.SelectedItem = presetTag;
            alarmTagCombo.IsEnabled = false;
        }

        // pomocno svojstvo - vraca tekst trenutno izabrane stavke iz combo box-a (AI/AO/DI/DO/Alarm)
        private string SelectedType => ((ComboBoxItem)typeCombo.SelectedItem)?.Content?.ToString();

        // Kad korisnik promeni tip u combo box-u, azuriramo koja polja se vide
        private void typeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePanelsVisibility();
        }

        // Ovde je "srz" validacije iz zadatka - "onemoguciti korisniku da unese neadekvatne
        // podatke" postizemo najjednostavnije tako sto polja koja nisu primenjiva za izabrani
        // tip prosto NE prikazujemo (npr Units se ne vidi ako je izabran DI/DO).
        private void UpdatePanelsVisibility()
        {
            if (errorText == null)
            {
                return; // XAML jos nije potpuno ucitan (poziva se i iz konstruktora)
            }

            string type = SelectedType;
            bool isAlarm = type == "Alarm";
            bool isAnalog = type == "AI" || type == "AO";
            bool isInput = type == "AI" || type == "DI";
            bool isOutput = type == "AO" || type == "DO";
            bool isAiOnly = type == "AI";

            tagCommonPanel.Visibility = isAlarm ? Visibility.Collapsed : Visibility.Visible;
            alarmCommonPanel.Visibility = isAlarm ? Visibility.Visible : Visibility.Collapsed;

            analogRangePanel.Visibility = isAnalog ? Visibility.Visible : Visibility.Collapsed;
            scanPanel.Visibility = isInput ? Visibility.Visible : Visibility.Collapsed;
            aiOnlyPanel.Visibility = isAiOnly ? Visibility.Visible : Visibility.Collapsed;
            outputOnlyPanel.Visibility = isOutput ? Visibility.Visible : Visibility.Collapsed;
            alarmOnlyPanel.Visibility = isAlarm ? Visibility.Visible : Visibility.Collapsed;

            errorText.Visibility = Visibility.Collapsed;
        }

        // Klik na "Add" dugme - u zavisnosti od tipa poziva AddTag ili AddAlarm.
        // Ako je nesto pogresno uneto, ValidationException nosi poruku koju ispisujemo korisniku.
        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (SelectedType == "Alarm")
                {
                    AddAlarm();
                }
                else
                {
                    AddTag();
                }

                DialogResult = true;
                Close();
            }
            catch (ValidationException ex)
            {
                errorText.Text = ex.Message;
                errorText.Visibility = Visibility.Visible;
            }
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Validira unos i pravi novi Tag (AnalogInput/AnalogOutput/DigitalInput/DigitalOutput)
        private void AddTag()
        {
            string name = nameBox.Text.Trim();

            if (string.IsNullOrEmpty(name))
            {
                throw new ValidationException("Tag name je obavezno polje.");
            }

            if (ContextClass.Instance.Tags.Any(t => t.Name == name))
            {
                throw new ValidationException($"Tag sa imenom '{name}' vec postoji.");
            }

            if (string.IsNullOrWhiteSpace(ioAddressBox.Text))
            {
                throw new ValidationException("I/O address je obavezno polje.");
            }

            Tag tag;

            // Na osnovu izabranog tipa pravimo odgovarajucu podklasu i citamo samo
            // ona polja koja su za nju vidljiva/relevantna (ostala ostaju na default vrednosti)
            switch (SelectedType)
            {
                case "AI":
                    tag = new AnalogInput
                    {
                        LowLimit = ParseDouble(lowLimitBox.Text, "Low limit"),
                        HighLimit = ParseDouble(highLimitBox.Text, "High limit"),
                        Units = unitsBox.Text.Trim(),
                        ScanTime = ParseInt(scanTimeBox.Text, "Scan time"),
                        OnScan = onScanCheck.IsChecked == true,
                        Deadband = ParseDouble(deadbandBox.Text, "Deadband"),
                        Hysteresis = ParseDouble(hysteresisBox.Text, "Hysteresis")
                    };
                    break;
                case "AO":
                    tag = new AnalogOutput
                    {
                        LowLimit = ParseDouble(lowLimitBox.Text, "Low limit"),
                        HighLimit = ParseDouble(highLimitBox.Text, "High limit"),
                        Units = unitsBox.Text.Trim(),
                        InitialValue = ParseDouble(initialValueBox.Text, "Initial value")
                    };
                    break;
                case "DI":
                    tag = new DigitalInput
                    {
                        ScanTime = ParseInt(scanTimeBox.Text, "Scan time"),
                        OnScan = onScanCheck.IsChecked == true
                    };
                    break;
                case "DO":
                    tag = new DigitalOutput
                    {
                        InitialValue = ParseDouble(initialValueBox.Text, "Initial value")
                    };
                    break;
                default:
                    throw new ValidationException("Nepoznat tip taga.");
            }

            // dodatna logicka provera - granice moraju imati smisla (Low < High)
            if (tag is AnalogInput ai2 && ai2.LowLimit >= ai2.HighLimit)
            {
                throw new ValidationException("Low limit mora biti manji od High limit-a.");
            }

            if (tag is AnalogOutput ao2 && ao2.LowLimit >= ao2.HighLimit)
            {
                throw new ValidationException("Low limit mora biti manji od High limit-a.");
            }

            tag.Name = name;
            tag.Description = descriptionBox.Text.Trim();
            tag.IOAddress = ioAddressBox.Text.Trim();

            // pocetna vrednost izlaznih tagova je InitialValue, za ulazne krece od 0 (dobice pravu vrednost pri prvom skeniranju)
            tag.CurrentValue = tag is AnalogOutput aoTag ? aoTag.InitialValue
                : tag is DigitalOutput doTag ? doTag.InitialValue
                : 0;

            ContextClass.Instance.Tags.Add(tag);
            ContextClass.Instance.SaveChanges();

            Logger.Log($"Dodat tag '{tag.Name}' ({tag.TagType}).");

            CreatedTag = tag;
        }

        // Validira unos i pravi novi Alarm, vezan za izabrani AI tag
        private void AddAlarm()
        {
            string name = alarmNameBox.Text.Trim();

            if (string.IsNullOrEmpty(name))
            {
                throw new ValidationException("Alarm name je obavezno polje.");
            }

            if (ContextClass.Instance.Alarms.Any(a => a.Name == name))
            {
                throw new ValidationException($"Alarm sa imenom '{name}' vec postoji.");
            }

            AnalogInput selectedTag = alarmTagCombo.SelectedItem as AnalogInput;

            if (selectedTag == null)
            {
                throw new ValidationException("Morate izabrati AI tag za koji se alarm vezuje.");
            }

            if (string.IsNullOrWhiteSpace(alarmMessageBox.Text))
            {
                throw new ValidationException("Message je obavezno polje.");
            }

            Alarm alarm = new Alarm
            {
                Name = name,
                LimitValue = ParseDouble(alarmLimitBox.Text, "Limit value"),
                Direction = ((ComboBoxItem)alarmDirectionCombo.SelectedItem).Content.ToString() == "Above"
                    ? eAlarmDirection.Above
                    : eAlarmDirection.Below,
                Message = alarmMessageBox.Text.Trim(),
                State = eAlarmState.Inactive, // novi alarm uvek krece kao neaktivan
                TagName = selectedTag.Name
            };

            // dodajemo alarm i u kolekciju taga (za UI/proveru u ScanLoop-u) i u DbSet (za bazu)
            selectedTag.Alarms.Add(alarm);
            ContextClass.Instance.Alarms.Add(alarm);
            ContextClass.Instance.SaveChanges();

            selectedTag.NotifyAlarmZoneColorChanged();

            Logger.Log($"Dodat alarm '{alarm.Name}' za tag '{alarm.TagName}'.");
        }

        // Pomocna metoda - pokusava da parsira string u double, baca ValidationException ako ne uspe
        private static double ParseDouble(string text, string fieldName)
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                throw new ValidationException($"'{fieldName}' mora biti broj.");
            }

            return value;
        }

        // Isto kao ParseDouble, samo za cele pozitivne brojeve (npr ScanTime u ms)
        private static int ParseInt(string text, string fieldName)
        {
            if (!int.TryParse(text, out int value) || value <= 0)
            {
                throw new ValidationException($"'{fieldName}' mora biti pozitivan ceo broj.");
            }

            return value;
        }
    }

    // Sopstveni tip izuzetka - koristimo ga da razlikujemo "korisnik je pogresno uneo podatak"
    // (sto zelimo lepo da prikazemo u prozoru) od stvarne programske greske.
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message)
        {
        }
    }
}
