using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    // Digitalni izlaz (DO) - upisuje se samo 0 ili 1 (npr. ukljuci/iskljuci motor)
    public class DigitalOutput : Tag
    {
        private double initialValue;

        #region Properties

        public override eTagType TagType => eTagType.DO;

        public double InitialValue
        {
            get { return initialValue; }
            set { initialValue = value; OnPropertyChanged(nameof(InitialValue)); }
        }

        #endregion

        // Upisuje 0 ili 1 u PLC. Ako korisnik pokusa da upise nesto drugo (npr 0.5),
        // baca izuzetak jer digitalna vrednost mora biti binarna.
        public void WriteValue(double value)
        {
            if (value != 0 && value != 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Digitalna vrednost moze biti samo 0 ili 1.");
            }

            PLC.Instance.SetDigitalValue(IOAddress, value);
            CurrentValue = value;
        }
    }
}
