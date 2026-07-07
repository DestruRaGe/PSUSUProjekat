using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    // Pravac alarma - da li reagujemo kad vrednost predje IZNAD ili ISPOD granice
    public enum eAlarmDirection
    {
        Above,
        Below
    }

    // Stanja alarma iz zadatka:
    // Active - alarm je upravo aktiviran, korisnik ga jos nije video/potvrdio (crveno)
    // Acknowledged - korisnik je kliknuo "Acknowledge", zna za alarm ali je i dalje u zoni (zuto)
    // Inactive - sve je u redu, vrednost nije u alarmnoj zoni
    public enum eAlarmState
    {
        Active,
        Acknowledged,
        Inactive
    }

    // Alarm se pravi NAD jednim konkretnim AnalogInput tagom (samo AI moze da ima alarme,
    // sto je i logicno jer samo za analogne ulaze ima smisla pricati o granicama vrednosti).
    public class Alarm : INotifyPropertyChanged
    {
        private string name;
        private double limitValue;
        private eAlarmDirection direction;
        private string message;
        private eAlarmState state;
        private string tagName;

        #region Properties

        // Name sluzi kao id alarma (kljuc u bazi)
        [Key]
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        // vrednost granice na koju se alarm oslanja
        public double LimitValue
        {
            get { return limitValue; }
            set { limitValue = value; OnPropertyChanged(nameof(LimitValue)); }
        }

        public eAlarmDirection Direction
        {
            get { return direction; }
            set { direction = value; OnPropertyChanged(nameof(Direction)); }
        }

        // poruka koja se prikazuje kada se alarm desi
        public string Message
        {
            get { return message; }
            set { message = value; OnPropertyChanged(nameof(Message)); }
        }

        public eAlarmState State
        {
            get { return state; }
            set { state = value; OnPropertyChanged(nameof(State)); }
        }

        // strani kljuc (foreign key) ka tagu nad kojim je alarm napravljen
        [ForeignKey("Tag")]
        public string TagName
        {
            get { return tagName; }
            set { tagName = value; OnPropertyChanged(nameof(TagName)); }
        }

        // navigation property - EF preko ovoga zna da povezuje Alarm sa konkretnim AnalogInput-om
        public virtual AnalogInput Tag { get; set; }

        #endregion

        #region INotifyPropertyChanged Members

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string property)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }

        #endregion
    }
}
