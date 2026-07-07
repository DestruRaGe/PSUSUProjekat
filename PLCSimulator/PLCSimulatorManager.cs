using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PLCSimulator
{
    /// <summary>
    /// PLC Simulator
    ///
    /// 4 x ANALOG INPUT : ADDR001 - ADDR004
    /// 4 x ANALOG OUTPUT: ADDR005 - ADDR008
    /// 4 x DIGITAL INPUT: ADDR009, ADDR011 - ADDR013
    /// 4 x DIGITAL OUTPUT: ADDR010, ADDR014 - ADDR016
    /// </summary>
    // Ova klasa GLUMI pravi fizicki PLC uredjaj - u stvarnosti bi ovde bila
    // komunikacija sa hardverom (Modbus, OPC...), a ovde samo generisemo
    // "izmisljene" vrednosti da bismo mogli da testiramo ceo SCADA sistem.
    public class PLCSimulatorManager
    {
        // Recnik adresa i njihovih trenutnih vrednosti - ovo je "memorija" naseg PLC-a
        private Dictionary<string, double> addressValues;

        // zajednicki lock objekat za sve pristupe recniku (i citanje i pisanje),
        // da ne bi dve niti istovremeno citale/pisale isti recnik i izazvale gresku
        private object locker = new object();

        private Thread t1;
        private Thread t2;

        public PLCSimulatorManager()
        {
            addressValues = new Dictionary<string, double>();

            // AI
            addressValues.Add("ADDR001", 0);
            addressValues.Add("ADDR002", 0);
            addressValues.Add("ADDR003", 0);
            addressValues.Add("ADDR004", 0);

            // AO
            addressValues.Add("ADDR005", 0);
            addressValues.Add("ADDR006", 0);
            addressValues.Add("ADDR007", 0);
            addressValues.Add("ADDR008", 0);

            // DI
            addressValues.Add("ADDR009", 0);
            addressValues.Add("ADDR011", 0);
            addressValues.Add("ADDR012", 0);
            addressValues.Add("ADDR013", 0);

            // DO
            addressValues.Add("ADDR010", 0);
            addressValues.Add("ADDR014", 0);
            addressValues.Add("ADDR015", 0);
            addressValues.Add("ADDR016", 0);
        }

        // Pokrece dve pozadinske niti - jedna generise analogne, druga digitalne ulaze.
        // IsBackground = true znaci da ce se niti same ugasiti kad se ceo proces zavrsi
        // (ne moraju eksplicitno da se prekinu da bi program mogao da se ugasi).
        public void StartPLCSimulator()
        {
            t1 = new Thread(GeneratingAnalogInputs);
            t1.IsBackground = true;
            t1.Start();

            t2 = new Thread(GeneratingDigitalInputs);
            t2.IsBackground = true;
            t2.Start();
        }

        // Generise "lazne" analogne vrednosti svakih 100ms po razlicitim matematickim funkcijama
        // - sinus, rampa (linearno raste), kosinus i random - da simuliramo raznovrsne signale
        private void GeneratingAnalogInputs()
        {
            while (true)
            {

                Thread.Sleep(100);

                lock (locker)
                {
                    addressValues["ADDR001"] = 100 * Math.Sin((double)DateTime.Now.Second / 60 * Math.PI); //SINE
                    addressValues["ADDR002"] = 100 * DateTime.Now.Second / 60; //RAMP
                    addressValues["ADDR003"] = 50 * Math.Cos((double)DateTime.Now.Second / 60 * Math.PI); //COS
                    addressValues["ADDR004"] = RandomNumberBetween(0, 50);  //rand
                }
            }
        }

        // Naizmenicno menja digitalne ulaze izmedju 0 i 1 svake sekunde (simulira npr. senzore koji se ukljucuju/iskljucuju)
        private void GeneratingDigitalInputs()
        {
            while (true)
            {
                Thread.Sleep(1000);

                lock (locker)
                {
                    if (addressValues["ADDR009"] == 0)
                    {
                        addressValues["ADDR009"] = 1;
                    }
                    else
                    {
                        addressValues["ADDR009"] = 0;
                    }

                    if (addressValues["ADDR011"] == 0)
                    {
                        addressValues["ADDR011"] = 1;
                    }
                    else
                    {
                        addressValues["ADDR011"] = 0;
                    }

                    if (addressValues["ADDR012"] == 0)
                    {
                        addressValues["ADDR012"] = 1;
                    }
                    else
                    {
                        addressValues["ADDR012"] = 0;
                    }

                    if (addressValues["ADDR013"] == 0)
                    {
                        addressValues["ADDR013"] = 1;
                    }
                    else
                    {
                        addressValues["ADDR013"] = 0;
                    }
                }
            }
        }

        // Citanje vrednosti sa date adrese - zakljucano (lock) jer ovu metodu pozivaju
        // scan niti iz DataConcentrator-a, dok u isto vreme t1/t2 pisu nove vrednosti.
        // Bez lock-a bi moglo doci do konflikta pri citanju/pisanju istog recnika.
        public double GetAnalogValue(string address)
        {
            lock (locker)
            {
                if (addressValues.ContainsKey(address))
                {
                    return addressValues[address];
                }
                else
                {
                    return -1;
                }
            }
        }

        // Upis analogne vrednosti (koristi AnalogOutput.WriteValue) - takodje zakljucano
        public void SetAnalogValue(string address, double value)
        {
            lock (locker)
            {
                if (addressValues.ContainsKey(address))
                {
                    addressValues[address] = value;
                }
            }
        }

        // Upis digitalne vrednosti (koristi DigitalOutput.WriteValue)
        public void SetDigitalValue(string address, double value)
        {
            lock (locker)
            {
                if (addressValues.ContainsKey(address))
                {
                    addressValues[address] = value;
                }
            }
        }

        // pomocna metoda - generise random broj u zadatom opsegu (za ADDR004)
        private static double RandomNumberBetween(double minValue, double maxValue)
        {
            Random random = new Random();
            var next = random.NextDouble();

            return minValue + (next * (maxValue - minValue));
        }

        // Prekida obe pozadinske niti - poziva se kada se aplikacija gasi
        public void Abort()
        {
            t1.Abort();
            t2.Abort();
        }
    }
}
