using _125GateApp.Data;
using _125GateApp.Hardware;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Tabs
{
    /// <summary>
    /// 页面3：门禁验证（真实读卡验证、自动轮询、防连刷锁定、步进电机开关门、声光报警联动）。
    /// </summary>
    public class TabGateVerify : UserControl
    {
        private PortTransport _transport;
        private DeviceFrameProtocol _protocol;
        private DoorRuntimeOption _options = new DoorRuntimeOption();

        private readonly Timer _pollTimer = new Timer();
        private readonly Timer _autoCloseTimer = new Timer();
        private readonly Timer _alarmStopTimer = new Timer();

        private bool _awaitingPoll = false;
        private bool _manualSingleVerify = false;
        private DateTime _lastPollSentUtc = DateTime.MinValue;
        private string _latchedCardNo = string.Empty;
        private string _lastHandledCard = string.Empty;
        private DateTime _lastHandledUtc = DateTime.MinValue;
        private int _closeCountdown = 0;
        private bool _alarmActive = false;

        private Button _btnSingleVerify;
        private CheckBox _chkAutoPoll;
        private RadioButton _rbEnter;
        private RadioButton _rbExit;
        private ComboBox _cbAngle;
        private CheckBox _chkAutoClose;
        private Button _btnManualOpen;
        private Button _btnManualClose;
        private Button _btnStopAlarm;

        private Label _lblBanner;
        private Label _lblActuatorDetail;
        private Label _lblCard;
        private Label _lblName;
        private Label _lblStuId;
        private Label _lblSexDept;
        private Label _lblCardState;
        private Label _lblCheckTime;
        private DataGridView _dgvRecent;

        public event EventHandler RecordsChanged;

        public TabGateVerify()
        {
            BuildLayout();
            _pollTimer.Tick += OnPollTimerTick;
            _autoCloseTimer.Interval = 1000;
            _autoCloseTimer.Tick += OnAutoCloseTick;
            _alarmStopTimer.Tick += OnAlarmStopTick;
        }

        public void BindServices(PortTransport transport, DeviceFrameProtocol protocol)
        {
            _transport = transport;
            _protocol = protocol;
            SyncOptions();
            RefreshRecentRecords();
        }

        public void SyncOptions()
        {
            _options = DoorStorage.LoadOptions();
            _pollTimer.Interval = Math.Max(300, _options.PollIntervalMs);
            _chkAutoClose.Checked = _options.AutoCloseDoor;

            string angleText = _options.MotorAngle.ToString();
            if (!_cbAngle.Items.Contains(angleText))
            {
                _cbAngle.Items.Insert(0, angleText);
            }
            _cbAngle.Text = angleText;
        }

        public void PausePolling()
        {
            if (_pollTimer.Enabled)
            {
                _pollTimer.Stop();
            }
            if (_chkAutoPoll.Checked)
            {
                _chkAutoPoll.Checked = false;
            }
            _awaitingPoll = false;
        }

        public void OnPortStateChanged(bool connected)
        {
            if (!connected)
            {
                PausePolling();
                _autoCloseTimer.Stop();
                _alarmStopTimer.Stop();
                _alarmActive = false;
                _lblActuatorDetail.Text = "执行机构状态：串口未连接";
            }
        }

        public void RefreshRecentRecords()
        {
            List<GateRecord> list = DoorStorage.LoadRecords();
            _dgvRecent.Rows.Clear();
            int limit = Math.Min(15, list.Count);
            for (int i = 0; i < limit; i++)
            {
                GateRecord r = list[i];
                _dgvRecent.Rows.Add(r.time, r.cardnum, r.name, r.stuid, r.direction, r.result, r.note);
            }
        }

        public void HandleCardArrived(CardArrivedEventArgs e)
        {
            if (e == null || e.Caller != "GATE") return;

            bool isManual = _manualSingleVerify;
            _manualSingleVerify = false;
            _awaitingPoll = false;

            if (!e.CardPresent)
            {
                // 卡片移开后解除防重锁，保证一卡刷一次、移走再刷才会再次触发
                _latchedCardNo = string.Empty;
                if (isManual)
                {
                    SetBanner(false, "未检测到低频卡（返回 0xFF）", "请确认卡片放置在 125K 阅读器天线上重试。");
                    ClearOwnerLabels();
                }
                return;
            }

            if (!isManual)
            {
                if (_options.RequireTakeAwayCard &&
                    string.Equals(e.CardNo, _latchedCardNo, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                if (!string.IsNullOrEmpty(_lastHandledCard) &&
                    string.Equals(e.CardNo, _lastHandledCard, StringComparison.OrdinalIgnoreCase) &&
                    (DateTime.UtcNow - _lastHandledUtc).TotalSeconds < Math.Max(1, _options.RepeatGuardSec))
                {
                    return;
                }
            }

            _latchedCardNo = e.CardNo;
            _lastHandledCard = e.CardNo;
            _lastHandledUtc = DateTime.UtcNow;

            EvaluateSwipe(e.CardNo);
        }

        private void BuildLayout()
        {
            Size = new Size(896, 466);
            BackColor = Color.White;
            ForeColor = Color.Black;
            Font = PlainStyle.UiFont;

            // 上栏：控制区
            GroupBox grpCtrl = new GroupBox
            {
                Text = "刷卡检测与步进闸机控制（仅限真实串口硬件）",
                ForeColor = Color.Black,
                BackColor = Color.White,
                Location = new Point(14, 10),
                Size = new Size(850, 92),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnSingleVerify = PlainStyle.CreateButton("单次刷卡验证", 16, 26, 114, 28);
            _btnSingleVerify.Click += OnSingleVerifyClick;

            _chkAutoPoll = new CheckBox
            {
                Text = "自动轮询读卡",
                Location = new Point(142, 31),
                AutoSize = true
            };
            _chkAutoPoll.CheckedChanged += OnAutoPollCheckedChanged;

            Label lblDir = new Label { Text = "通行方向：", Location = new Point(268, 32), AutoSize = true };
            _rbEnter = new RadioButton { Text = "进门", Location = new Point(334, 30), AutoSize = true, Checked = true };
            _rbExit = new RadioButton { Text = "出门", Location = new Point(392, 30), AutoSize = true };

            Label lblAng = new Label { Text = "步进角度(°)：", Location = new Point(458, 32), AutoSize = true };
            _cbAngle = new ComboBox { Location = new Point(544, 28), Size = new Size(64, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cbAngle.Items.AddRange(new object[] { "90", "180", "360" });
            _cbAngle.SelectedIndex = 0;

            _chkAutoClose = new CheckBox
            {
                Text = "开门后延时自动关门",
                Location = new Point(626, 31),
                AutoSize = true,
                Checked = true
            };

            _btnManualOpen = PlainStyle.CreateButton("手动正转开门", 16, 58, 114, 26);
            _btnManualOpen.Click += OnManualOpenClick;

            _btnManualClose = PlainStyle.CreateButton("手动反转关门", 138, 58, 114, 26);
            _btnManualClose.Click += OnManualCloseClick;

            _btnStopAlarm = PlainStyle.CreateButton("停止声光报警", 260, 58, 114, 26);
            _btnStopAlarm.Click += OnStopAlarmClick;

            grpCtrl.Controls.AddRange(new Control[] {
                _btnSingleVerify, _chkAutoPoll, lblDir, _rbEnter, _rbExit,
                lblAng, _cbAngle, _chkAutoClose,
                _btnManualOpen, _btnManualClose, _btnStopAlarm
            });

            // 中左：判定结果面板（严格黑白对比）
            GroupBox grpState = new GroupBox
            {
                Text = "验证结果与动作状态",
                ForeColor = Color.Black,
                BackColor = Color.White,
                Location = new Point(14, 110),
                Size = new Size(416, 152)
            };

            _lblBanner = new Label
            {
                Text = "待机中：请刷 125KHz 低频卡",
                Location = new Point(14, 28),
                Size = new Size(388, 68),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                ForeColor = Color.Black,
                Font = new Font("微软雅黑", 12F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _lblActuatorDetail = new Label
            {
                Text = "执行机构状态：等待硬件连接或刷卡",
                Location = new Point(14, 108),
                Size = new Size(388, 30),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(248, 248, 248),
                ForeColor = Color.Black,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0)
            };

            grpState.Controls.AddRange(new Control[] { _lblBanner, _lblActuatorDetail });

            // 中右：人员详细字段
            GroupBox grpInfo = new GroupBox
            {
                Text = "持卡人详情",
                ForeColor = Color.Black,
                BackColor = Color.White,
                Location = new Point(444, 110),
                Size = new Size(420, 152),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _lblCard = new Label { Text = "识别卡号：--", Location = new Point(18, 28), Size = new Size(384, 20) };
            _lblName = new Label { Text = "持卡姓名：--", Location = new Point(18, 52), Size = new Size(185, 20) };
            _lblStuId = new Label { Text = "学号/工号：--", Location = new Point(210, 52), Size = new Size(195, 20) };
            _lblSexDept = new Label { Text = "性别 / 部门：--", Location = new Point(18, 76), Size = new Size(384, 20) };
            _lblCardState = new Label { Text = "卡片权限：--", Location = new Point(18, 100), Size = new Size(185, 20) };
            _lblCheckTime = new Label { Text = "校验时间：--", Location = new Point(210, 100), Size = new Size(195, 20) };

            grpInfo.Controls.AddRange(new Control[] {
                _lblCard, _lblName, _lblStuId, _lblSexDept, _lblCardState, _lblCheckTime
            });

            // 下栏：最近 15 条流水
            GroupBox grpRec = new GroupBox
            {
                Text = "最近通行记录（最新 15 条，完整流水请至[4. 用户与记录]查看）",
                ForeColor = Color.Black,
                BackColor = Color.White,
                Location = new Point(14, 270),
                Size = new Size(850, 188),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            _dgvRecent = new DataGridView
            {
                Location = new Point(12, 22),
                Size = new Size(826, 154),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            PlainStyle.ApplyPlainGrid(_dgvRecent);
            _dgvRecent.Columns.Add("cTime", "时间");
            _dgvRecent.Columns.Add("cCard", "卡号");
            _dgvRecent.Columns.Add("cName", "姓名");
            _dgvRecent.Columns.Add("cStu", "学号/工号");
            _dgvRecent.Columns.Add("cDir", "方向");
            _dgvRecent.Columns.Add("cRes", "结果");
            _dgvRecent.Columns.Add("cNote", "备注");
            _dgvRecent.Columns[0].FillWeight = 120;
            _dgvRecent.Columns[4].FillWeight = 55;
            _dgvRecent.Columns[5].FillWeight = 75;

            grpRec.Controls.Add(_dgvRecent);
            Controls.AddRange(new Control[] { grpCtrl, grpState, grpInfo, grpRec });
        }

        private int CurrentAngle()
        {
            int angle;
            if (int.TryParse(_cbAngle.Text, out angle) && angle >= 15) return angle;
            return _options.MotorAngle > 0 ? _options.MotorAngle : 90;
        }

        private string CurrentDirection()
        {
            return _rbExit.Checked ? "出门" : "进门";
        }

        private void OnSingleVerifyClick(object sender, EventArgs e)
        {
            if (!EnsureConnected(true)) return;
            _manualSingleVerify = true;
            _awaitingPoll = true;
            _lastPollSentUtc = DateTime.UtcNow;
            string err;
            if (!_protocol.QueryCardOnce("GATE", out err))
            {
                _manualSingleVerify = false;
                _awaitingPoll = false;
                SetBanner(false, "发送读卡请求失败", err);
            }
        }

        private void OnAutoPollCheckedChanged(object sender, EventArgs e)
        {
            if (_chkAutoPoll.Checked)
            {
                if (!EnsureConnected(true))
                {
                    _chkAutoPoll.Checked = false;
                    return;
                }
                _awaitingPoll = false;
                _latchedCardNo = string.Empty;
                _pollTimer.Interval = Math.Max(300, _options.PollIntervalMs);
                _pollTimer.Start();
                _lblActuatorDetail.Text = string.Format("自动轮询已启动（间隔 {0} ms）", _pollTimer.Interval);
            }
            else
            {
                _pollTimer.Stop();
                _awaitingPoll = false;
                _lblActuatorDetail.Text = "自动轮询已暂停";
            }
        }

        private void OnPollTimerTick(object sender, EventArgs e)
        {
            if (_transport == null || !_transport.IsConnected)
            {
                PausePolling();
                return;
            }
            if (_awaitingPoll)
            {
                if ((DateTime.UtcNow - _lastPollSentUtc).TotalMilliseconds < 1600)
                {
                    return;
                }
                _awaitingPoll = false;
            }

            _manualSingleVerify = false;
            _awaitingPoll = true;
            _lastPollSentUtc = DateTime.UtcNow;
            string err;
            if (!_protocol.QueryCardOnce("GATE", out err))
            {
                _awaitingPoll = false;
            }
        }

        private void EvaluateSwipe(string cardNo)
        {
            string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string dir = CurrentDirection();
            int angle = CurrentAngle();
            CardOwner owner = DoorStorage.FindOwnerByCard(cardNo);

            _lblCard.Text = "识别卡号：" + cardNo;
            _lblCheckTime.Text = "校验时间：" + DateTime.Now.ToString("HH:mm:ss");

            bool allowed = (owner != null && owner.enabled);
            if (allowed)
            {
                _lblName.Text = "持卡姓名：" + owner.name;
                _lblStuId.Text = "学号/工号：" + owner.stuid;
                _lblSexDept.Text = string.Format("性别 / 部门：{0} / {1}", owner.sex, owner.dept);
                _lblCardState.Text = "卡片权限：正常启用";

                StopActiveAlarmQuietly();

                string err;
                _protocol.DriveStepMotor(true, angle, out err);

                string passText = string.Format("【验证通过】准许{0} - {1}", dir, owner.name);
                if (_chkAutoClose.Checked)
                {
                    _closeCountdown = Math.Max(1, _options.AutoCloseSec);
                    _autoCloseTimer.Start();
                    SetBanner(false, passText, string.Format("步进电机正转 {0}°，{1} 秒后自动反转关门", angle, _closeCountdown));
                }
                else
                {
                    SetBanner(false, passText, string.Format("步进电机已正转 {0}° 开门", angle));
                }

                DoorStorage.AppendRecord(new GateRecord
                {
                    time = nowStr,
                    cardnum = cardNo,
                    name = owner.name,
                    stuid = owner.stuid,
                    direction = dir,
                    result = "允许通过",
                    note = string.Format("合法卡，步进正转 {0}°", angle)
                });
            }
            else
            {
                _autoCloseTimer.Stop();
                string reason = (owner == null) ? "未注册卡片" : "卡片已停用";
                if (owner == null)
                {
                    _lblName.Text = "持卡姓名：未登记";
                    _lblStuId.Text = "学号/工号：--";
                    _lblSexDept.Text = "性别 / 部门：--";
                    _lblCardState.Text = "卡片权限：未入库";
                }
                else
                {
                    _lblName.Text = "持卡姓名：" + owner.name;
                    _lblStuId.Text = "学号/工号：" + owner.stuid;
                    _lblSexDept.Text = string.Format("性别 / 部门：{0} / {1}", owner.sex, owner.dept);
                    _lblCardState.Text = "卡片权限：已停用";
                }

                TriggerAlarm(reason);

                DoorStorage.AppendRecord(new GateRecord
                {
                    time = nowStr,
                    cardnum = cardNo,
                    name = owner != null ? owner.name : "未登记",
                    stuid = owner != null ? owner.stuid : "-",
                    direction = dir,
                    result = "拒绝通行",
                    note = reason + "（已触发声光报警）"
                });
            }

            RefreshRecentRecords();
            if (RecordsChanged != null) RecordsChanged(this, EventArgs.Empty);
        }

        private void TriggerAlarm(string reason)
        {
            _alarmActive = true;
            string err;
            _protocol.SwitchAcoustoAlarm(true, out err);
            if (_options.LinkOnboardBuzzer)
            {
                string buzzErr;
                _protocol.SwitchOnboardBuzzer(true, out buzzErr);
            }

            int sec = Math.Max(1, _options.AlarmDurationSec);
            _alarmStopTimer.Stop();
            _alarmStopTimer.Interval = sec * 1000;
            _alarmStopTimer.Start();

            SetBanner(true, "【拒绝通行】" + reason, string.Format("声光报警已触发，将于 {0} 秒后自动关闭（0x02）", sec));
        }

        private void StopActiveAlarmQuietly()
        {
            _alarmStopTimer.Stop();
            if (_alarmActive && _protocol != null && _transport != null && _transport.IsConnected)
            {
                string err;
                _protocol.SwitchAcoustoAlarm(false, out err);
                if (_options.LinkOnboardBuzzer)
                {
                    string buzzErr;
                    _protocol.SwitchOnboardBuzzer(false, out buzzErr);
                }
            }
            _alarmActive = false;
        }

        private void OnAlarmStopTick(object sender, EventArgs e)
        {
            _alarmStopTimer.Stop();
            StopActiveAlarmQuietly();
            _lblActuatorDetail.Text = "执行机构状态：声光报警已自动关闭，恢复待机";
        }

        private void OnAutoCloseTick(object sender, EventArgs e)
        {
            _closeCountdown--;
            if (_closeCountdown > 0)
            {
                _lblActuatorDetail.Text = string.Format("执行机构状态：闸门开启中，{0} 秒后自动反转关门", _closeCountdown);
                return;
            }

            _autoCloseTimer.Stop();
            if (_protocol != null && _transport != null && _transport.IsConnected)
            {
                int angle = CurrentAngle();
                string err;
                _protocol.DriveStepMotor(false, angle, out err);
                _lblActuatorDetail.Text = string.Format("执行机构状态：已发送步进电机反转 {0}° 自动关门指令", angle);

                DoorStorage.AppendRecord(new GateRecord
                {
                    time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    cardnum = "-",
                    name = "-",
                    stuid = "-",
                    direction = "-",
                    result = "自动关门",
                    note = string.Format("步进电机反转 {0}° 延时复位", angle)
                });
                RefreshRecentRecords();
                if (RecordsChanged != null) RecordsChanged(this, EventArgs.Empty);
            }
        }

        private void OnManualOpenClick(object sender, EventArgs e)
        {
            if (!EnsureConnected(true)) return;
            StopActiveAlarmQuietly();
            _autoCloseTimer.Stop();

            int angle = CurrentAngle();
            string err;
            if (_protocol.DriveStepMotor(true, angle, out err))
            {
                SetBanner(false, "【手动控制】步进电机正转开门", string.Format("正转角度 {0}°", angle));
                DoorStorage.AppendRecord(new GateRecord
                {
                    time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    cardnum = "-",
                    name = "管理员",
                    stuid = "-",
                    direction = CurrentDirection(),
                    result = "手动开门",
                    note = string.Format("人工正转步进电机 {0}°", angle)
                });
                RefreshRecentRecords();
                if (RecordsChanged != null) RecordsChanged(this, EventArgs.Empty);
            }
        }

        private void OnManualCloseClick(object sender, EventArgs e)
        {
            if (!EnsureConnected(true)) return;
            _autoCloseTimer.Stop();

            int angle = CurrentAngle();
            string err;
            if (_protocol.DriveStepMotor(false, angle, out err))
            {
                SetBanner(false, "【手动控制】步进电机反转关门", string.Format("反转角度 {0}°", angle));
                DoorStorage.AppendRecord(new GateRecord
                {
                    time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    cardnum = "-",
                    name = "管理员",
                    stuid = "-",
                    direction = "-",
                    result = "手动关门",
                    note = string.Format("人工反转步进电机 {0}°", angle)
                });
                RefreshRecentRecords();
                if (RecordsChanged != null) RecordsChanged(this, EventArgs.Empty);
            }
        }

        private void OnStopAlarmClick(object sender, EventArgs e)
        {
            if (!EnsureConnected(true)) return;
            _alarmStopTimer.Stop();
            _alarmActive = false;
            string err;
            _protocol.SwitchAcoustoAlarm(false, out err);
            if (_options.LinkOnboardBuzzer)
            {
                string buzzErr;
                _protocol.SwitchOnboardBuzzer(false, out buzzErr);
            }
            SetBanner(false, "声光报警已手动解除", "已发送 0x06 0x5B 关闭指令（0x02）");
        }

        private bool EnsureConnected(bool showTip)
        {
            if (_transport != null && _transport.IsConnected && _protocol != null) return true;
            if (showTip)
            {
                MessageBox.Show("请先在[1. 设备与串口]连接真实串口后再执行此操作。", "未连接串口", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return false;
        }

        private void SetBanner(bool invertContrast, string title, string detail)
        {
            _lblBanner.BackColor = invertContrast ? Color.Black : Color.White;
            _lblBanner.ForeColor = invertContrast ? Color.White : Color.Black;
            _lblBanner.Text = title;
            _lblActuatorDetail.Text = "执行机构状态：" + detail;
        }

        private void ClearOwnerLabels()
        {
            _lblCard.Text = "识别卡号：--";
            _lblName.Text = "持卡姓名：--";
            _lblStuId.Text = "学号/工号：--";
            _lblSexDept.Text = "性别 / 部门：--";
            _lblCardState.Text = "卡片权限：--";
            _lblCheckTime.Text = "校验时间：" + DateTime.Now.ToString("HH:mm:ss");
        }
    }
}
