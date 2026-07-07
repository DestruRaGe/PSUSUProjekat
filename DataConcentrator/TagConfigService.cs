using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace DataConcentrator
{
    // DODATNA FUNKCIONALNOST (feature 6 sa spiska od 7): export/import konfiguracije
    // svih tagova u JSON formatu. Koristim JavaScriptSerializer iz System.Web.Extensions
    // jer je to deo samog .NET Frameworka - ne treba mi nikakav dodatni NuGet paket
    // (System.Text.Json ne postoji jos u .NET Framework 4.7.2, a Newtonsoft.Json bih
    // morao da instaliram preko interneta).
    public static class TagConfigService
    {
        // Cita SVE tagove iz baze i pravi listu recnika (Dictionary) - svaki recnik
        // predstavlja jedan tag sa svim njegovim poljima. Koristim Dictionary umesto
        // direktne serijalizacije Tag objekata jer Tag ima podklase (AI/AO/DI/DO) sa
        // razlicitim poljima, pa je ovako lakse rucno kontrolisati sta se upisuje.
        public static void ExportToJson(string filePath)
        {
            List<Tag> tags = ContextClass.Instance.Tags.ToList();
            List<Dictionary<string, object>> exportList = new List<Dictionary<string, object>>();

            foreach (Tag tag in tags)
            {
                Dictionary<string, object> dict = new Dictionary<string, object>
                {
                    ["TagType"] = tag.TagType.ToString(),
                    ["Name"] = tag.Name,
                    ["Description"] = tag.Description,
                    ["IOAddress"] = tag.IOAddress
                };

                // u zavisnosti od konkretnog tipa taga, dodajemo samo njemu svojstvena polja
                if (tag is AnalogInput ai)
                {
                    dict["LowLimit"] = ai.LowLimit;
                    dict["HighLimit"] = ai.HighLimit;
                    dict["Units"] = ai.Units;
                    dict["ScanTime"] = ai.ScanTime;
                    dict["OnScan"] = ai.OnScan;
                    dict["Deadband"] = ai.Deadband;
                    dict["Hysteresis"] = ai.Hysteresis;
                }
                else if (tag is AnalogOutput ao)
                {
                    dict["LowLimit"] = ao.LowLimit;
                    dict["HighLimit"] = ao.HighLimit;
                    dict["Units"] = ao.Units;
                    dict["InitialValue"] = ao.InitialValue;
                }
                else if (tag is DigitalInput di)
                {
                    dict["ScanTime"] = di.ScanTime;
                    dict["OnScan"] = di.OnScan;
                }
                else if (tag is DigitalOutput dout)
                {
                    dict["InitialValue"] = dout.InitialValue;
                }

                exportList.Add(dict);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(exportList);
            File.WriteAllText(filePath, json);

            Logger.Log($"Export konfiguracije u fajl '{filePath}' ({exportList.Count} tagova).");
        }

        // Cita JSON fajl i vraca listu novih Tag objekata (jos NISU sacuvani u bazu -
        // to radi pozivalac, u nasem slucaju MainWindowViewModel, posto tamo znamo
        // i da ih odmah prikazemo u tabeli).
        public static List<Tag> ImportFromJson(string filePath)
        {
            string json = File.ReadAllText(filePath);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            List<Dictionary<string, object>> items = serializer.Deserialize<List<Dictionary<string, object>>>(json);

            List<Tag> imported = new List<Tag>();

            foreach (Dictionary<string, object> dict in items)
            {
                // na osnovu TagType stringa iz JSON-a odlucujemo koju konkretnu klasu da napravimo
                eTagType type = (eTagType)Enum.Parse(typeof(eTagType), dict["TagType"].ToString());
                Tag tag;

                switch (type)
                {
                    case eTagType.AI:
                        tag = new AnalogInput
                        {
                            LowLimit = Convert.ToDouble(dict["LowLimit"]),
                            HighLimit = Convert.ToDouble(dict["HighLimit"]),
                            Units = dict["Units"]?.ToString(),
                            ScanTime = Convert.ToInt32(dict["ScanTime"]),
                            OnScan = Convert.ToBoolean(dict["OnScan"]),
                            Deadband = Convert.ToDouble(dict["Deadband"]),
                            Hysteresis = Convert.ToDouble(dict["Hysteresis"])
                        };
                        break;
                    case eTagType.AO:
                        tag = new AnalogOutput
                        {
                            LowLimit = Convert.ToDouble(dict["LowLimit"]),
                            HighLimit = Convert.ToDouble(dict["HighLimit"]),
                            Units = dict["Units"]?.ToString(),
                            InitialValue = Convert.ToDouble(dict["InitialValue"])
                        };
                        break;
                    case eTagType.DI:
                        tag = new DigitalInput
                        {
                            ScanTime = Convert.ToInt32(dict["ScanTime"]),
                            OnScan = Convert.ToBoolean(dict["OnScan"])
                        };
                        break;
                    case eTagType.DO:
                        tag = new DigitalOutput
                        {
                            InitialValue = Convert.ToDouble(dict["InitialValue"])
                        };
                        break;
                    default:
                        continue; // nepoznat tip - preskacemo ga
                }

                // zajednicka polja za sve tipove tagova
                tag.Name = dict["Name"].ToString();
                tag.Description = dict["Description"]?.ToString();
                tag.IOAddress = dict["IOAddress"]?.ToString();

                imported.Add(tag);
            }

            Logger.Log($"Import konfiguracije iz fajla '{filePath}' ({imported.Count} tagova).");
            return imported;
        }
    }
}
