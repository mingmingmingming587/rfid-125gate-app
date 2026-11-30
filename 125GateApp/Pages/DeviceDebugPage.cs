using _125GateApp.Models;
using _125GateApp.Services;
using _125GateApp.UI;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Pages
{
    public class DeviceDebugPage : UserControl
    {
        private readonly GateProtocolService _protocol;
        private readonly AppSettings _settings;

        private ComboBox cbPorts;
        private ComboBox cbBaud;
        private Label lblSerialState;
        private DataGridView dgvHardware;

        public event EventHandler ConnectionChanged;
        public event StatusTextEventHandler StatusMessage;

        public DeviceDebugPage(GateProtocolService protocol, AppSettings settings)
        {
            _protocol = protocol;
            _settings = settings;
            InitializeLayout();
            LoadCurrentSettingsToUI();
        }

        private void InitializeLayout()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(10);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.Controls.Add(root);

            GroupBox serialGroup = CreateSerialGroup();
            serialGroup.Dock = DockStyle.Top;
            serialGroup.Margin = new Padding(0, 0, 0, 8);
            root.Controls.Add(serialGroup, 0, 0);

            TableLayoutPanel infoSplit = new TableLayoutPanel();
            infoSplit.Dock = DockStyle.Fill;
            infoSplit.ColumnCount = 2;
            infoSplit.RowCount = 1;
            infoSplit.Margin = new Padding(0);
            infoSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            infoSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            root.Controls.Add(infoSplit, 0, 1);

            GroupBox hwGroup = CreateHardwareListGroup();
            hwGroup.Dock = DockStyle.Fill;
            hwGroup.Margin = new Padding(0, 0, 8, 0);
            infoSplit.Controls.Add(hwGroup, 0, 0);

            GroupBox cfgGroup = CreateDefaultParamsGroup();
            cfgGroup.Dock = DockStyle.Fill;
            cfgGroup.Margin = new Padding(0);
            infoSplit.Controls.Add(cfgGroup, 1, 0);
        }

        private GroupBox CreateSerialGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "串口连接";
            gb.AutoSize = true;
            gb.Padding = new Padding(12, 8, 12, 10);

            TableLayoutPanel tbl = new TableLayoutPanel();
            tbl.Dock = DockStyle.Top;
            tbl.AutoSize = true;
            tbl.ColumnCount = 2;
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            AddRowLabel(tbl, 0, "串口/波特：");
            FlowLayoutPanel portRow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 1, 0, 2) };
            cbPorts = new ComboBox { Width = 100, DropDownStyle = ComboBoxStyle.DropDown };
            Button btnScan = new Button { Text = "刷新", AutoSize = true, UseVisualStyleBackColor = true };
            btnScan.Click += delegate { RefreshPortsList(); };
            cbBaud = new ComboBox { Width = 92, DropDownStyle = ComboBoxStyle.DropDownList };
            cbBaud.Items.AddRange(new object[] { "9600", "19200", "38400", "57600", "115200" });
            portRow.Controls.Add(cbPorts);
            portRow.Controls.Add(btnScan);
            portRow.Controls.Add(cbBaud);
            tbl.Controls.Add(portRow, 1, 0);

            AddRowLabel(tbl, 1, "连接操作：");
            FlowLayoutPanel connRow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 2, 0, 2) };
            Button btnOpen = new Button { Text = "连接串口", AutoSize = true, UseVisualStyleBackColor = true };
            btnOpen.Click += BtnOpen_Click;
            Button btnClose = new Button { Text = "断开", AutoSize = true, UseVisualStyleBackColor = true };
            btnClose.Click += delegate
            {
                _protocol.ClosePort();
                UpdateConnectionLabel();
                if (ConnectionChanged != null) ConnectionChanged(this, EventArgs.Empty);
            };
            Button btnSaveCom = new Button { Text = "保存串口配置", AutoSize = true, UseVisualStyleBackColor = true };
            btnSaveCom.Click += BtnSaveCom_Click;
            connRow.Controls.Add(btnOpen);
            connRow.Controls.Add(btnClose);
            connRow.Controls.Add(btnSaveCom);
            tbl.Controls.Add(connRow, 1, 1);

            AddRowLabel(tbl, 2, "当前状态：");
            lblSerialState = new Label { Text = "未初始化", AutoSize = true, Margin = new Padding(2, 6, 2, 2) };
            tbl.Controls.Add(lblSerialState, 1, 2);

            gb.Controls.Add(tbl);
            return gb;
        }

        private GroupBox CreateHardwareListGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "RS485 硬件模块与通信说明";
            gb.Padding = new Padding(10, 8, 10, 10);

            dgvHardware = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(dgvHardware);
            dgvHardware.AllowUserToResizeRows = false;
            dgvHardware.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvHardware.RowTemplate.Height = 28;
            dgvHardware.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
            dgvHardware.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            DataGridViewTextBoxColumn colMod = new DataGridViewTextBoxColumn { Name = "module", HeaderText = "设备模块", FillWeight = 23F };
            DataGridViewTextBoxColumn colAddr = new DataGridViewTextBoxColumn { Name = "addr", HeaderText = "地址 / 参数", FillWeight = 22F };
            DataGridViewTextBoxColumn colDesc = new DataGridViewTextBoxColumn { Name = "desc", HeaderText = "功能说明", FillWeight = 55F };
            dgvHardware.Columns.AddRange(new DataGridViewColumn[] { colMod, colAddr, colDesc });

            dgvHardware.Rows.Add("125K 低频阅读器", "00 00 03 01", "EM4100/T5557 单次寻卡与板载蜂鸣器控制");
            dgvHardware.Rows.Add("门禁道闸执行器", "00 00 02 0B", "舵机 / 步进电机开闸放行与延时复位");
            dgvHardware.Rows.Add("声光报警器", "00 00 02 05", "异常刷卡拦截报警（0x01 开启 / 0x02 关闭）");
            dgvHardware.Rows.Add("RS485 串口总线", "57600 bps (8-N-1)", "发送队列 80 ms 帧间隔防半双工总线冲突");

            gb.Controls.Add(dgvHardware);
            return gb;
        }

        private GroupBox CreateDefaultParamsGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "当前默认门禁参数（settings.json）";
            gb.Padding = new Padding(12, 8, 12, 10);

            Panel scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            TableLayoutPanel tbl = new TableLayoutPanel();
            tbl.Dock = DockStyle.Top;
            tbl.AutoSize = true;
            tbl.ColumnCount = 2;
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            string actuatorText = _settings.UseServoGate
                ? string.Format("舵机 020B（开 {0} / 关 {1}）", _settings.ServoOpenValue, _settings.ServoCloseValue)
                : string.Format("步进电机 020B（开闸 {0}°）", _settings.OpenAngle);

            string autoCloseText = _settings.AutoCloseEnabled
                ? string.Format("开启（{0} 秒后自动关闸复位）", _settings.AutoCloseSeconds)
                : "已关闭（手动关闸）";

            string pollText = string.Format("间隔 {0} ms，去抖 {1} 秒，{2}",
                _settings.PollIntervalMs,
                _settings.DebounceSeconds,
                _settings.RequireCardRemovalToReswipe ? "移卡后再刷" : "允许连续刷卡");

            string alarmDevices = (_settings.EnableAcoustoAlarm && _settings.EnableOnboardBuzzer)
                ? "声光 0205 + 板载蜂鸣 0301"
                : (_settings.EnableAcoustoAlarm ? "仅声光报警 0205" : (_settings.EnableOnboardBuzzer ? "仅板载蜂鸣 0301" : "已关闭"));
            string alarmText = _settings.AlarmAutoStopSeconds > 0
                ? string.Format("{0}（{1} 秒自动停警）", alarmDevices, _settings.AlarmAutoStopSeconds)
                : string.Format("{0}（手动停警）", alarmDevices);

            AddInfoRow(tbl, 0, "当前门区：", _settings.CurrentGateZone, false);
            AddInfoRow(tbl, 1, "道闸执行器：", actuatorText, false);
            AddInfoRow(tbl, 2, "自动关门：", autoCloseText, false);
            AddInfoRow(tbl, 3, "轮询防连刷：", pollText, false);
            AddInfoRow(tbl, 4, "异常报警：", alarmText, false);
            AddInfoRow(tbl, 5, "本地数据：", @"plugin\125GateApp\（db.json / logs.json / settings.json）", true);
            AddInfoRow(tbl, 6, "使用提示：", "连接实验箱串口后，可在【卡片注册】录入卡片并到【门禁验证】刷卡联动。", false);

            scroll.Controls.Add(tbl);
            gb.Controls.Add(scroll);
            return gb;
        }

        private static void AddRowLabel(TableLayoutPanel tbl, int row, string text)
        {
            Label lbl = new Label { Text = text, AutoSize = true, Margin = new Padding(0, 6, 4, 2) };
            tbl.Controls.Add(lbl, 0, row);
        }

        private static void AddInfoRow(TableLayoutPanel tbl, int row, string caption, string value, bool mono)
        {
            Label cap = new Label { Text = caption, AutoSize = true, Margin = new Padding(0, 6, 4, 4) };
            Label val = new Label
            {
                Text = value,
                AutoSize = true,
                Font = mono ? UiHelper.MonoFont : new Font("Microsoft YaHei UI", 9F),
                ForeColor = SystemColors.ControlText,
                Margin = new Padding(2, 6, 4, 4)
            };
            tbl.Controls.Add(cap, 0, row);
            tbl.Controls.Add(val, 1, row);
        }

        public void LoadCurrentSettingsToUI()
        {
            RefreshPortsList();
            ComConfig comCfg = JsonFormat.LoadComConfig();
            cbPorts.Text = comCfg.COM;
            cbBaud.Text = comCfg.BAUD.ToString();
            if (cbBaud.SelectedIndex < 0) cbBaud.SelectedIndex = 3; // 57600
            UpdateConnectionLabel();
        }

        private void RefreshPortsList()
        {
            string prev = cbPorts.Text;
            cbPorts.Items.Clear();
            string[] ports = GateProtocolService.GetAvailablePorts();
            for (int i = 0; i < ports.Length; i++)
            {
                cbPorts.Items.Add(ports[i]);
            }
            if (!string.IsNullOrEmpty(prev))
            {
                cbPorts.Text = prev;
            }
            else if (cbPorts.Items.Count > 0)
            {
                cbPorts.SelectedIndex = 0;
            }
            else
            {
                cbPorts.Text = "COM3";
            }
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            string port = cbPorts.Text.Trim();
            int baud = 57600;
            int.TryParse(cbBaud.Text, out baud);

            string err;
            if (_protocol.OpenPort(port, baud, out err))
            {
                lblSerialState.Text = string.Format("已连接 {0} ({1} bps)", port, baud);
                lblSerialState.ForeColor = Color.DarkGreen;
            }
            else
            {
                lblSerialState.Text = err;
                lblSerialState.ForeColor = Color.DarkRed;
                MessageBox.Show(err, "串口打开失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (ConnectionChanged != null)
            {
                ConnectionChanged(this, EventArgs.Empty);
            }
        }

        private void BtnSaveCom_Click(object sender, EventArgs e)
        {
            string port = cbPorts.Text.Trim();
            int baud = 57600;
            int.TryParse(cbBaud.Text, out baud);
            if (JsonFormat.SaveComConfig(port, baud))
            {
                lblSerialState.Text = string.Format("已保存 {0}/{1} 到 GlobalCom.json", port, baud);
                lblSerialState.ForeColor = Color.DarkBlue;
                if (StatusMessage != null) StatusMessage(this, lblSerialState.Text);
            }
        }

        private void UpdateConnectionLabel()
        {
            if (_protocol.IsPortOpen)
            {
                lblSerialState.Text = string.Format("串口已连接：{0} ({1} bps)", _protocol.CurrentPortName, _protocol.CurrentBaudRate);
                lblSerialState.ForeColor = Color.DarkGreen;
            }
            else
            {
                lblSerialState.Text = "串口未连接（请选择正确串口并点击【连接串口】）";
                lblSerialState.ForeColor = Color.DarkOrange;
            }
        }
    }
}
