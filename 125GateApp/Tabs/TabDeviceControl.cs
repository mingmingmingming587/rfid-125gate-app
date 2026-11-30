using _125GateApp.Data;
using _125GateApp.Hardware;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Tabs
{
    /// <summary>
    /// 页面1：设备与串口（纯真实硬件串口连接、运行参数设置、硬件单元联调）。
    /// </summary>
    public class TabDeviceControl : UserControl
    {
        private PortTransport _transport;
        private DeviceFrameProtocol _protocol;

        private ComboBox _cbPort;
        private ComboBox _cbBaud;
        private Button _btnRefresh;
        private Button _btnConnect;
        private Button _btnDisconnect;
        private Button _btnSaveCom;
        private Label _lblConnState;

        private NumericUpDown _nudAngle;
        private NumericUpDown _nudCloseSec;
        private NumericUpDown _nudPollMs;
        private NumericUpDown _nudAlarmSec;
        private NumericUpDown _nudRepeatSec;
        private CheckBox _chkTakeAway;
        private CheckBox _chkAutoClose;
        private CheckBox _chkLinkBuzzer;
        private Button _btnSaveOpt;
        private Button _btnResetOpt;

        private TextBox _txtHwFeedback;

        public event EventHandler OptionsUpdated;

        public TabDeviceControl()
        {
            BuildLayout();
        }

        public void BindServices(PortTransport transport, DeviceFrameProtocol protocol)
        {
            _transport = transport;
            _protocol = protocol;
            ReloadConfig();
        }

        public void ReloadConfig()
        {
            RefreshPortList();
            SerialSetting serial = DoorStorage.LoadSerialSetting();
            if (!string.IsNullOrEmpty(serial.COM))
            {
                if (!_cbPort.Items.Contains(serial.COM))
                {
                    _cbPort.Items.Insert(0, serial.COM);
                }
                _cbPort.Text = serial.COM;
            }
            _cbBaud.Text = serial.BAUD.ToString();

            DoorRuntimeOption opt = DoorStorage.LoadOptions();
            ApplyOptionToControls(opt);

            if (_transport != null)
            {
                ApplyPortState(_transport.IsConnected, _transport.IsConnected
                    ? string.Format("已连接 {0} ({1} bps)", _transport.ActivePort, _transport.ActiveBaud)
                    : "未连接串口");
            }
        }

        public void ApplyPortState(bool connected, string statusText)
        {
            _lblConnState.Text = "串口状态：" + (string.IsNullOrEmpty(statusText) ? (connected ? "已连接" : "未连接") : statusText);
            _btnConnect.Enabled = !connected;
            _btnDisconnect.Enabled = connected;
        }

        public void ShowHardwareReply(HardwareReplyEventArgs e)
        {
            if (e == null) return;
            string prefix = e.Ok ? "[成功] " : "[失败] ";
            _txtHwFeedback.Text = string.Format("{0}  {1}{2}（{3}）",
                DateTime.Now.ToString("HH:mm:ss"), prefix, e.Detail, e.Action);
        }

        private void BuildLayout()
        {
            BackColor = Color.White;
            ForeColor = Color.Black;
            Font = PlainStyle.UiFont;
            AutoScroll = true;

            // 1. 串口连接设置
            GroupBox grpPort = new GroupBox();
            grpPort.Text = "串口连接配置（57600 bps，仅支持真实串口硬件）";
            grpPort.ForeColor = Color.Black;
            grpPort.BackColor = Color.White;
            grpPort.Location = new Point(14, 12);
            grpPort.Size = new Size(850, 108);

            Label lblPort = new Label { Text = "串口号：", Location = new Point(18, 30), AutoSize = true };
            _cbPort = new ComboBox { Location = new Point(76, 26), Size = new Size(105, 24), DropDownStyle = ComboBoxStyle.DropDown };

            _btnRefresh = PlainStyle.CreateButton("刷新串口", 190, 25, 82, 26);
            _btnRefresh.Click += delegate { RefreshPortList(); };

            Label lblBaud = new Label { Text = "波特率：", Location = new Point(292, 30), AutoSize = true };
            _cbBaud = new ComboBox { Location = new Point(350, 26), Size = new Size(92, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cbBaud.Items.AddRange(new object[] { "57600", "115200", "38400", "19200", "9600" });
            _cbBaud.SelectedIndex = 0;

            _btnConnect = PlainStyle.CreateButton("连接串口", 460, 25, 88, 26);
            _btnConnect.Click += OnConnectClick;

            _btnDisconnect = PlainStyle.CreateButton("断开连接", 556, 25, 88, 26);
            _btnDisconnect.Enabled = false;
            _btnDisconnect.Click += OnDisconnectClick;

            _btnSaveCom = PlainStyle.CreateButton("保存默认串口", 652, 25, 110, 26);
            _btnSaveCom.Click += OnSaveComClick;

            _lblConnState = new Label
            {
                Text = "串口状态：未连接",
                Location = new Point(18, 66),
                Size = new Size(810, 26),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(248, 248, 248),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0)
            };

            grpPort.Controls.AddRange(new Control[] {
                lblPort, _cbPort, _btnRefresh, lblBaud, _cbBaud,
                _btnConnect, _btnDisconnect, _btnSaveCom, _lblConnState
            });

            // 2. 门禁运行参数
            GroupBox grpOpt = new GroupBox();
            grpOpt.Text = "门禁控制参数（步进电机 & 刷卡防抖设置）";
            grpOpt.ForeColor = Color.Black;
            grpOpt.BackColor = Color.White;
            grpOpt.Location = new Point(14, 130);
            grpOpt.Size = new Size(850, 165);

            Label l1 = new Label { Text = "步进开门角度(°)：", Location = new Point(18, 30), AutoSize = true };
            _nudAngle = new NumericUpDown { Location = new Point(142, 27), Size = new Size(76, 24), Minimum = 15, Maximum = 720, Increment = 15, Value = 90 };

            Label l2 = new Label { Text = "延时自动关门(秒)：", Location = new Point(242, 30), AutoSize = true };
            _nudCloseSec = new NumericUpDown { Location = new Point(368, 27), Size = new Size(68, 24), Minimum = 1, Maximum = 60, Value = 5 };

            Label l3 = new Label { Text = "轮询寻卡周期(ms)：", Location = new Point(460, 30), AutoSize = true };
            _nudPollMs = new NumericUpDown { Location = new Point(588, 27), Size = new Size(76, 24), Minimum = 300, Maximum = 5000, Increment = 100, Value = 800 };

            Label l4 = new Label { Text = "声光报警时长(秒)：", Location = new Point(18, 66), AutoSize = true };
            _nudAlarmSec = new NumericUpDown { Location = new Point(142, 63), Size = new Size(76, 24), Minimum = 1, Maximum = 30, Value = 3 };

            Label l5 = new Label { Text = "同卡防抖间隔(秒)：", Location = new Point(242, 66), AutoSize = true };
            _nudRepeatSec = new NumericUpDown { Location = new Point(368, 63), Size = new Size(68, 24), Minimum = 1, Maximum = 30, Value = 3 };

            _chkTakeAway = new CheckBox
            {
                Text = "自动轮询需移开卡片后再触发下次验证",
                Location = new Point(18, 102),
                AutoSize = true,
                Checked = true
            };
            _chkAutoClose = new CheckBox
            {
                Text = "合法开门后延时反转关门",
                Location = new Point(282, 102),
                AutoSize = true,
                Checked = true
            };
            _chkLinkBuzzer = new CheckBox
            {
                Text = "拒绝通行时联动板载蜂鸣器",
                Location = new Point(478, 102),
                AutoSize = true,
                Checked = true
            };

            _btnSaveOpt = PlainStyle.CreateButton("保存参数", 656, 126, 90, 27);
            _btnSaveOpt.Click += OnSaveOptClick;

            _btnResetOpt = PlainStyle.CreateButton("恢复默认", 754, 126, 82, 27);
            _btnResetOpt.Click += OnResetOptClick;

            grpOpt.Controls.AddRange(new Control[] {
                l1, _nudAngle, l2, _nudCloseSec, l3, _nudPollMs,
                l4, _nudAlarmSec, l5, _nudRepeatSec,
                _chkTakeAway, _chkAutoClose, _chkLinkBuzzer,
                _btnSaveOpt, _btnResetOpt
            });

            // 3. 硬件单元联调测试
            GroupBox grpHw = new GroupBox();
            grpHw.Text = "硬件模块指令测试（真实 F-Table 帧指令：阅读器 0301 / 步进电机 020B / 声光报警 0205）";
            grpHw.ForeColor = Color.Black;
            grpHw.BackColor = Color.White;
            grpHw.Location = new Point(14, 306);
            grpHw.Size = new Size(850, 152);

            Button bCom = PlainStyle.CreateButton("阅读器通信测试 (0C 17)", 18, 28, 185, 28);
            bCom.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.CheckReaderLink(out err); }); };

            Button bRfOn = PlainStyle.CreateButton("开启射频天线 (0C 19)", 214, 28, 165, 28);
            bRfOn.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.SwitchRfField(true, out err); }); };

            Button bRfOff = PlainStyle.CreateButton("关闭射频天线 (0C 19)", 388, 28, 165, 28);
            bRfOff.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.SwitchRfField(false, out err); }); };

            Button bMotorFwd = PlainStyle.CreateButton("步进电机正转开门 (06 59)", 18, 66, 185, 28);
            bMotorFwd.Click += delegate
            {
                int angle = (int)_nudAngle.Value;
                RunProtocolAction(delegate(out string err) { return _protocol.DriveStepMotor(true, angle, out err); });
            };

            Button bMotorRev = PlainStyle.CreateButton("步进电机反转关门 (06 59)", 214, 66, 185, 28);
            bMotorRev.Click += delegate
            {
                int angle = (int)_nudAngle.Value;
                RunProtocolAction(delegate(out string err) { return _protocol.DriveStepMotor(false, angle, out err); });
            };

            Button bAlarmOn = PlainStyle.CreateButton("声光报警响 (06 5B 01)", 408, 66, 156, 28);
            bAlarmOn.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.SwitchAcoustoAlarm(true, out err); }); };

            Button bAlarmOff = PlainStyle.CreateButton("声光报警停 (06 5B 02)", 572, 66, 156, 28);
            bAlarmOff.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.SwitchAcoustoAlarm(false, out err); }); };

            Button bBuzzOn = PlainStyle.CreateButton("板载蜂鸣器开 (06 2D)", 562, 28, 140, 28);
            bBuzzOn.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.SwitchOnboardBuzzer(true, out err); }); };

            Button bBuzzOff = PlainStyle.CreateButton("板载蜂鸣器关", 710, 28, 124, 28);
            bBuzzOff.Click += delegate { RunProtocolAction(delegate(out string err) { return _protocol.SwitchOnboardBuzzer(false, out err); }); };

            Label lblReply = new Label { Text = "应答回执：", Location = new Point(18, 110), AutoSize = true };
            _txtHwFeedback = new TextBox
            {
                Location = new Point(92, 107),
                Size = new Size(742, 24),
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 248, 248),
                ForeColor = Color.Black,
                Text = "尚未执行硬件测试指令"
            };

            grpHw.Controls.AddRange(new Control[] {
                bCom, bRfOn, bRfOff, bBuzzOn, bBuzzOff,
                bMotorFwd, bMotorRev, bAlarmOn, bAlarmOff,
                lblReply, _txtHwFeedback
            });

            Controls.AddRange(new Control[] { grpPort, grpOpt, grpHw });
        }

        private delegate bool ProtocolInvoker(out string err);

        private void RunProtocolAction(ProtocolInvoker action)
        {
            if (_protocol == null || _transport == null || !_transport.IsConnected)
            {
                MessageBox.Show("请先连接真实串口后再发送硬件测试指令。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string err;
            if (!action(out err))
            {
                _txtHwFeedback.Text = "发送失败：" + err;
            }
        }

        private void RefreshPortList()
        {
            string prev = _cbPort.Text;
            _cbPort.Items.Clear();
            string[] ports = PortTransport.ListSystemPorts();
            for (int i = 0; i < ports.Length; i++)
            {
                _cbPort.Items.Add(ports[i]);
            }
            if (!string.IsNullOrEmpty(prev))
            {
                _cbPort.Text = prev;
            }
            else if (_cbPort.Items.Count > 0)
            {
                _cbPort.SelectedIndex = 0;
            }
        }

        private int SelectedBaudRate()
        {
            int baud;
            if (int.TryParse(_cbBaud.Text.Trim(), out baud) && baud > 0)
            {
                return baud;
            }
            return 57600;
        }

        private void OnConnectClick(object sender, EventArgs e)
        {
            if (_transport == null) return;
            string port = _cbPort.Text.Trim();
            int baud = SelectedBaudRate();
            string err;
            if (!_transport.Connect(port, baud, out err))
            {
                MessageBox.Show(err, "串口打开失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DoorStorage.SaveSerialSetting(port, baud);
        }

        private void OnDisconnectClick(object sender, EventArgs e)
        {
            if (_transport != null)
            {
                _transport.Disconnect();
            }
        }

        private void OnSaveComClick(object sender, EventArgs e)
        {
            string port = _cbPort.Text.Trim();
            int baud = SelectedBaudRate();
            if (DoorStorage.SaveSerialSetting(port, baud))
            {
                MessageBox.Show("默认串口配置已写入 GlobalCom.json。", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ApplyOptionToControls(DoorRuntimeOption opt)
        {
            if (opt == null) opt = new DoorRuntimeOption();
            _nudAngle.Value = ClampDecimal(opt.MotorAngle, _nudAngle.Minimum, _nudAngle.Maximum);
            _nudCloseSec.Value = ClampDecimal(opt.AutoCloseSec, _nudCloseSec.Minimum, _nudCloseSec.Maximum);
            _nudPollMs.Value = ClampDecimal(opt.PollIntervalMs, _nudPollMs.Minimum, _nudPollMs.Maximum);
            _nudAlarmSec.Value = ClampDecimal(opt.AlarmDurationSec, _nudAlarmSec.Minimum, _nudAlarmSec.Maximum);
            _nudRepeatSec.Value = ClampDecimal(opt.RepeatGuardSec, _nudRepeatSec.Minimum, _nudRepeatSec.Maximum);
            _chkTakeAway.Checked = opt.RequireTakeAwayCard;
            _chkAutoClose.Checked = opt.AutoCloseDoor;
            _chkLinkBuzzer.Checked = opt.LinkOnboardBuzzer;
        }

        private static decimal ClampDecimal(int value, decimal min, decimal max)
        {
            decimal d = value;
            if (d < min) return min;
            if (d > max) return max;
            return d;
        }

        private void OnSaveOptClick(object sender, EventArgs e)
        {
            DoorRuntimeOption opt = new DoorRuntimeOption
            {
                MotorAngle = (int)_nudAngle.Value,
                AutoCloseSec = (int)_nudCloseSec.Value,
                PollIntervalMs = (int)_nudPollMs.Value,
                AlarmDurationSec = (int)_nudAlarmSec.Value,
                RepeatGuardSec = (int)_nudRepeatSec.Value,
                RequireTakeAwayCard = _chkTakeAway.Checked,
                AutoCloseDoor = _chkAutoClose.Checked,
                LinkOnboardBuzzer = _chkLinkBuzzer.Checked
            };

            if (DoorStorage.SaveOptions(opt))
            {
                if (OptionsUpdated != null) OptionsUpdated(this, EventArgs.Empty);
                MessageBox.Show("运行参数已保存。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OnResetOptClick(object sender, EventArgs e)
        {
            DoorRuntimeOption def = new DoorRuntimeOption();
            ApplyOptionToControls(def);
            DoorStorage.SaveOptions(def);
            if (OptionsUpdated != null) OptionsUpdated(this, EventArgs.Empty);
        }
    }
}
