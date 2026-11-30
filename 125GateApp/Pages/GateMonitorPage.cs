using _125GateApp.Models;
using _125GateApp.Services;
using _125GateApp.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Pages
{
    public class GateMonitorPage : UserControl
    {
        private readonly GateProtocolService _protocol;
        private readonly AppSettings _settings;

        private Timer _pollTimer;
        private Timer _autoCloseTimer;
        private Timer _alarmAutoStopTimer;

        private bool _isDoorOpen = false;
        private bool _isAlarming = false;
        private int _autoCloseRemaining = 0;
        private int _alarmRemaining = 0;
        private string _lastDebouncedCard = string.Empty;
        private string _lastPresentCard = string.Empty;
        private string _lastDeniedCard = string.Empty;
        private DateTime _lastSwipeTime = DateTime.MinValue;
        private string _pendingSwipeSource = "硬件读卡";
        private bool _awaitingPollResponse = false;

        private Button btnSingleSwipe;
        private CheckBox chkAutoPoll;
        private Label lblAngleTitle;
        private ComboBox cbOpenAngle;
        private CheckBox chkAutoClose;
        private Button btnManualOpen;
        private Button btnManualClose;
        private Button btnStopAlarm;

        private ComboBox cbSimCards;
        private TextBox tbSimCustomCard;
        private Button btnSimSwipe;

        private Label lblGateBanner;
        private Label lblCountdown;
        private Label lblValCard;
        private Label lblValStatus;
        private Label lblValName;
        private Label lblValStuId;
        private Label lblValSexRole;
        private Label lblValDept;
        private Label lblValZone;
        private Label lblValTime;

        private DataGridView dgvRecentLogs;

        public event EventHandler LogsUpdated;
        public event EventHandler RequestEnableSimulation;
        public event StatusTextEventHandler StatusMessage;

        public GateMonitorPage(GateProtocolService protocol, AppSettings settings)
        {
            _protocol = protocol;
            _settings = settings;
            InitializeTimers();
            InitializeLayout();
            RefreshSimulationDropdown();
            RefreshRecentLogs();
            UpdateCountdownLabel();
        }

        private void InitializeTimers()
        {
            _pollTimer = new Timer();
            _pollTimer.Interval = Math.Max(300, _settings.PollIntervalMs);
            _pollTimer.Tick += PollTimer_Tick;

            _autoCloseTimer = new Timer();
            _autoCloseTimer.Interval = 1000;
            _autoCloseTimer.Tick += AutoCloseTimer_Tick;

            _alarmAutoStopTimer = new Timer();
            _alarmAutoStopTimer.Interval = 1000;
            _alarmAutoStopTimer.Tick += AlarmAutoStopTimer_Tick;
        }

        private void InitializeLayout()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(10);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.Controls.Add(root);

            // Row 0: 硬件控制栏
            FlowLayoutPanel ctrlBar = CreateControlBar();
            ctrlBar.Dock = DockStyle.Top;
            ctrlBar.Margin = new Padding(0, 0, 0, 4);
            root.Controls.Add(ctrlBar, 0, 0);

            // Row 1: 无硬件仿真刷卡栏
            FlowLayoutPanel simBar = CreateSimulationBar();
            simBar.Dock = DockStyle.Top;
            simBar.Margin = new Padding(0, 0, 0, 8);
            root.Controls.Add(simBar, 0, 1);

            // Row 2: 左右分栏
            TableLayoutPanel split = new TableLayoutPanel();
            split.Dock = DockStyle.Fill;
            split.ColumnCount = 2;
            split.RowCount = 1;
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            root.Controls.Add(split, 0, 2);

            GroupBox leftInfo = CreatePersonAndStatusGroup();
            leftInfo.Dock = DockStyle.Fill;
            leftInfo.Margin = new Padding(0, 0, 8, 0);
            split.Controls.Add(leftInfo, 0, 0);

            GroupBox rightLogs = CreateRecentLogsGroup();
            rightLogs.Dock = DockStyle.Fill;
            split.Controls.Add(rightLogs, 1, 0);
        }

        private FlowLayoutPanel CreateControlBar()
        {
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.AutoSize = true;
            flow.WrapContents = true;

            btnSingleSwipe = new Button { Text = "获取卡号 / 刷卡", AutoSize = true, UseVisualStyleBackColor = true };
            btnSingleSwipe.Click += delegate { TriggerCardScan("硬件读卡"); };

            chkAutoPoll = new CheckBox { Text = "自动轮询", AutoSize = true, Margin = new Padding(8, 5, 6, 0) };
            chkAutoPoll.CheckedChanged += ChkAutoPoll_CheckedChanged;

            lblAngleTitle = new Label
            {
                Text = _settings.UseServoGate ? "舵机角度:" : "开闸角度:",
                AutoSize = true,
                Margin = new Padding(6, 6, 2, 0)
            };

            cbOpenAngle = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 64, Margin = new Padding(0, 2, 6, 0) };
            RefreshAngleComboItems();

            chkAutoClose = new CheckBox
            {
                Text = "延时自动关门",
                AutoSize = true,
                Checked = _settings.AutoCloseEnabled,
                Margin = new Padding(4, 5, 8, 0)
            };
            chkAutoClose.CheckedChanged += delegate { _settings.AutoCloseEnabled = chkAutoClose.Checked; };

            btnManualOpen = new Button { Text = "手动开闸", AutoSize = true, UseVisualStyleBackColor = true };
            btnManualOpen.Click += BtnManualOpen_Click;

            btnManualClose = new Button { Text = "手动关闸", AutoSize = true, UseVisualStyleBackColor = true };
            btnManualClose.Click += BtnManualClose_Click;

            btnStopAlarm = new Button { Text = "停止报警", AutoSize = true, UseVisualStyleBackColor = true };
            btnStopAlarm.Click += BtnStopAlarm_Click;

            flow.Controls.AddRange(new Control[]
            {
                btnSingleSwipe, chkAutoPoll, lblAngleTitle, cbOpenAngle,
                chkAutoClose, btnManualOpen, btnManualClose, btnStopAlarm
            });
            return flow;
        }

        private FlowLayoutPanel CreateSimulationBar()
        {
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.AutoSize = true;
            flow.WrapContents = true;

            Label lblSimTitle = new Label { Text = "仿真刷卡：", AutoSize = true, Margin = new Padding(0, 6, 4, 0) };

            cbSimCards = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280, Margin = new Padding(0, 2, 6, 0) };
            cbSimCards.SelectedIndexChanged += delegate
            {
                if (cbSimCards.SelectedIndex >= 0)
                {
                    string item = cbSimCards.Text;
                    if (item.StartsWith("["))
                    {
                        tbSimCustomCard.Enabled = false;
                    }
                    else
                    {
                        tbSimCustomCard.Enabled = true;
                        int dashIdx = item.IndexOf(' ');
                        tbSimCustomCard.Text = dashIdx > 0 ? item.Substring(0, dashIdx) : item;
                    }
                }
            };

            Label lblCustom = new Label { Text = "卡号:", AutoSize = true, Margin = new Padding(4, 6, 2, 0) };
            tbSimCustomCard = new TextBox { Font = UiHelper.MonoFont, Width = 116, Margin = new Padding(0, 2, 6, 0), Text = "0006849456" };

            btnSimSwipe = new Button { Text = "执行模拟刷卡", AutoSize = true, UseVisualStyleBackColor = true };
            btnSimSwipe.Click += BtnSimSwipe_Click;

            flow.Controls.AddRange(new Control[] { lblSimTitle, cbSimCards, lblCustom, tbSimCustomCard, btnSimSwipe });
            return flow;
        }

        private GroupBox CreatePersonAndStatusGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "门禁验证与个人信息";
            gb.Padding = new Padding(12, 8, 12, 8);

            Panel scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            TableLayoutPanel tbl = new TableLayoutPanel();
            tbl.Dock = DockStyle.Top;
            tbl.AutoSize = true;
            tbl.ColumnCount = 2;
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            lblGateBanner = AddInfoRow(tbl, 0, "判定结果：", "待机中，请刷门禁卡", true);
            lblCountdown = AddInfoRow(tbl, 1, "闸机状态：", "闸机已关闭（待机中）", false);
            lblValCard = AddInfoRow(tbl, 2, "卡号信息：", "...", false);
            lblValCard.Font = UiHelper.MonoFont;
            lblValStatus = AddInfoRow(tbl, 3, "卡状态：", "...", true);
            lblValName = AddInfoRow(tbl, 4, "姓名：", "...", false);
            lblValStuId = AddInfoRow(tbl, 5, "学号/工号：", "...", false);
            lblValSexRole = AddInfoRow(tbl, 6, "性别/身份：", "...", false);
            lblValDept = AddInfoRow(tbl, 7, "院系/单位：", "...", false);
            lblValZone = AddInfoRow(tbl, 8, "授权门区：", "...", false);
            lblValTime = AddInfoRow(tbl, 9, "刷卡时间：", "...", false);

            scroll.Controls.Add(tbl);
            gb.Controls.Add(scroll);
            return gb;
        }

        private static Label AddInfoRow(TableLayoutPanel tbl, int row, string caption, string initial, bool bold)
        {
            Label cap = new Label { Text = caption, AutoSize = true, Margin = new Padding(0, 6, 4, 4) };
            Label val = new Label
            {
                Text = initial,
                AutoSize = true,
                Font = bold ? UiHelper.BoldFont : Control.DefaultFont,
                Margin = new Padding(2, 6, 4, 4)
            };
            if (!bold) val.Font = new Font("Microsoft YaHei UI", 9F);
            tbl.Controls.Add(cap, 0, row);
            tbl.Controls.Add(val, 1, row);
            return val;
        }

        private GroupBox CreateRecentLogsGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "最近通行记录（最近 15 条）";
            gb.Padding = new Padding(8);

            dgvRecentLogs = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(dgvRecentLogs);
            dgvRecentLogs.Columns.Add("time", "时间");
            dgvRecentLogs.Columns.Add("card", "卡号");
            dgvRecentLogs.Columns.Add("name", "姓名");
            dgvRecentLogs.Columns.Add("event", "事件类型");
            dgvRecentLogs.Columns.Add("result", "结果");

            gb.Controls.Add(dgvRecentLogs);
            return gb;
        }

        public void SyncSettings()
        {
            _pollTimer.Interval = Math.Max(300, _settings.PollIntervalMs);
            lblAngleTitle.Text = _settings.UseServoGate ? "舵机角度:" : "开闸角度:";
            RefreshAngleComboItems();
            chkAutoClose.Checked = _settings.AutoCloseEnabled;
            UpdateCountdownLabel();
        }

        private void RefreshAngleComboItems()
        {
            cbOpenAngle.Items.Clear();
            cbOpenAngle.Items.AddRange(new object[] { "90", "120", "180" });
            int configuredVal = _settings.UseServoGate ? _settings.ServoOpenValue : _settings.OpenAngle;
            string configuredStr = configuredVal.ToString();
            if (!cbOpenAngle.Items.Contains(configuredStr))
            {
                cbOpenAngle.Items.Insert(0, configuredStr);
            }
            cbOpenAngle.Text = configuredStr;
            if (cbOpenAngle.SelectedIndex < 0 && cbOpenAngle.Items.Count > 0)
            {
                cbOpenAngle.SelectedIndex = 0;
            }
        }

        public void RefreshSimulationDropdown()
        {
            string prev = cbSimCards.Text;
            cbSimCards.Items.Clear();
            List<CampusCardRecord> cards = JsonFormat.LoadCards();
            for (int i = 0; i < cards.Count; i++)
            {
                CampusCardRecord c = cards[i];
                cbSimCards.Items.Add(string.Format("{0} - {1} [{2}/{3}]", c.cardnum, c.name, c.role, c.status));
            }
            cbSimCards.Items.Add("0099887766 - [未注册陌生卡]");
            cbSimCards.Items.Add("[模拟无卡 0xFF]");

            if (!string.IsNullOrEmpty(prev))
            {
                int idx = cbSimCards.Items.IndexOf(prev);
                if (idx >= 0) { cbSimCards.SelectedIndex = idx; return; }
            }
            if (cbSimCards.Items.Count > 0)
            {
                cbSimCards.SelectedIndex = 0;
            }
        }

        public void RefreshRecentLogs()
        {
            List<AccessLogEntry> logs = JsonFormat.LoadLogs();
            dgvRecentLogs.Rows.Clear();
            int count = Math.Min(logs.Count, 15);
            for (int i = 0; i < count; i++)
            {
                AccessLogEntry log = logs[i];
                string shortTime = log.timestamp.Length >= 19 ? log.timestamp.Substring(11, 8) : log.timestamp;
                int idx = dgvRecentLogs.Rows.Add(shortTime, log.cardnum, log.name, log.eventType, log.result);
                DataGridViewRow row = dgvRecentLogs.Rows[idx];
                if (log.result == "允许通行")
                {
                    row.DefaultCellStyle.ForeColor = Color.DarkGreen;
                }
                else if (log.result == "拒绝并报警")
                {
                    row.DefaultCellStyle.ForeColor = Color.DarkRed;
                }
            }
        }

        private void ChkAutoPoll_CheckedChanged(object sender, EventArgs e)
        {
            _lastPresentCard = string.Empty;
            _lastDebouncedCard = string.Empty;
            _lastDeniedCard = string.Empty;

            if (chkAutoPoll.Checked)
            {
                if (!_protocol.IsSimulationMode && !_protocol.IsPortOpen)
                {
                    chkAutoPoll.Checked = false;
                    MessageBox.Show("当前未连接串口，请先打开串口或启用【无硬件仿真模式】后再开启自动轮询。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                _pollTimer.Interval = Math.Max(300, _settings.PollIntervalMs);
                _pollTimer.Start();
                RaiseStatus("已开启门禁自动轮询感应");
            }
            else
            {
                _pollTimer.Stop();
                _awaitingPollResponse = false;
                RaiseStatus("已停止自动轮询");
            }
        }

        public void StopPollingIfRunning()
        {
            if (chkAutoPoll.Checked)
            {
                chkAutoPoll.Checked = false;
            }
            _pollTimer.Stop();
            _autoCloseTimer.Stop();
            _alarmAutoStopTimer.Stop();
            if (_isAlarming)
            {
                StopAlarmVisualAndDevice(true);
            }
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            if (_awaitingPollResponse) return;
            _awaitingPollResponse = true;
            TriggerCardScan("硬件读卡");
        }

        private void TriggerCardScan(string sourceLabel)
        {
            _pendingSwipeSource = _protocol.IsSimulationMode ? "仿真读卡" : sourceLabel;
            string err;
            if (!_protocol.RequestSingleCard(CardReadSource.GateMonitorTab, out err))
            {
                _awaitingPollResponse = false;
                if (chkAutoPoll.Checked)
                {
                    chkAutoPoll.Checked = false;
                }
                SetBanner(err, Color.DarkRed);
            }
        }

        private void BtnSimSwipe_Click(object sender, EventArgs e)
        {
            if (!_protocol.IsSimulationMode)
            {
                DialogResult res = MessageBox.Show(
                    "当前处于真实串口模式，是否一键切换到【无硬件仿真模式】并立即模拟刷卡？",
                    "切换到仿真模式",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (res != DialogResult.Yes) return;
                if (RequestEnableSimulation != null)
                {
                    RequestEnableSimulation(this, EventArgs.Empty);
                }
            }

            if (cbSimCards.Text == "[模拟无卡 0xFF]")
            {
                _protocol.SimulateNoCard = true;
                _protocol.SimulatedCardNumber = string.Empty;
            }
            else
            {
                string custom = tbSimCustomCard.Text.Trim();
                if (!GateProtocolService.IsValidCardNumber(custom))
                {
                    MessageBox.Show("请输入 6~12 位数字卡号进行模拟刷卡。", "卡号格式错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _protocol.SimulateNoCard = false;
                _protocol.SimulatedCardNumber = custom;
            }

            TriggerCardScan("仿真读卡");
        }

        public void HandleCardRead(CardReadEventArgs e)
        {
            _awaitingPollResponse = false;
            if (e == null) return;

            if (!e.CardFound)
            {
                _lastPresentCard = string.Empty;
                _lastDebouncedCard = string.Empty;
                _lastDeniedCard = string.Empty;

                if (!chkAutoPoll.Checked)
                {
                    SetBanner("未检测到低频卡（下位机返回 0xFF），请贴近读卡器重试", Color.DarkOrange);
                    lblValCard.Text = "未检测到卡";
                    lblValTime.Text = DateTime.Now.ToString("HH:mm:ss");
                }
                return;
            }

            if (chkAutoPoll.Checked)
            {
                if (_settings.RequireCardRemovalToReswipe &&
                    string.Equals(e.CardNumber, _lastPresentCard, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                if (string.Equals(e.CardNumber, _lastDeniedCard, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                if (string.Equals(e.CardNumber, _lastDebouncedCard, StringComparison.OrdinalIgnoreCase) &&
                    (DateTime.Now - _lastSwipeTime).TotalSeconds < Math.Max(1, _settings.DebounceSeconds))
                {
                    return;
                }
            }

            _lastPresentCard = e.CardNumber;
            _lastDebouncedCard = e.CardNumber;
            _lastSwipeTime = DateTime.Now;

            ProcessAccessCheck(e.CardNumber, e.IsSimulated ? "仿真读卡" : _pendingSwipeSource);
        }

        private void ProcessAccessCheck(string cardNumber, string sourceText)
        {
            AccessDecision decision = AccessEvaluator.Evaluate(cardNumber, _settings.CurrentGateZone);
            string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            lblValCard.Text = cardNumber;
            lblValTime.Text = DateTime.Now.ToString("HH:mm:ss");

            if (decision.MatchedCard != null)
            {
                CampusCardRecord m = decision.MatchedCard;
                lblValName.Text = m.name;
                lblValStuId.Text = m.stuid;
                lblValSexRole.Text = m.sex + " / " + m.role;
                lblValDept.Text = m.department;
                lblValZone.Text = m.gateZone;
                lblValStatus.Text = m.status;
                lblValStatus.ForeColor = m.status == CardStatuses.Normal ? Color.DarkGreen : Color.DarkRed;
            }
            else
            {
                lblValName.Text = "未登记人员";
                lblValStuId.Text = "--";
                lblValSexRole.Text = "--";
                lblValDept.Text = "--";
                lblValZone.Text = "--";
                lblValStatus.Text = "未注册";
                lblValStatus.ForeColor = Color.DarkRed;
            }

            if (decision.Granted)
            {
                _lastDeniedCard = string.Empty;
                StopAlarmVisualAndDevice(_isAlarming);
                SetBanner(decision.Reason, Color.DarkGreen);

                string err;
                if (ExecuteGateAction(true, out err))
                {
                    SetDoorOpenState(true);
                }
                else
                {
                    SetBanner("验证通过，但开闸指令失败：" + err, Color.DarkOrange);
                }
            }
            else
            {
                _lastDeniedCard = cardNumber;
                SetDoorOpenState(false);
                StartAlarmWithAutoStop(decision.Reason);
            }

            AccessLogEntry log = new AccessLogEntry
            {
                timestamp = nowStr,
                cardnum = cardNumber,
                name = decision.MatchedCard != null ? decision.MatchedCard.name : "未知访客",
                stuid = decision.MatchedCard != null ? decision.MatchedCard.stuid : "-",
                role = decision.MatchedCard != null ? decision.MatchedCard.role : "未注册",
                department = decision.MatchedCard != null ? decision.MatchedCard.department : "-",
                eventType = decision.EventType,
                result = decision.ResultText,
                source = sourceText,
                detail = decision.Reason
            };
            JsonFormat.AppendLog(log);
            RefreshRecentLogs();
            if (LogsUpdated != null) LogsUpdated(this, EventArgs.Empty);
            RaiseStatus(decision.Reason);
        }

        public void HandleMotorAck(MotorResultEventArgs e)
        {
            if (e == null) return;
            if (!e.Success)
            {
                SetBanner("硬件异常：" + e.Message, Color.DarkRed);
            }
            RaiseStatus(e.Message);
        }

        public void HandleAlarmAck(AlarmResultEventArgs e)
        {
            if (e == null) return;
            RaiseStatus(e.Message);
        }

        private void BtnManualOpen_Click(object sender, EventArgs e)
        {
            StopAlarmVisualAndDevice(_isAlarming);
            string err;
            if (ExecuteGateAction(true, out err))
            {
                SetDoorOpenState(true);
                SetBanner("管理员手动开闸放行", Color.DarkBlue);
                RecordControlLog("手动开闸", "管理员从监控台手动开启门禁闸机");
            }
            else
            {
                MessageBox.Show(err, "开闸失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnManualClose_Click(object sender, EventArgs e)
        {
            _autoCloseTimer.Stop();
            _autoCloseRemaining = 0;
            string err;
            if (ExecuteGateAction(false, out err))
            {
                SetDoorOpenState(false);
                SetBanner("已发送手动关闸复位指令", SystemColors.ControlText);
                RecordControlLog("手动关闸", "管理员手动关闸复位");
            }
            else
            {
                MessageBox.Show(err, "关闸失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void StartAlarmWithAutoStop(string reason)
        {
            _alarmAutoStopTimer.Stop();
            _isAlarming = true;
            SetBanner("拦截报警：" + reason, Color.DarkRed);
            TriggerHardwareAlarms(true);

            if (_settings.AlarmAutoStopSeconds > 0)
            {
                _alarmRemaining = _settings.AlarmAutoStopSeconds;
                _alarmAutoStopTimer.Start();
            }
            else
            {
                _alarmRemaining = 0;
            }
            UpdateCountdownLabel();
        }

        private void AlarmAutoStopTimer_Tick(object sender, EventArgs e)
        {
            _alarmRemaining--;
            if (_alarmRemaining <= 0)
            {
                _alarmAutoStopTimer.Stop();
                StopAlarmVisualAndDevice(true);
                SetBanner("报警提示已自动停止，门禁恢复待机", SystemColors.ControlText);
            }
            else
            {
                UpdateCountdownLabel();
            }
        }

        private void BtnStopAlarm_Click(object sender, EventArgs e)
        {
            StopAlarmVisualAndDevice(true);
            SetBanner("已解除报警状态，恢复待机", SystemColors.ControlText);
        }

        private void StopAlarmVisualAndDevice(bool sendOffCommand)
        {
            _alarmAutoStopTimer.Stop();
            _alarmRemaining = 0;
            _isAlarming = false;
            if (sendOffCommand)
            {
                TriggerHardwareAlarms(false);
            }
            UpdateCountdownLabel();
        }

        private void TriggerHardwareAlarms(bool turnOn)
        {
            string err;
            if (_settings.EnableAcoustoAlarm)
            {
                _protocol.ControlAcoustoAlarm(turnOn, out err);
            }
            if (_settings.EnableOnboardBuzzer)
            {
                _protocol.ControlOnboardBuzzer(turnOn, out err);
            }
        }

        private void SetDoorOpenState(bool open)
        {
            _isDoorOpen = open;
            _autoCloseTimer.Stop();
            if (open && chkAutoClose.Checked)
            {
                _autoCloseRemaining = Math.Max(2, _settings.AutoCloseSeconds);
                _autoCloseTimer.Start();
            }
            else
            {
                _autoCloseRemaining = 0;
            }
            UpdateCountdownLabel();
        }

        private bool ExecuteGateAction(bool open, out string errorMsg)
        {
            if (_settings.UseServoGate)
            {
                int targetVal = open ? GetSelectedAngle() : _settings.ServoCloseValue;
                return _protocol.ControlServo(targetVal, open, out errorMsg);
            }
            return _protocol.ControlStepMotor(open ? (byte)0x01 : (byte)0x02, GetSelectedAngle(), out errorMsg);
        }

        private void AutoCloseTimer_Tick(object sender, EventArgs e)
        {
            _autoCloseRemaining--;
            if (_autoCloseRemaining <= 0)
            {
                _autoCloseTimer.Stop();
                string err;
                if (ExecuteGateAction(false, out err))
                {
                    _isDoorOpen = false;
                    SetBanner("延时结束，已自动关闸复位恢复待机", SystemColors.ControlText);
                    RecordControlLog("自动关闸", "开闸延时结束后自动关闸复位");
                }
                else
                {
                    _isDoorOpen = false;
                }
                UpdateCountdownLabel();
            }
            else
            {
                UpdateCountdownLabel();
            }
        }

        private void RecordControlLog(string eventType, string detail)
        {
            AccessLogEntry log = new AccessLogEntry
            {
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                cardnum = "SYSTEM",
                name = "值班管理员",
                stuid = "ADMIN",
                role = "管理员",
                department = _settings.CurrentGateZone,
                eventType = eventType,
                result = "设备动作",
                source = "手动控制",
                detail = detail
            };
            JsonFormat.AppendLog(log);
            RefreshRecentLogs();
            if (LogsUpdated != null) LogsUpdated(this, EventArgs.Empty);
        }

        private int GetSelectedAngle()
        {
            int angle;
            if (int.TryParse(cbOpenAngle.Text, out angle) && angle > 0)
            {
                return angle;
            }
            return 90;
        }

        private void UpdateCountdownLabel()
        {
            string doorText;
            Color color = SystemColors.ControlText;
            if (_isAlarming)
            {
                color = Color.DarkRed;
                doorText = _alarmRemaining > 0
                    ? string.Format("声光报警中（{0} 秒后自动停止）", _alarmRemaining)
                    : "声光报警中（请点击停止报警）";
            }
            else if (_isDoorOpen)
            {
                color = Color.DarkGreen;
                string actuatorName = _settings.UseServoGate ? "舵机" : "步进电机";
                doorText = _autoCloseRemaining > 0
                    ? string.Format("{0}已开闸（{1} 秒后自动关闸）", actuatorName, _autoCloseRemaining)
                    : string.Format("{0}已开闸（等待手动关闸）", actuatorName);
            }
            else
            {
                doorText = "闸机已关闭（待机监控中）";
            }
            lblCountdown.Text = string.Format("门区：{0} | {1}", _settings.CurrentGateZone, doorText);
            lblCountdown.ForeColor = color;
        }

        private void SetBanner(string text, Color fore)
        {
            lblGateBanner.Text = text;
            lblGateBanner.ForeColor = fore;
        }

        private void RaiseStatus(string msg)
        {
            if (StatusMessage != null) StatusMessage(this, msg);
        }
    }
}
