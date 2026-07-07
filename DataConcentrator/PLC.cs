using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PLCSimulator;

namespace DataConcentrator
{
    // Ovo je samo "omotac" (wrapper) oko PLCSimulatorManager - singleton pattern,
    // da cela aplikacija koristi jedan te isti simulirani PLC uredjaj.
    public class PLC
    {
        public static PLCSimulatorManager instance;

        public static Dictionary<string, Thread> tagThreads = new Dictionary<string, Thread>();

        // Lazy inicijalizacija - PLC simulator (i njegove niti za generisanje vrednosti)
        // se pokrecu tek kada se prvi put pozove PLC.Instance, a ne odmah pri startu programa
        public static PLCSimulatorManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new PLCSimulatorManager();
                    instance.StartPLCSimulator();
                }
                return instance;
            }
        }

        public void StopSimulator()
        {
            instance.Abort();
        }

    }
}
