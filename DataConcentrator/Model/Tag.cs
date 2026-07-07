using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataConcentrator
{
    // Enumeracija tipa taga - trazeno u zadatku (DI, DO, AI ili AO)
    public enum eTagType
    {
        DI,
        DO,
        AI,
        AO
    }

    // Bazna (apstraktna) klasa za sve velicine (tagove) u sistemu.
    // AnalogInput, AnalogOutput, DigitalInput i DigitalOutput je nasledjuju.
    // Sve 4 klase ce Entity Framework smestiti u JEDNU tabelu (Table-Per-Hierarchy),
    // a razlikuje ih preko skrivene "Discriminator" kolone koju sam automatski dodaje.
    public abstract class Tag : INotifyPropertyChanged
    {
        // privatna polja iza propertija - klasican "backing field" pristup
        private string name;

        private string description;

        private string ioAddress;

        private double currentValue;

        #region Properties

        // [Key] oznacava da je Name primarni kljuc u bazi (id taga)
        [Key]
        public string Name
        {
            get { return name; }
            set
            {
                name = value;
                OnPropertyChanged(nameof(Name)); // obavestavamo UI da se vrednost promenila (binding)
            }
        }

        public string Description
        {
            get { return description; }
            set
            {
                description = value;
                OnPropertyChanged(nameof(Description));
            }
        }

        // adresa u PLC simulatoru na koju je ovaj tag mapiran (npr. "ADDR001")
        public string IOAddress
        {
            get { return ioAddress; }
            set
            {
                ioAddress = value;
                OnPropertyChanged(nameof(IOAddress));
            }
        }

        // Ne mora da se cuva u bazi (diskriminator to vec radi ispod haube),
        // ali nam treba kao obicno C# svojstvo da bismo ga prikazali u DataGrid-u.
        // Svaka podklasa vraca svoju konstantu (AI, AO, DI ili DO).
        [NotMapped]
        public abstract eTagType TagType { get; }

        // Trenutna (zivo ocitana) vrednost velicine. Ovo NIJE konfiguracija vec
        // "live" podatak koji se stalno menja skeniranjem, zato se ne perzistira.
        [NotMapped]
        public double CurrentValue
        {
            get { return currentValue; }
            set { currentValue = value; OnPropertyChanged(nameof(CurrentValue)); }
        }

        // Koristi se za bojenje reda u tabeli (crveno/zuto kada je alarm aktivan).
        // Samo AnalogInput realno ima alarme pa je ovde default vrednost null
        // (znaci "nema alarma / nije primenljivo"), a AnalogInput je override-uje.
        [NotMapped]
        public virtual string AlarmZoneColor => null;

        #endregion

        #region INotifyPropertyChanged Members

        // Standardni WPF binding mehanizam - kad se property promeni, UI se sam osvezi
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string property)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }

        #endregion
    }
}
