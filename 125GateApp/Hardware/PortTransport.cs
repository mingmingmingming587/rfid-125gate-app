using Interfaces;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;

namespace _125GateApp.Hardware
{
    public class FrameTraceEventArgs : EventArgs
    {
        public bool IsOutgoing { get; set; }
        public string HexString { get; set; }
        public string Tag { get; set; }
    }

    public class PortStateEventArgs : EventArgs
    {
        public bool Connected { get; set; }
        public string StatusText { get; set; }
    }

    /// <summary>
    /// 封装真实串口开关、RS485 发送排队（帧间间隔 >= 85ms）及接收帧拆包。
    /// </summary>
    public class PortTransport : IDisposable
    {
        private class OutgoingPacket
        {
            public byte[] Bytes;
            public string Hex;
            public string Tag;
        }

        private readonly object _queueLock = new object();
        private readonly Queue<OutgoingPacket> _sendQueue = new Queue<OutgoingPacket>();
        private readonly AutoResetEvent _queueSignal = new AutoResetEvent(false);
        private readonly Thread _workerThread;
        private DateTime _lastTxUtc = DateTime.MinValue;
        private const int FrameGapMs = 85;
        private bool _rxHooked = false;
        private volatile bool _stopped = false;

        public string ActivePort { get; private set; }
        public int ActiveBaud { get; private set; }

        public bool IsConnected
        {
            get { return ComHelper.sp != null && ComHelper.sp.IsOpen; }
        }

        public event EventHandler<FrameTraceEventArgs> FrameTraced;
        public event EventHandler<PortStateEventArgs> StateChanged;
        public event Action<ProtocolModel> PacketReceived;

        public PortTransport()
        {
            ActivePort = "COM3";
            ActiveBaud = 57600;
            _workerThread = new Thread(SendLoop);
            _workerThread.IsBackground = true;
            _workerThread.Name = "SerialTxQueueWorker";
            _workerThread.Start();
        }

        public static string[] ListSystemPorts()
        {
            try
            {
                string[] list = SerialPort.GetPortNames();
                Array.Sort(list, StringComparer.OrdinalIgnoreCase);
                return list;
            }
            catch
            {
                return new string[0];
            }
        }

        public bool Connect(string portName, int baudRate, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (string.IsNullOrEmpty(portName))
            {
                errorMsg = "请先选择串口号。";
                return false;
            }

            try
            {
                Disconnect();
                bool ok = ComHelper.openPort(portName, baudRate);
                if (ok && ComHelper.sp != null && ComHelper.sp.IsOpen)
                {
                    ComHelper.sp.DataReceived -= OnSerialRx;
                    ComHelper.sp.DataReceived += OnSerialRx;
                    _rxHooked = true;
                    ActivePort = portName;
                    ActiveBaud = baudRate;
                    NotifyState(true, string.Format("已连接 {0} ({1} bps)", portName, baudRate));
                    return true;
                }
                errorMsg = string.Format("打开串口 {0} 失败，请检查设备连接或占用情况。", portName);
                NotifyState(false, errorMsg);
                return false;
            }
            catch (Exception ex)
            {
                errorMsg = string.Format("串口打开异常：{0}", ex.Message);
                NotifyState(false, "未连接");
                return false;
            }
        }

        public void Disconnect()
        {
            try
            {
                lock (_queueLock)
                {
                    _sendQueue.Clear();
                }
                if (ComHelper.sp != null)
                {
                    if (_rxHooked)
                    {
                        ComHelper.sp.DataReceived -= OnSerialRx;
                        _rxHooked = false;
                    }
                    ComHelper.closePort();
                }
            }
            catch
            {
                _rxHooked = false;
            }
            NotifyState(false, "未连接");
        }

        public bool EnqueueSend(byte[] frame, string hex, string tag, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (!IsConnected)
            {
                errorMsg = "串口未连接，请先前往【设备与串口】页面连接硬件串口。";
                return false;
            }

            lock (_queueLock)
            {
                _sendQueue.Enqueue(new OutgoingPacket
                {
                    Bytes = frame,
                    Hex = hex,
                    Tag = tag
                });
            }
            _queueSignal.Set();
            return true;
        }

        private void SendLoop()
        {
            while (!_stopped)
            {
                OutgoingPacket pkt = null;
                lock (_queueLock)
                {
                    if (_sendQueue.Count > 0)
                    {
                        pkt = _sendQueue.Dequeue();
                    }
                }

                if (pkt == null)
                {
                    _queueSignal.WaitOne(100);
                    continue;
                }

                double passed = (DateTime.UtcNow - _lastTxUtc).TotalMilliseconds;
                if (passed < FrameGapMs)
                {
                    int sleepMs = (int)Math.Ceiling(FrameGapMs - passed);
                    if (sleepMs > 0) Thread.Sleep(sleepMs);
                }

                try
                {
                    if (ComHelper.sp != null && ComHelper.sp.IsOpen)
                    {
                        ComHelper.sp.Write(pkt.Bytes, 0, pkt.Bytes.Length);
                        _lastTxUtc = DateTime.UtcNow;
                        if (FrameTraced != null)
                        {
                            FrameTraced(this, new FrameTraceEventArgs
                            {
                                IsOutgoing = true,
                                HexString = pkt.Hex,
                                Tag = pkt.Tag
                            });
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private void OnSerialRx(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                Thread.Sleep(50);
                if (ComHelper.sp == null || !ComHelper.sp.IsOpen) return;
                int count = ComHelper.sp.BytesToRead;
                if (count <= 0) return;

                byte[] buf = new byte[count];
                ComHelper.sp.Read(buf, 0, count);
                List<byte[]> frames = Protocol.bytesHandle(buf, count);
                if (frames == null) return;

                foreach (byte[] f in frames)
                {
                    ProtocolModel pm = Protocol.byteToProtocolModel(f, f.Length);
                    if (pm == null) continue;
                    string hex = Protocol.byteToHexString(f);
                    if (FrameTraced != null)
                    {
                        FrameTraced(this, new FrameTraceEventArgs
                        {
                            IsOutgoing = false,
                            HexString = hex,
                            Tag = "硬件应答"
                        });
                    }
                    if (PacketReceived != null)
                    {
                        PacketReceived(pm);
                    }
                }
            }
            catch
            {
            }
        }

        private void NotifyState(bool connected, string text)
        {
            if (StateChanged != null)
            {
                StateChanged(this, new PortStateEventArgs
                {
                    Connected = connected,
                    StatusText = text
                });
            }
        }

        public void Dispose()
        {
            _stopped = true;
            _queueSignal.Set();
            Disconnect();
        }
    }
}
