using _125GateApp.Data;
using _125GateApp.Hardware;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Tabs
{
    /// <summary>
    /// 页面2：卡片注册（读卡录入、合法性校验、重卡提示与信息保存）。
    /// </summary>
    public class TabCardEnroll : UserControl
    {
        private PortTransport _transport;
        private DeviceFrameProtocol _protocol;

        private TextBox _txtCard;
        private TextBox _txtName;
        private TextBox _txtStuId;
        private ComboBox _cbSex;
        private ComboBox _cbDept;
        private TextBox _txtRemark;
        private CheckBox _chkEnabled;
        private Button _btnReadCard;
        private Button _btnLoadExisting;
        private Button _btnSave;
        private Button _btnClear;
        private Label _lblStatus;

        public event EventHandler OwnersChanged;
        public event EventHandler BeforeHardwareRead;

        public TabCardEnroll()
        {
            BuildLayout();
        }

        public void BindServices(PortTransport transport, DeviceFrameProtocol protocol)
        {
            _transport = transport;
            _protocol = protocol;
        }

        public void LoadOwnerForEdit(CardOwner owner)
        {
            if (owner == null) return;
            _txtCard.Text = owner.cardnum ?? string.Empty;
            _txtName.Text = owner.name ?? string.Empty;
            _txtStuId.Text = owner.stuid ?? string.Empty;
            _cbSex.Text = string.IsNullOrEmpty(owner.sex) ? "男" : owner.sex;
            _cbDept.Text = string.IsNullOrEmpty(owner.dept) ? "普通人员" : owner.dept;
            _txtRemark.Text = owner.remark ?? string.Empty;
            _chkEnabled.Checked = owner.enabled;
            _btnLoadExisting.Enabled = false;
            _lblStatus.Text = string.Format("已载入卡号 {0}（{1}）的信息，修改后点击[注册 / 保存卡片]即可更新。", owner.cardnum, owner.name);
        }

        public void HandleCardArrived(CardArrivedEventArgs e)
        {
            if (e == null || e.Caller != "ENROLL") return;
            if (!e.CardPresent)
            {
                _btnLoadExisting.Enabled = false;
                _lblStatus.Text = "状态：" + e.Hint;
                return;
            }

            _txtCard.Text = e.CardNo;
            CardOwner existing = DoorStorage.FindOwnerByCard(e.CardNo);
            if (existing != null)
            {
                _btnLoadExisting.Enabled = true;
                _lblStatus.Text = string.Format("读到已有卡号 {0}（当前登记：{1}）。点[载入已有卡信息]可修改，或直接保存覆盖。",
                    e.CardNo, existing.name);
            }
            else
            {
                _btnLoadExisting.Enabled = false;
                _lblStatus.Text = string.Format("读到未登记新卡 {0}，请填写人员信息后保存。", e.CardNo);
            }
        }

        private void BuildLayout()
        {
            Size = new Size(896, 466);
            BackColor = Color.White;
            ForeColor = Color.Black;
            Font = PlainStyle.UiFont;

            GroupBox grpEnroll = new GroupBox
            {
                Text = "持卡人信息登记 / 修改",
                ForeColor = Color.Black,
                BackColor = Color.White,
                Location = new Point(14, 12),
                Size = new Size(850, 444),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblCard = new Label { Text = "RFID 卡号：", Location = new Point(32, 42), AutoSize = true };
            _txtCard = new TextBox { Location = new Point(122, 38), Size = new Size(260, 24) };

            _btnReadCard = PlainStyle.CreateButton("读取低频卡", 396, 36, 112, 28);
            _btnReadCard.Click += OnReadCardClick;

            _btnLoadExisting = PlainStyle.CreateButton("载入已有卡信息", 520, 36, 124, 28);
            _btnLoadExisting.Enabled = false;
            _btnLoadExisting.Click += OnLoadExistingClick;

            Label lblName = new Label { Text = "姓    名：", Location = new Point(32, 92), AutoSize = true };
            _txtName = new TextBox { Location = new Point(122, 88), Size = new Size(210, 24) };

            Label lblStu = new Label { Text = "学号/工号：", Location = new Point(380, 92), AutoSize = true };
            _txtStuId = new TextBox { Location = new Point(468, 88), Size = new Size(240, 24) };

            Label lblSex = new Label { Text = "性    别：", Location = new Point(32, 142), AutoSize = true };
            _cbSex = new ComboBox { Location = new Point(122, 138), Size = new Size(120, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cbSex.Items.AddRange(new object[] { "男", "女" });
            _cbSex.SelectedIndex = 0;

            Label lblDept = new Label { Text = "部门/身份：", Location = new Point(380, 142), AutoSize = true };
            _cbDept = new ComboBox { Location = new Point(468, 138), Size = new Size(240, 24), DropDownStyle = ComboBoxStyle.DropDown };
            _cbDept.Items.AddRange(new object[] { "学生", "教师", "管理人员", "访客", "普通人员" });
            _cbDept.SelectedIndex = 0;

            Label lblRemark = new Label { Text = "备    注：", Location = new Point(32, 192), AutoSize = true };
            _txtRemark = new TextBox { Location = new Point(122, 188), Size = new Size(586, 24) };

            _chkEnabled = new CheckBox
            {
                Text = "启用此卡通行权限（勾选后允许刷卡开门）",
                Location = new Point(122, 236),
                AutoSize = true,
                Checked = true
            };

            _btnSave = PlainStyle.CreateButton("注册 / 保存卡片", 122, 278, 152, 34);
            _btnSave.Click += OnSaveClick;

            _btnClear = PlainStyle.CreateButton("清空表单", 290, 278, 120, 34);
            _btnClear.Click += delegate { ResetEditor(); };

            _lblStatus = new Label
            {
                Text = "提示：点击[读取低频卡]从 125K 阅读器读入卡号，或手动输入 6~12 位数字卡号；完整人员管理请至[4. 用户与记录]查看。",
                Location = new Point(32, 334),
                Size = new Size(786, 84),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(248, 248, 248),
                Padding = new Padding(10)
            };

            grpEnroll.Controls.AddRange(new Control[] {
                lblCard, _txtCard, _btnReadCard, _btnLoadExisting,
                lblName, _txtName, lblStu, _txtStuId,
                lblSex, _cbSex, lblDept, _cbDept,
                lblRemark, _txtRemark,
                _chkEnabled, _btnSave, _btnClear, _lblStatus
            });

            Controls.Add(grpEnroll);
        }

        private void OnReadCardClick(object sender, EventArgs e)
        {
            if (_protocol == null || _transport == null || !_transport.IsConnected)
            {
                MessageBox.Show("请先在[1. 设备与串口]连接真实硬件串口。", "未连接串口", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (BeforeHardwareRead != null)
            {
                BeforeHardwareRead(this, EventArgs.Empty);
            }
            string err;
            if (_protocol.QueryCardOnce("ENROLL", out err))
            {
                _lblStatus.Text = "状态：已发送读卡指令，请将低频卡靠近阅读器...";
            }
            else
            {
                _lblStatus.Text = "读卡请求发送失败：" + err;
            }
        }

        private void OnLoadExistingClick(object sender, EventArgs e)
        {
            string card = _txtCard.Text.Trim();
            CardOwner existing = DoorStorage.FindOwnerByCard(card);
            if (existing != null)
            {
                LoadOwnerForEdit(existing);
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            string card = _txtCard.Text.Trim();
            string name = _txtName.Text.Trim();
            string stuid = _txtStuId.Text.Trim();

            if (!DeviceFrameProtocol.IsCardNumberLegal(card))
            {
                MessageBox.Show("卡号必须为 6~12 位纯数字，请重新读取或核对。", "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("请输入持卡人姓名。", "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(stuid))
            {
                MessageBox.Show("请输入学号或工号。", "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            CardOwner exist = DoorStorage.FindOwnerByCard(card);
            if (exist != null)
            {
                DialogResult confirm = MessageBox.Show(
                    string.Format("卡号 {0} 已登记为“{1}”，是否更新覆盖该卡信息？", card, exist.name),
                    "重复卡号确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes) return;
            }

            CardOwner owner = new CardOwner
            {
                cardnum = card,
                name = name,
                stuid = stuid,
                sex = string.IsNullOrEmpty(_cbSex.Text) ? "男" : _cbSex.Text,
                dept = string.IsNullOrEmpty(_cbDept.Text.Trim()) ? "普通人员" : _cbDept.Text.Trim(),
                enabled = _chkEnabled.Checked,
                remark = _txtRemark.Text.Trim()
            };

            if (DoorStorage.UpsertOwner(owner))
            {
                if (OwnersChanged != null) OwnersChanged(this, EventArgs.Empty);
                _btnLoadExisting.Enabled = false;
                _lblStatus.Text = string.Format("保存成功：{0}（{1}）已写入 db.json，可前往[4. 用户与记录]查看管理。", owner.name, owner.cardnum);
            }
            else
            {
                MessageBox.Show("写入数据库文件失败，请检查文件权限。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetEditor()
        {
            _txtCard.Clear();
            _txtName.Clear();
            _txtStuId.Clear();
            _txtRemark.Clear();
            _cbSex.SelectedIndex = 0;
            _cbDept.SelectedIndex = 0;
            _chkEnabled.Checked = true;
            _btnLoadExisting.Enabled = false;
            _lblStatus.Text = "表单已清空，等待读取低频卡或输入信息。";
        }
    }
}
