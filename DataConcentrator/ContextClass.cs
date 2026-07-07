using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataConcentrator
{
    // Ovo je nasa Entity Framework "veza sa bazom" (DbContext).
    // Preko DbSet<T> propertija se pristupa tabelama, EF sam pravi bazu
    // na osnovu ovih klasa (Code First pristup) i sam je azurira ako se model promeni.
    public class ContextClass : DbContext
    {
        //singleton pattern - zelimo samo JEDNU instancu konteksta u celoj aplikaciji
        private static ContextClass instance;

        public static ContextClass Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new ContextClass();
                }
                return instance;
            }
        }

        // Tags ce u bazi da predstavlja SVE tagove (AI, AO, DI, DO) u jednoj tabeli
        public DbSet<Tag> Tags { get; set; }

        // Alarmi vezani za AI tagove
        public DbSet<Alarm> Alarms { get; set; }

        // Istorija aktiviranih alarma
        public DbSet<ActivatedAlarm> ActivatedAlarms { get; set; }

        // AnalogInput/AnalogOutput/DigitalInput/DigitalOutput se ne dodaju kao
        // poseban DbSet (ne zelimo 4 razlicite tabele), vec ih ovde eksplicitno
        // "prijavljujemo" EF-u da bi znao da postoje i da ih ukljuci u model
        // (Table-Per-Hierarchy mapiranje - sve idu u istu Tags tabelu).
        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AnalogInput>();
            modelBuilder.Entity<AnalogOutput>();
            modelBuilder.Entity<DigitalInput>();
            modelBuilder.Entity<DigitalOutput>();

            base.OnModelCreating(modelBuilder);
        }
    }
}
