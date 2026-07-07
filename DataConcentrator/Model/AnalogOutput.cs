using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    // Analogni izlaz (AO) - u ovaj tag korisnik moze da UPISUJE vrednost (npr. da otvori ventil na 45%)
    public class AnalogOutput : Tag
    {
        private double lowLimit;
        private double highLimit;
        private string units;
        private double initialValue;

        #region Properties

        public override eTagType TagType => eTagType.AO;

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

        // pocetna vrednost koju izlaz ima kada se prvi put napravi
        public double InitialValue
        {
            get { return initialValue; }
            set { initialValue = value; OnPropertyChanged(nameof(InitialValue)); }
        }

        #endregion

        // Upisuje novu vrednost u PLC (preko I/O adrese) - koristi se kad korisnik
        // klikne "Write" u glavnom prozoru. Baca izuzetak ako je vrednost van dozvoljenog opsega.
        public void WriteValue(double value)
        {
            if (value < LowLimit || value > HighLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(value),
                    $"Vrednost mora biti izmedju {LowLimit} i {HighLimit}.");
            }

            PLC.Instance.SetAnalogValue(IOAddress, value);
            CurrentValue = value;
        }
    }
}
