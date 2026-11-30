using _125GateApp.Data;
using System.Collections.Generic;

namespace _125GateApp
{
    public class CardInfo
    {
        public string cardnum { get; set; }
        public string name { get; set; }
        public string stuid { get; set; }
        public string sex { get; set; }
    }

    /// <summary>
    /// 兼容旧版调用入口：内部全部委托给线程安全的 DoorStorage。
    /// </summary>
    public static class JsonFormat
    {
        public static List<CardInfo> ReadSensorJson()
        {
            List<CardOwner> owners = DoorStorage.LoadOwners();
            List<CardInfo> list = new List<CardInfo>();
            for (int i = 0; i < owners.Count; i++)
            {
                list.Add(new CardInfo
                {
                    cardnum = owners[i].cardnum,
                    name = owners[i].name,
                    stuid = owners[i].stuid,
                    sex = owners[i].sex
                });
            }
            return list;
        }

        public static void AddJson(string cardnum, string name, string stuid, string sex)
        {
            DoorStorage.UpsertOwner(new CardOwner
            {
                cardnum = cardnum,
                name = name,
                stuid = stuid,
                sex = sex,
                dept = "普通人员",
                enabled = true
            });
        }
    }
}
