using Interfaces;
using System;
using System.Text.RegularExpressions;

namespace _125GateApp.Hardware
{
    public class CardArrivedEventArgs : EventArgs
    {
        public bool CardPresent { get; set; }
        public string CardNo { get; set; }
        public string Caller { get; set; }
        public string Hint { get; set; }
    }

    public class HardwareReplyEventArgs : EventArgs
    {
        public string Action { get; set; }
        public bool Ok { get; set; }
        public string Detail { get; set; }
    }

    /// <summary>
    /// F-Table 125K 阅读器、步进电机与声光报警控制指令编码及应答分发（仅支持真实硬件）。
    /// </summary>
    public class DeviceFrameProtocol
    {
        private static readonly byte[] HostAddr = new byte[] { 0x00, 0x00, 0x00, 0x00 };
        private static readonly byte[] ReaderNode = new byte[] { 0x00, 0x00, 0x03, 0x01 };
        private static readonly byte[] MotorNode = new byte[] { 0x00, 0x00, 0x02, 0x0B };
        private static readonly byte[] AlarmNode = new byte[] { 0x00, 0x00, 0x02, 0x05 };

        private readonly PortTransport _transport;
        private readonly Random _seqRng = new Random();
        private string _activeCardCaller = "GATE";
        private bool _lastMotorForward = true;
        private bool _lastRfState = true;
        private bool _lastAlarmState = false;

        public event EventHandler<CardArrivedEventArgs> CardArrived;
        public event EventHandler<HardwareReplyEventArgs> ReplyArrived;

        public DeviceFrameProtocol(PortTransport transport)
        {
            _transport = transport;
            _transport.PacketReceived += HandlePacket;
        }

        public static bool IsCardNumberLegal(string cardNo)
        {
            if (string.IsNullOrEmpty(cardNo)) return false;
            return Regex.IsMatch(cardNo.Trim(), @"^\d{6,12}$");
        }

        public bool QueryCardOnce(string caller, out string errorMsg)
        {
            _activeCardCaller = string.IsNullOrEmpty(caller) ? "GATE" : caller;
            return SendFrame(ReaderNode, Protocol.SingleCard_REQ, new byte[] { 0x00 }, "单次寻卡", out errorMsg);
        }

        public bool CheckReaderLink(out string errorMsg)
        {
            return SendFrame(ReaderNode, Protocol.COMTEST_REQ, new byte[] { 0x00 }, "串口通信测试", out errorMsg);
        }

        public bool SwitchRfField(bool open, out string errorMsg)
        {
            _lastRfState = open;
            byte[] payload = new byte[] { open ? (byte)0x01 : (byte)0x00 };
            return SendFrame(ReaderNode, Protocol.RFIDSWITCH_REQ, payload, open ? "开启射频" : "关闭射频", out errorMsg);
        }

        public bool DriveStepMotor(bool forward, int angle, out string errorMsg)
        {
            _lastMotorForward = forward;
            if (angle < 15) angle = 90;
            if (angle > 720) angle = 720;

            byte[] payload = new byte[11];
            payload[0] = forward ? (byte)0x01 : (byte)0x02;
            payload[1] = (byte)(angle >> 8);
            payload[2] = (byte)angle;

            string tag = string.Format("步进电机{0} {1}°", forward ? "正转开门" : "反转关门", angle);
            return SendFrame(MotorNode, Protocol.STEPMOTOR_REQ, payload, tag, out errorMsg);
        }

        public bool SwitchAcoustoAlarm(bool enable, out string errorMsg)
        {
            // 官方 AcoustoAlarm.dll 协议约定：开启发 0x01，关闭必须发 0x02（发 0x00 硬件不会停响）
            _lastAlarmState = enable;
            byte[] payload = new byte[9];
            payload[0] = enable ? (byte)0x01 : (byte)0x02;
            return SendFrame(AlarmNode, Protocol.ACOUSTOALARM_REQ, payload, enable ? "开启声光报警" : "关闭声光报警", out errorMsg);
        }

        public bool SwitchOnboardBuzzer(bool enable, out string errorMsg)
        {
            byte[] payload = new byte[9];
            payload[0] = enable ? (byte)0x01 : (byte)0x00;
            return SendFrame(ReaderNode, Protocol.BuzzerControl_REQ, payload, enable ? "开启板载蜂鸣器" : "关闭板载蜂鸣器", out errorMsg);
        }

        private bool SendFrame(byte[] target, byte[] orderCode, byte[] content, string tag, out string errorMsg)
        {
            byte comType = ConsumeType.getType(ConsumeType.RS485, ConsumeType.WIRED);
            byte orderByte = Protocol.getOrder(true, false, false, 2, false);
            byte seq;
            lock (_seqRng)
            {
                seq = (byte)_seqRng.Next(1, 250);
            }
            byte[] frame = Protocol.sendMsg(comType, orderByte, seq, HostAddr, target, orderCode, content);
            string hex = Protocol.byteToHexString(frame);
            return _transport.EnqueueSend(frame, hex, tag, out errorMsg);
        }

        private void HandlePacket(ProtocolModel p)
        {
            if (p == null || p.OrderCode == null || p.OrderCode.Length < 2) return;
            byte[] content = p.Content ?? new byte[0];

            if (CodeEquals(p.OrderCode, Protocol.SingleCard_ACK))
            {
                ProcessSingleCardAck(content);
            }
            else if (CodeEquals(p.OrderCode, Protocol.STEPMOTOR_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                string detail = ok
                    ? (_lastMotorForward ? "步进电机正转开门执行成功" : "步进电机反转关门复位成功")
                    : "步进电机执行失败，请检查 020B 执行模块连接";
                RaiseReply("MOTOR", ok, detail);
            }
            else if (CodeEquals(p.OrderCode, Protocol.ACOUSTOALARM_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                string detail = ok
                    ? (_lastAlarmState ? "声光报警器已开启" : "声光报警器已关闭")
                    : "声光报警器通信失败";
                RaiseReply("ACOUSTO", ok, detail);
            }
            else if (CodeEquals(p.OrderCode, Protocol.BuzzerControl_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                RaiseReply("BUZZER", ok, ok ? "125K 板载蜂鸣器已响应" : "125K 板载蜂鸣器无应答");
            }
            else if (CodeEquals(p.OrderCode, Protocol.COMTEST_ACK))
            {
                bool ok = content.Length >= 1 && content[0] == 0x01;
                RaiseReply("COMTEST", ok, ok ? "125K 阅读器串口通信正常" : "串口测试返回异常");
            }
            else if (CodeEquals(p.OrderCode, Protocol.RFIDSWITCH_ACK))
            {
                bool ok = content.Length >= 1 && content[0] == 0x01;
                string detail = ok ? (_lastRfState ? "125K 射频天线已开启" : "125K 射频天线已关闭") : "射频开关操作失败";
                RaiseReply("RFID", ok, detail);
            }
        }

        private void ProcessSingleCardAck(byte[] content)
        {
            if (content == null || content.Length == 0 || (content.Length == 1 && content[0] == 0xFF))
            {
                if (CardArrived != null)
                {
                    CardArrived(this, new CardArrivedEventArgs
                    {
                        CardPresent = false,
                        CardNo = string.Empty,
                        Caller = _activeCardCaller,
                        Hint = "未检测到低频卡（返回 0xFF）"
                    });
                }
                return;
            }

            string raw = Protocol.BytesToString(content);
            raw = raw != null ? raw.Trim('\0', ' ', '\r', '\n', '\t') : string.Empty;
            if (!IsCardNumberLegal(raw))
            {
                if (CardArrived != null)
                {
                    CardArrived(this, new CardArrivedEventArgs
                    {
                        CardPresent = false,
                        CardNo = string.Empty,
                        Caller = _activeCardCaller,
                        Hint = string.Format("读卡数据格式异常：{0}", raw)
                    });
                }
                return;
            }

            if (CardArrived != null)
            {
                CardArrived(this, new CardArrivedEventArgs
                {
                    CardPresent = true,
                    CardNo = raw,
                    Caller = _activeCardCaller,
                    Hint = "读卡成功"
                });
            }
        }

        private void RaiseReply(string action, bool ok, string detail)
        {
            if (ReplyArrived != null)
            {
                ReplyArrived(this, new HardwareReplyEventArgs
                {
                    Action = action,
                    Ok = ok,
                    Detail = detail
                });
            }
        }

        private static bool CodeEquals(byte[] a, byte[] b)
        {
            return a != null && b != null && a.Length >= 2 && b.Length >= 2 && a[0] == b[0] && a[1] == b[1];
        }
    }
}
