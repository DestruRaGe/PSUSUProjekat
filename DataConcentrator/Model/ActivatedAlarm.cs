using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    // Ovo je "istorijski" zapis - svaki put kad se neki Alarm aktivira, pravi se
    // novi ActivatedAlarm red sa vremenom kada se to desilo. Zato ima svoj auto-generisani
    // Id (a ne isti kljuc kao Alarm), jer se isti alarm moze aktivirati vise puta tokom rada.
    public class ActivatedAlarm : INotifyPropertyChanged
    {
        private int id;
        private string alarmName;
        private string tagName;
        private string message;
        private DateTime timestamp;

        #region Properties

        // DatabaseGeneratedOption.Identity - bazi prepustamo da sama generise Id (auto increment)
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id
        {
            get { return id; }
            set { id = value; OnPropertyChanged(nameof(Id)); }
        }

        public string AlarmName
        {
            get { return alarmName; }
            set { alarmName = value; OnPropertyChanged(nameof(AlarmName)); }
        }

        public string TagName
        {
            get { return tagName; }
            set { tagName = value; OnPropertyChanged(nameof(TagName)); }
        }

        public string Message
        {
            get { return message; }
            set { message = value; OnPropertyChanged(nameof(Message)); }
        }

        // vremenski trenutak kada se alarm aktivirao
        public DateTime Timestamp
        {
            get { return timestamp; }
            set { timestamp = value; OnPropertyChanged(nameof(Timestamp)); }
        }

        #endregion

        public ActivatedAlarm()
        {
        }

        // Pogodan konstruktor - napravi ActivatedAlarm direktno iz postojeceg Alarm objekta,
        // kopira njegove podatke i postavlja Timestamp na trenutno vreme
        public ActivatedAlarm(Alarm alarm)
        {
            AlarmName = alarm.Name;
            TagName = alarm.TagName;
            Message = alarm.Message;
            Timestamp = DateTime.Now;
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
