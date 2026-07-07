using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.Threading;

namespace DataConcentrator
{
    // Digitalni ulaz (DI) - moze imati samo vrednost 0 ili 1 (npr. senzor vrata otvorena/zatvorena).
    // Nema alarme (samo AI ih ima), ali i dalje ima svoju nit za skeniranje.
    public class DigitalInput : Tag
    {
        private int scanTime;
        private bool onScan;

        [NotMapped]
        private Thread scanThread;

        [NotMapped]
        private volatile bool scanning;

        #region Properties

        public override eTagType TagType => eTagType.DI;

        public int ScanTime
        {
            get { return scanTime; }
            set { scanTime = value; OnPropertyChanged(nameof(ScanTime)); }
        }

        public bool OnScan
        {
            get { return onScan; }
            set { onScan = value; OnPropertyChanged(nameof(OnScan)); }
        }

        #endregion

        public void StartScan()
        {
            if (scanning)
            {
                return;
            }

            OnScan = true;
            scanning = true;
            scanThread = new Thread(ScanLoop);
            scanThread.IsBackground = true;
            scanThread.Start();
        }

        public void StopScan()
        {
            scanning = false;
            OnScan = false;
        }

        // Jednostavnija verzija skeniranja u odnosu na AnalogInput - ovde nema deadband
        // ni provere alarma, samo se vrednost osvezava iz PLC-a na svakih ScanTime ms.
        private void ScanLoop()
        {
            while (scanning)
            {
                CurrentValue = PLC.Instance.GetAnalogValue(IOAddress);
                Thread.Sleep(Math.Max(scanTime, 50));
            }
        }
    }
}
