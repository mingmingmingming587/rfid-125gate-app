using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace _125GateApp.Data
{
    public static class DoorStorage
    {
        private static readonly object SyncRoot = new object();

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string PluginDir
        {
            get { return Path.Combine(BaseDir, "plugin", "125GateApp"); }
        }

        public static string UsersFilePath
        {
            get { return Path.Combine(PluginDir, "db.json"); }
        }

        public static string RecordsFilePath
        {
            get { return Path.Combine(PluginDir, "records.json"); }
        }

        public static string OptionsFilePath
        {
            get { return Path.Combine(PluginDir, "gate_cfg.json"); }
        }

        public static string SerialFilePath
        {
            get { return Path.Combine(BaseDir, "GlobalCom.json"); }
        }

        public static void EnsureStorageFiles()
        {
            lock (SyncRoot)
            {
                if (!Directory.Exists(PluginDir))
                {
                    Directory.CreateDirectory(PluginDir);
                }
                if (!File.Exists(UsersFilePath))
                {
                    File.WriteAllText(UsersFilePath, "[]", Encoding.UTF8);
                }
                if (!File.Exists(RecordsFilePath))
                {
                    File.WriteAllText(RecordsFilePath, "[]", Encoding.UTF8);
                }
                if (!File.Exists(OptionsFilePath))
                {
                    WriteJsonAtomic(OptionsFilePath, new DoorRuntimeOption(), false);
                }
                if (!File.Exists(SerialFilePath))
                {
                    WriteJsonAtomic(SerialFilePath, new SerialSetting(), false);
                }
            }
        }

        public static List<CardOwner> LoadOwners()
        {
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                List<CardOwner> result = new List<CardOwner>();
                try
                {
                    string raw = File.ReadAllText(UsersFilePath, Encoding.UTF8).Trim();
                    if (string.IsNullOrEmpty(raw))
                    {
                        return result;
                    }
                    JArray arr = JArray.Parse(raw);
                    foreach (JToken tk in arr)
                    {
                        JObject obj = tk as JObject;
                        if (obj == null) continue;
                        string card = obj["cardnum"] != null ? obj["cardnum"].ToString().Trim() : string.Empty;
                        if (string.IsNullOrEmpty(card)) continue;

                        CardOwner item = new CardOwner();
                        item.cardnum = card;
                        item.name = obj["name"] != null ? obj["name"].ToString().Trim() : string.Empty;
                        item.stuid = obj["stuid"] != null ? obj["stuid"].ToString().Trim() : string.Empty;
                        item.sex = obj["sex"] != null && !string.IsNullOrEmpty(obj["sex"].ToString()) ? obj["sex"].ToString().Trim() : "男";
                        item.dept = obj["dept"] != null && !string.IsNullOrEmpty(obj["dept"].ToString()) ? obj["dept"].ToString().Trim() : "普通人员";
                        item.remark = obj["remark"] != null ? obj["remark"].ToString().Trim() : string.Empty;

                        if (obj["enabled"] != null)
                        {
                            bool en;
                            if (bool.TryParse(obj["enabled"].ToString(), out en))
                            {
                                item.enabled = en;
                            }
                        }
                        else if (obj["status"] != null)
                        {
                            string st = obj["status"].ToString().Trim();
                            item.enabled = (st == "正常");
                        }
                        result.Add(item);
                    }
                }
                catch
                {
                }
                return result;
            }
        }

        public static bool SaveOwners(List<CardOwner> list)
        {
            if (list == null) return false;
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                return WriteJsonAtomic(UsersFilePath, list, true);
            }
        }

        public static CardOwner FindOwnerByCard(string cardnum)
        {
            if (string.IsNullOrEmpty(cardnum)) return null;
            string key = cardnum.Trim();
            List<CardOwner> all = LoadOwners();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].cardnum, key, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
            return null;
        }

        public static bool UpsertOwner(CardOwner owner)
        {
            if (owner == null || string.IsNullOrEmpty(owner.cardnum)) return false;
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                List<CardOwner> all = LoadOwners();
                string key = owner.cardnum.Trim();
                bool updated = false;
                for (int i = 0; i < all.Count; i++)
                {
                    if (string.Equals(all[i].cardnum, key, StringComparison.OrdinalIgnoreCase))
                    {
                        all[i].name = owner.name ?? string.Empty;
                        all[i].stuid = owner.stuid ?? string.Empty;
                        all[i].sex = string.IsNullOrEmpty(owner.sex) ? "男" : owner.sex;
                        all[i].dept = string.IsNullOrEmpty(owner.dept) ? "普通人员" : owner.dept;
                        all[i].enabled = owner.enabled;
                        all[i].remark = owner.remark ?? string.Empty;
                        updated = true;
                        break;
                    }
                }
                if (!updated)
                {
                    owner.cardnum = key;
                    all.Add(owner);
                }
                return SaveOwners(all);
            }
        }

        public static bool RemoveOwner(string cardnum)
        {
            if (string.IsNullOrEmpty(cardnum)) return false;
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                List<CardOwner> all = LoadOwners();
                string key = cardnum.Trim();
                int removed = all.RemoveAll(delegate(CardOwner c)
                {
                    return string.Equals(c.cardnum, key, StringComparison.OrdinalIgnoreCase);
                });
                if (removed <= 0) return false;
                return SaveOwners(all);
            }
        }

        public static List<GateRecord> LoadRecords()
        {
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                try
                {
                    string raw = File.ReadAllText(RecordsFilePath, Encoding.UTF8).Trim();
                    if (string.IsNullOrEmpty(raw)) return new List<GateRecord>();
                    List<GateRecord> list = JsonConvert.DeserializeObject<List<GateRecord>>(raw);
                    return list ?? new List<GateRecord>();
                }
                catch
                {
                    return new List<GateRecord>();
                }
            }
        }

        public static void AppendRecord(GateRecord record)
        {
            if (record == null) return;
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                List<GateRecord> list = LoadRecords();
                list.Insert(0, record);
                if (list.Count > 1500)
                {
                    list.RemoveRange(1500, list.Count - 1500);
                }
                WriteJsonAtomic(RecordsFilePath, list, false);
            }
        }

        public static bool ClearRecords()
        {
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                return WriteJsonAtomic(RecordsFilePath, new List<GateRecord>(), false);
            }
        }

        public static DoorRuntimeOption LoadOptions()
        {
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                try
                {
                    string raw = File.ReadAllText(OptionsFilePath, Encoding.UTF8).Trim();
                    if (string.IsNullOrEmpty(raw)) return new DoorRuntimeOption();
                    DoorRuntimeOption opt = JsonConvert.DeserializeObject<DoorRuntimeOption>(raw);
                    return opt ?? new DoorRuntimeOption();
                }
                catch
                {
                    return new DoorRuntimeOption();
                }
            }
        }

        public static bool SaveOptions(DoorRuntimeOption opt)
        {
            if (opt == null) return false;
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                return WriteJsonAtomic(OptionsFilePath, opt, false);
            }
        }

        public static SerialSetting LoadSerialSetting()
        {
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                try
                {
                    string raw = File.ReadAllText(SerialFilePath, Encoding.UTF8).Trim();
                    if (string.IsNullOrEmpty(raw)) return new SerialSetting();
                    SerialSetting s = JsonConvert.DeserializeObject<SerialSetting>(raw);
                    if (s == null) return new SerialSetting();
                    if (string.IsNullOrEmpty(s.COM)) s.COM = "COM3";
                    if (s.BAUD <= 0) s.BAUD = 57600;
                    return s;
                }
                catch
                {
                    return new SerialSetting();
                }
            }
        }

        public static bool SaveSerialSetting(string port, int baud)
        {
            EnsureStorageFiles();
            lock (SyncRoot)
            {
                SerialSetting s = new SerialSetting
                {
                    COM = string.IsNullOrEmpty(port) ? "COM3" : port.Trim(),
                    BAUD = baud > 0 ? baud : 57600
                };
                return WriteJsonAtomic(SerialFilePath, s, false);
            }
        }

        public static bool ExportOwnersCsv(string filePath, IList<CardOwner> list)
        {
            if (string.IsNullOrEmpty(filePath) || list == null) return false;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("卡号,姓名,学号/工号,性别,部门/身份,是否启用,备注");
                for (int i = 0; i < list.Count; i++)
                {
                    CardOwner o = list[i];
                    sb.AppendLine(string.Format("{0},{1},{2},{3},{4},{5},{6}",
                        CsvCell(o.cardnum),
                        CsvCell(o.name),
                        CsvCell(o.stuid),
                        CsvCell(o.sex),
                        CsvCell(o.dept),
                        o.enabled ? "启用" : "停用",
                        CsvCell(o.remark)));
                }
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool ExportRecordsCsv(string filePath, IList<GateRecord> list)
        {
            if (string.IsNullOrEmpty(filePath) || list == null) return false;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("时间,卡号,姓名,学号/工号,方向,判定结果,说明");
                for (int i = 0; i < list.Count; i++)
                {
                    GateRecord r = list[i];
                    sb.AppendLine(string.Format("{0},{1},{2},{3},{4},{5},{6}",
                        CsvCell(r.time),
                        CsvCell(r.cardnum),
                        CsvCell(r.name),
                        CsvCell(r.stuid),
                        CsvCell(r.direction),
                        CsvCell(r.result),
                        CsvCell(r.note)));
                }
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string CsvCell(string val)
        {
            string s = val ?? string.Empty;
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        private static bool WriteJsonAtomic(string targetPath, object obj, bool keepBackup)
        {
            try
            {
                string json = JsonConvert.SerializeObject(obj, Formatting.Indented);
                string tmpPath = targetPath + ".tmp";
                File.WriteAllText(tmpPath, json, Encoding.UTF8);
                if (File.Exists(targetPath))
                {
                    string bakPath = keepBackup ? (targetPath + ".bak") : null;
                    File.Replace(tmpPath, targetPath, bakPath);
                }
                else
                {
                    File.Move(tmpPath, targetPath);
                }
                return true;
            }
            catch
            {
                try
                {
                    File.WriteAllText(targetPath, JsonConvert.SerializeObject(obj, Formatting.Indented), Encoding.UTF8);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }
    }
}
