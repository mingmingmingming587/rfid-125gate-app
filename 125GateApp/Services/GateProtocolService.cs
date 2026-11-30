using Interfaces;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text.RegularExpressions;
using System.Threading;

namespace _125GateApp.Services
{
    public delegate void StatusTextEventHandler(object sender, string message);

    public enum CardReadSource
    {
        RegisterTab,
        GateMonitorTab
    }

    public class ProtocolFrameEventArgs : EventArgs
    {
        public string HexText { get; set; }
        public string Description { get; set; }
    }

    public class CardReadEventArgs : EventArgs
    {
        public bool CardFound { get; set; }
        public string CardNumber { get; set; }
        public string RawMessage { get; set; }
        public CardReadSource Source { get; set; }
    }

    public class MotorResultEventArgs : EventArgs
    {
        public bool Success { get; set; }
        public byte Direction { get; set; }
        public string Message { get; set; }
    }

    public class AlarmResultEventArgs : EventArgs
    {
        public bool Success { get; set; }
        public bool IsOnboardBuzzer { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    /// 封装 F-Table 125K 阅读器、道闸执行器与声光报警器的 RS485 串口通信协议。
    /// </summary>
    public class GateProtocolService : IDisposable
    {
        private static readonly byte[] TargetReader125K = new byte[] { 0x00, 0x00, 0x03, 0x01 };
        private static readonly byte[] TargetActuator020B = new byte[] { 0x00, 0x00, 0x02, 0x0B };
        private static readonly byte[] TargetAcoustoAlarm = new byte[] { 0x00, 0x00, 0x02, 0x05 };
        private static readonly byte[] LocalHostId = new byte[] { 0x00, 0x00, 0x00, 0x00 };

        private readonly Random _rng = new Random();
        private readonly object _serialLock = new object();
        private readonly Queue<PendingTx> _txQueue = new Queue<PendingTx>();
        private readonly AutoResetEvent _txSignal = new AutoResetEvent(false);
        private readonly Thread _txWorker;
        private DateTime _lastSerialWriteUtc = DateTime.MinValue;
        private const int Rs485InterFrameMs = 80;
        private bool _serialHooked = false;
        private volatile bool _disposed = false;

        private class PendingTx
        {
            public byte[] Frame;
            public string Hex;
            public string Description;
        }

        private CardReadSource _pendingReadSource = CardReadSource.GateMonitorTab;
        private byte _lastMotorDirection = 0x01;
        private int _lastServoTargetValue = 90;
        private bool _lastServoOpening = true;
        private bool _lastAcoustoTurnOn = false;

        public bool IsPortOpen
        {
            get
            {
                return ComHelper.sp != null && ComHelper.sp.IsOpen;
            }
        }

        public string CurrentPortName { get; private set; }
        public int CurrentBaudRate { get; private set; }

        public event EventHandler<ProtocolFrameEventArgs> FrameSent;
        public event EventHandler<ProtocolFrameEventArgs> FrameReceived;
        public event EventHandler<CardReadEventArgs> CardReadCompleted;
        public event EventHandler<MotorResultEventArgs> MotorActionCompleted;
        public event EventHandler<AlarmResultEventArgs> AlarmActionCompleted;
        public event StatusTextEventHandler ConnectionStatusChanged;

        public GateProtocolService()
        {
            CurrentPortName = "COM3";
            CurrentBaudRate = 57600;

            _txWorker = new Thread(SerialTxWorkerLoop);
            _txWorker.IsBackground = true;
            _txWorker.Name = "RS485TxWorker";
            _txWorker.Start();
        }

        public static string[] GetAvailablePorts()
        {
            try
            {
                string[] ports = SerialPort.GetPortNames();
                Array.Sort(ports, StringComparer.OrdinalIgnoreCase);
                return ports;
            }
            catch
            {
                return new string[0];
            }
        }

        public bool OpenPort(string portName, int baudRate, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrEmpty(portName))
            {
                errorMessage = "请选择有效串口号。";
                return false;
            }

            try
            {
                ClosePort();

                bool opened = ComHelper.openPort(portName, baudRate);
                if (opened && ComHelper.sp != null && ComHelper.sp.IsOpen)
                {
                    HookSerialDataReceived();
                    CurrentPortName = portName;
                    CurrentBaudRate = baudRate;
                    RaiseConnectionChanged(string.Format("串口已连接：{0} ({1} bps)", portName, baudRate));
                    return true;
                }

                errorMessage = string.Format("串口 {0} 打开失败，请检查设备连接或端口是否被占用。", portName);
                RaiseConnectionChanged(string.Format("串口未连接（{0} 打开失败）", portName));
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = string.Format("打开串口 {0} 异常：{1}", portName, ex.Message);
                RaiseConnectionChanged("串口未连接");
                return false;
            }
        }

        public void ClosePort()
        {
            try
            {
                if (ComHelper.sp != null && _serialHooked)
                {
                    ComHelper.sp.DataReceived -= OnSerialDataReceived;
                    _serialHooked = false;
                }
                ComHelper.closePort();
            }
            catch
            {
                _serialHooked = false;
            }
            RaiseConnectionChanged("串口已断开");
        }

        private void HookSerialDataReceived()
        {
            if (ComHelper.sp != null)
            {
                ComHelper.sp.DataReceived -= OnSerialDataReceived;
                ComHelper.sp.DataReceived += OnSerialDataReceived;
                _serialHooked = true;
            }
        }

        private void OnSerialDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                Thread.Sleep(50);
                if (ComHelper.sp == null || !ComHelper.sp.IsOpen)
                {
                    return;
                }
                int len = ComHelper.sp.BytesToRead;
                if (len <= 0)
                {
                    return;
                }
                byte[] recbuf = new byte[len];
                ComHelper.sp.Read(recbuf, 0, len);
                ProcessIncomingBuffer(recbuf, len);
            }
            catch
            {
            }
        }

        private void ProcessIncomingBuffer(byte[] rawBuffer, int len)
        {
            List<byte[]> frames = Protocol.bytesHandle(rawBuffer, len);
            if (frames == null)
            {
                return;
            }

            foreach (byte[] frame in frames)
            {
                ProtocolModel model = Protocol.byteToProtocolModel(frame, frame.Length);
                if (model != null)
                {
                    string hex = Protocol.byteToHexString(frame);
                    string desc = DescribeOrderCode(model.OrderCode);
                    RaiseFrameReceived(hex, desc);
                    DispatchProtocolModel(model);
                }
            }
        }

        private void DispatchProtocolModel(ProtocolModel p)
        {
            if (p == null || p.OrderCode == null || p.OrderCode.Length < 2)
            {
                return;
            }

            byte[] content = p.Content ?? new byte[0];

            if (MatchesCode(p.OrderCode, Protocol.SingleCard_ACK))
            {
                HandleSingleCardAck(content);
            }
            else if (MatchesCode(p.OrderCode, Protocol.STEPMOTOR_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                string msg = ok
                    ? (_lastMotorDirection == 0x01 ? "步进电机正转开闸成功" : "步进电机反转关闸成功")
                    : "步进电机执行失败，请检查执行器连接";
                if (MotorActionCompleted != null)
                {
                    MotorActionCompleted(this, new MotorResultEventArgs
                    {
                        Success = ok,
                        Direction = _lastMotorDirection,
                        Message = msg
                    });
                }
            }
            else if (MatchesCode(p.OrderCode, Protocol.STEERING_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                string msg = ok
                    ? string.Format(_lastServoOpening ? "舵机开闸到位（目标 {0}）" : "舵机关闸复位（目标 {0}）", _lastServoTargetValue)
                    : "舵机执行失败，请检查 020B 舵机连接";
                if (MotorActionCompleted != null)
                {
                    MotorActionCompleted(this, new MotorResultEventArgs
                    {
                        Success = ok,
                        Direction = _lastServoOpening ? (byte)0x01 : (byte)0x02,
                        Message = msg
                    });
                }
            }
            else if (MatchesCode(p.OrderCode, Protocol.ACOUSTOALARM_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                string msg = ok
                    ? (_lastAcoustoTurnOn ? "声光报警器已开启" : "声光报警器已关闭")
                    : "声光报警器响应失败";
                if (AlarmActionCompleted != null)
                {
                    AlarmActionCompleted(this, new AlarmResultEventArgs
                    {
                        Success = ok,
                        IsOnboardBuzzer = false,
                        Message = msg
                    });
                }
            }
            else if (MatchesCode(p.OrderCode, Protocol.BuzzerControl_ACK))
            {
                bool ok = content.Length >= 3 && content[2] == 0x01;
                if (AlarmActionCompleted != null)
                {
                    AlarmActionCompleted(this, new AlarmResultEventArgs
                    {
                        Success = ok,
                        IsOnboardBuzzer = true,
                        Message = ok ? "125K 板载蜂鸣器已响应" : "125K 板载蜂鸣器响应失败"
                    });
                }
            }
        }

        private void HandleSingleCardAck(byte[] content)
        {
            // 下位机无卡时返回 1 字节 0xFF，需拦截以免按 ASCII 解码成乱码并误触发报警
            if (content == null || content.Length == 0 || (content.Length == 1 && content[0] == 0xFF))
            {
                if (CardReadCompleted != null)
                {
                    CardReadCompleted(this, new CardReadEventArgs
                    {
                        CardFound = false,
                        CardNumber = string.Empty,
                        RawMessage = "未检测到 125K 卡片",
                        Source = _pendingReadSource
                    });
                }
                return;
            }

            string cardStr = Protocol.BytesToString(content);
            if (cardStr != null)
            {
                cardStr = cardStr.Trim('\0', ' ', '\r', '\n', '\t');
            }
            else
            {
                cardStr = string.Empty;
            }

            if (!IsValidCardNumber(cardStr))
            {
                if (CardReadCompleted != null)
                {
                    CardReadCompleted(this, new CardReadEventArgs
                    {
                        CardFound = false,
                        CardNumber = string.Empty,
                        RawMessage = string.Format("读卡数据异常：{0}", cardStr),
                        Source = _pendingReadSource
                    });
                }
                return;
            }

            if (CardReadCompleted != null)
            {
                CardReadCompleted(this, new CardReadEventArgs
                {
                    CardFound = true,
                    CardNumber = cardStr,
                    RawMessage = cardStr,
                    Source = _pendingReadSource
                });
            }
        }

        public static bool IsValidCardNumber(string cardNumber)
        {
            if (string.IsNullOrEmpty(cardNumber))
            {
                return false;
            }
            return Regex.IsMatch(cardNumber.Trim(), @"^\d{6,12}$");
        }

        public bool RequestSingleCard(CardReadSource source, out string errorMsg)
        {
            _pendingReadSource = source;
            byte[] content = new byte[] { 0x00 };
            return SendCommand(TargetReader125K, Protocol.SingleCard_REQ, content, "单次寻卡请求", out errorMsg);
        }

        public bool ControlStepMotor(byte direction, int angle, out string errorMsg)
        {
            _lastMotorDirection = direction;
            if (angle <= 0) angle = 90;
            if (angle > 720) angle = 720;

            byte[] content = new byte[11];
            content[0] = direction;
            content[1] = (byte)(angle >> 8);
            content[2] = (byte)angle;

            string desc = string.Format("步进电机{0} {1}°", direction == 0x01 ? "正转开闸" : "反转关闸", angle);
            return SendCommand(TargetActuator020B, Protocol.STEPMOTOR_REQ, content, desc, out errorMsg);
        }

        public bool ControlServo(int angleOrPulse, bool isOpening, out string errorMsg)
        {
            if (angleOrPulse < 0) angleOrPulse = 0;
            if (angleOrPulse > 200) angleOrPulse = 200;

            _lastServoTargetValue = angleOrPulse;
            _lastServoOpening = isOpening;

            byte[] content = new byte[9];
            content[0] = (byte)angleOrPulse;

            string desc = string.Format("舵机{0} ({1})", isOpening ? "开闸" : "关闸复位", angleOrPulse);
            return SendCommand(TargetActuator020B, Protocol.STEERING_REQ, content, desc, out errorMsg);
        }

        public bool ControlAcoustoAlarm(bool turnOn, out string errorMsg)
        {
            // AcoustoAlarm 协议约定：0x01 开启报警，0x02 关闭报警
            _lastAcoustoTurnOn = turnOn;
            byte[] content = new byte[]
            {
                turnOn ? (byte)0x01 : (byte)0x02,
                0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
            };
            return SendCommand(TargetAcoustoAlarm, Protocol.ACOUSTOALARM_REQ, content, turnOn ? "开启声光报警器" : "关闭声光报警器", out errorMsg);
        }

        public bool ControlOnboardBuzzer(bool turnOn, out string errorMsg)
        {
            byte[] content = new byte[]
            {
                turnOn ? (byte)0x01 : (byte)0x00,
                0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
            };
            return SendCommand(TargetReader125K, Protocol.BuzzerControl_REQ, content, turnOn ? "开启125K板载蜂鸣器" : "关闭125K板载蜂鸣器", out errorMsg);
        }

        private bool SendCommand(byte[] targetId, byte[] orderCode, byte[] content, string description, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (!IsPortOpen)
            {
                errorMsg = "串口未连接，请先前往【设备连接】页选择串口并点击连接。";
                return false;
            }

            byte comType = ConsumeType.getType(ConsumeType.RS485, ConsumeType.WIRED);
            byte order = Protocol.getOrder(true, false, false, 2, false);
            byte randomByte;
            lock (_serialLock)
            {
                randomByte = (byte)_rng.Next(1, 250);
            }

            byte[] frame = Protocol.sendMsg(comType, order, randomByte, LocalHostId, targetId, orderCode, content);
            string hex = Protocol.byteToHexString(frame);

            try
            {
                lock (_serialLock)
                {
                    _txQueue.Enqueue(new PendingTx
                    {
                        Frame = frame,
                        Hex = hex,
                        Description = description
                    });
                }
                _txSignal.Set();
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = string.Format("发送串口指令失败：{0}", ex.Message);
                return false;
            }
        }

        private void SerialTxWorkerLoop()
        {
            while (!_disposed)
            {
                PendingTx next = null;
                lock (_serialLock)
                {
                    if (_txQueue.Count > 0)
                    {
                        next = _txQueue.Dequeue();
                    }
                }

                if (next == null)
                {
                    _txSignal.WaitOne(100);
                    continue;
                }

                // 保证 RS485 半双工总线上连续两帧至少间隔 80ms，防止从机回传 ACK 与下一帧冲突丢包
                double elapsedMs = (DateTime.UtcNow - _lastSerialWriteUtc).TotalMilliseconds;
                if (elapsedMs < Rs485InterFrameMs)
                {
                    int waitMs = (int)Math.Ceiling(Rs485InterFrameMs - elapsedMs);
                    if (waitMs > 0)
                    {
                        Thread.Sleep(waitMs);
                    }
                }

                try
                {
                    if (ComHelper.sp != null && ComHelper.sp.IsOpen)
                    {
                        ComHelper.sp.Write(next.Frame, 0, next.Frame.Length);
                        _lastSerialWriteUtc = DateTime.UtcNow;
                        RaiseFrameSent(next.Hex, next.Description);
                    }
                }
                catch
                {
                }
            }
        }

        private static bool MatchesCode(byte[] a, byte[] b)
        {
            return a != null && b != null && a.Length >= 2 && b.Length >= 2 && a[0] == b[0] && a[1] == b[1];
        }

        private static string DescribeOrderCode(byte[] code)
        {
            if (code == null || code.Length < 2) return "未知指令";
            if (MatchesCode(code, Protocol.SingleCard_ACK)) return "寻卡响应";
            if (MatchesCode(code, Protocol.STEPMOTOR_ACK)) return "步进电机应答";
            if (MatchesCode(code, Protocol.STEERING_ACK)) return "舵机应答";
            if (MatchesCode(code, Protocol.ACOUSTOALARM_ACK)) return "声光报警器应答";
            if (MatchesCode(code, Protocol.BuzzerControl_ACK)) return "板载蜂鸣器应答";
            return string.Format("指令 {0:X2} {1:X2}", code[0], code[1]);
        }

        private void RaiseFrameSent(string hex, string desc)
        {
            if (FrameSent != null)
            {
                FrameSent(this, new ProtocolFrameEventArgs { HexText = hex, Description = desc });
            }
        }

        private void RaiseFrameReceived(string hex, string desc)
        {
            if (FrameReceived != null)
            {
                FrameReceived(this, new ProtocolFrameEventArgs { HexText = hex, Description = desc });
            }
        }

        private void RaiseConnectionChanged(string status)
        {
            if (ConnectionStatusChanged != null)
            {
                ConnectionStatusChanged(this, status);
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < 6; i++)
            {
                int remaining;
                lock (_serialLock)
                {
                    remaining = _txQueue.Count;
                }
                if (remaining == 0) break;
                Thread.Sleep(60);
            }
            _disposed = true;
            _txSignal.Set();
            ClosePort();
        }
    }
}
