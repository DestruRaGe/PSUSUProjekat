using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading;

namespace DataConcentrator
{
    // Analogni ulaz (AI) - jedina vrsta taga koja moze da ima alarme.
    // Ima svoju nit koja periodicno "cita" vrednost sa PLC-a (scan) i proverava alarme.
    public class AnalogInput : Tag
    {
        private double lowLimit;
        private double highLimit;
        private string units;
        private int scanTime;
        private bool onScan;
        private double deadband;
        private double hysteresis;

        // [NotMapped] - ova polja/property-ji ne idu u bazu, oni su samo za rad u memoriji
        // (nit za skeniranje ne moze da se sacuva u SQL kolonu)
        [NotMapped]
        private Thread scanThread;

        // volatile - da vise niti (glavna nit i scan nit) uvek vide najnoviju vrednost ove flag-varijable
        [NotMapped]
        private volatile bool scanning;

        #region Properties

        public override eTagType TagType => eTagType.AI;

        public double LowLimit
        {
            get { return lowLimit; }
            set { lowLimit = value; OnPropertyChanged(nameof(LowLimit)); }
        }

        public double HighLimit
        {
            get { return highLimit; }
            set { highLimit = value; OnPropertyChanged(nameof(HighLimit)); }
        }

        public string Units
        {
            get { return units; }
            set { units = value; OnPropertyChanged(nameof(Units)); }
        }

        // na koliko ms se osvezava vrednost (koristi Thread.Sleep u petlji skeniranja)
        public int ScanTime
        {
            get { return scanTime; }
            set { scanTime = value; OnPropertyChanged(nameof(ScanTime)); }
        }

        // da li je skeniranje trenutno ukljuceno ili iskljuceno (on/off scan iz zadatka)
        public bool OnScan
        {
            get { return onScan; }
            set { onScan = value; OnPropertyChanged(nameof(OnScan)); }
        }

        // Deadband - na koliku promenu vrednosti uopste reagujemo (filtrira sitne oscilacije/sumove)
        public double Deadband
        {
            get { return deadband; }
            set { deadband = value; OnPropertyChanged(nameof(Deadband)); }
        }

        // Hysteresis - koliko vrednost mora da "predje" granicu da bi se alarm stvarno upalio
        // (sprecava da alarm treperi kad je vrednost tacno na granici)
        public double Hysteresis
        {
            get { return hysteresis; }
            set { hysteresis = value; OnPropertyChanged(nameof(Hysteresis)); }
        }

        // Alarmi se NE unose kada se pravi tag (kao sto pise u zadatku), vec se naknadno
        // prave posebno i vezuju za konkretan AI tag - zato je ovo navigation property (1 AI - N alarma)
        public virtual ICollection<Alarm> Alarms { get; set; } = new List<Alarm>();

        // Racuna kojom bojom treba obojiti red u tabeli:
        // crvena (Active) = neko od alarma je aktivan i jos NIJE acknowledge-ovan
        // zuta (Acknowledged) = alarm je acknowledge-ovan ali je i dalje u alarmnoj zoni
        // null = sve je u redu, nema aktivnog alarma
        public override string AlarmZoneColor
        {
            get
            {
                if (Alarms.Any(a => a.State == eAlarmState.Active))
                {
                    return "Red";
                }

                if (Alarms.Any(a => a.State == eAlarmState.Acknowledged))
                {
                    return "Yellow";
                }

                return null;
            }
        }

        #endregion

        // Event koji se okida kad se NEKI alarm ovog taga upravo aktivirao.
        // Prosledjujemo samo ime/id alarma (string), a ne ceo objekat, jer se isti
        // alarm moze aktivirati vise puta tokom rada aplikacije.
        public event Action<string> AlarmActivated;

        // Pokrece skeniranje - kreira i startuje pozadinsku nit
        public void StartScan()
        {
            if (scanning)
            {
                return; // vec skeniramo, nema potrebe da pravimo jos jednu nit
            }

            OnScan = true;
            scanning = true;
            scanThread = new Thread(ScanLoop);
            scanThread.IsBackground = true; // da se nit sama ugasi kad se aplikacija zatvori
            scanThread.Start();
        }

        // Zaustavlja skeniranje - petlja u ScanLoop ce sama izaci kad primeti scanning = false
        public void StopScan()
        {
            scanning = false;
            OnScan = false;
        }

        // Ovo se izvrsava u posebnoj niti (ne u glavnoj/UI niti!) dok god je scanning == true
        private void ScanLoop()
        {
            while (scanning)
            {
                // ocitavamo trenutnu vrednost sa (simuliranog) PLC-a preko I/O adrese
                double newValue = PLC.Instance.GetAnalogValue(IOAddress);

                // reagujemo samo ako je promena veca od deadband-a
                if (Math.Abs(newValue - CurrentValue) >= Deadband)
                {
                    CurrentValue = newValue;
                    CheckAlarms();
                }

                Thread.Sleep(Math.Max(scanTime, 50)); // min 50ms da ne opterecujemo CPU ako je uneto 0 ili malo
            }
        }

        // Prolazi kroz sve alarme ovog taga i proverava da li je CurrentValue "u alarmnoj zoni"
        private void CheckAlarms()
        {
            foreach (Alarm alarm in Alarms.ToList())
            {
                // u zavisnosti od pravca alarma, gledamo da li smo presli granicu (uz hysteresis)
                bool violated = alarm.Direction == eAlarmDirection.Above
                    ? CurrentValue > alarm.LimitValue + Hysteresis
                    : CurrentValue < alarm.LimitValue - Hysteresis;

                if (violated && alarm.State == eAlarmState.Inactive)
                {
                    // Novo okidanje alarma. Ako je alarm vec Acknowledged (korisnik ga je
                    // potvrdio) a vrednost je i dalje van opsega, NE vracamo ga na Active/crveno,
                    // vec ostaje Acknowledged/zuto dok se stvarno ne vrati u normalu.
                    alarm.State = eAlarmState.Active;
                    OnPropertyChanged(nameof(AlarmZoneColor));
                    AlarmActivated?.Invoke(alarm.Name);
                }
                else if (!violated && alarm.State != eAlarmState.Inactive)
                {
                    // vrednost se vratila u normalu - alarm se automatski gasi
                    alarm.State = eAlarmState.Inactive;
                    OnPropertyChanged(nameof(AlarmZoneColor));
                }
            }
        }

        // Poziva se iz UI-ja (AlarmsWindow) kada korisnik acknowledge-uje alarm,
        // da bi se boja u glavnoj tabeli odmah promenila iz crvene u zutu.
        public void NotifyAlarmZoneColorChanged()
        {
            OnPropertyChanged(nameof(AlarmZoneColor));
        }
    }
}
