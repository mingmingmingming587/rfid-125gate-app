using System;

namespace _125GateApp.Data
{
    public class CardOwner
    {
        public string cardnum { get; set; }
        public string name { get; set; }
        public string stuid { get; set; }
        public string sex { get; set; }
        public string dept { get; set; }
        public bool enabled { get; set; }
        public string remark { get; set; }

        public CardOwner()
        {
            cardnum = string.Empty;
            name = string.Empty;
            stuid = string.Empty;
            sex = "男";
            dept = "普通人员";
            enabled = true;
            remark = string.Empty;
        }
    }

    public class GateRecord
    {
        public string time { get; set; }
        public string cardnum { get; set; }
        public string name { get; set; }
        public string stuid { get; set; }
        public string direction { get; set; }
        public string result { get; set; }
        public string note { get; set; }

        public GateRecord()
        {
            time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            cardnum = string.Empty;
            name = "-";
            stuid = "-";
            direction = "进门";
            result = string.Empty;
            note = string.Empty;
        }
    }

    public class SerialSetting
    {
        public string COM { get; set; }
        public int BAUD { get; set; }

        public SerialSetting()
        {
            COM = "COM3";
            BAUD = 57600;
        }
    }

    public class DoorRuntimeOption
    {
        public int MotorAngle { get; set; }
        public int AutoCloseSec { get; set; }
        public int PollIntervalMs { get; set; }
        public int AlarmDurationSec { get; set; }
        public int RepeatGuardSec { get; set; }
        public bool RequireTakeAwayCard { get; set; }
        public bool AutoCloseDoor { get; set; }
        public bool LinkOnboardBuzzer { get; set; }

        public DoorRuntimeOption()
        {
            MotorAngle = 90;
            AutoCloseSec = 5;
            PollIntervalMs = 800;
            AlarmDurationSec = 3;
            RepeatGuardSec = 3;
            RequireTakeAwayCard = true;
            AutoCloseDoor = true;
            LinkOnboardBuzzer = true;
        }
    }
}
