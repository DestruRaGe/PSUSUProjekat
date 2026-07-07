using System;
using System.IO;

namespace DataConcentrator
{
    // Zadatak trazi da se svaka akcija korisnika (login, acknowledge alarma,
    // dodavanje/update taga, import/export, exception/error stanje...) zapamti
    // u system.log fajl, zajedno sa vremenom kada se to desilo. Ova klasa to radi.
    // Staticka je jer nam ne treba vise instanci - samo pozivamo Logger.Log(...) odakle god zatreba.
    public static class Logger
    {
        // lock objekat - ako vise niti istovremeno pokusa da upise u fajl, ovo sprecava da se "pobiju"
        private static readonly object locker = new object();

        // fajl se pravi pored .exe-a aplikacije
        private static readonly string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "system.log");

        public static void Log(string action)
        {
            lock (locker)
            {
                string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {action}";
                File.AppendAllText(logPath, line + Environment.NewLine);
            }
        }

        // pomocna metoda za logovanje greski/izuzetaka - da ne pisemo svaki put isti format rucno
        public static void LogError(string action, Exception ex)
        {
            Log($"ERROR - {action}: {ex.Message}");
        }
    }
}
