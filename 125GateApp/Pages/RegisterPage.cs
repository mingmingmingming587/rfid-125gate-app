using _125GateApp.Models;
using _125GateApp.Services;
using _125GateApp.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Pages
{
    public class RegisterPage : UserControl
    {
        private readonly GateProtocolService _protocol;
        private readonly Random _rng = new Random();

        private TextBox tbCardNum;
        private CheckBox chkManualCard;
        private Button btnReadCard;
        private Button btnSimCard;
        private Label lblCardStatus;

        private TextBox tbName;
        private TextBox tbStuId;
        private ComboBox cbSex;
        private ComboBox cbRole;
        private ComboBox cbDepartment;
        private ComboBox cbGateZone;
        private ComboBox cbStatus;
        private DateTimePicker dtpValidUntil;
        private CheckBox chkPermanent;

        private Button btnSave;
        private Button btnLoadExisting;
        private Button btnClear;
        private Label lblSaveResult;

        private DataGridView dgvRecent;

        public event EventHandler CardsChanged;
        public event StatusTextEventHandler StatusMessage;

        public RegisterPage(GateProtocolService protocol)
        {
            _protocol = protocol;
            InitializeLayout();
            RefreshRecentList();
        }

        private void InitializeLayout()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(10);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            this.Controls.Add(root);

            GroupBox leftGroup = CreateFormGroup();
            leftGroup.Dock = DockStyle.Fill;
            leftGroup.Margin = new Padding(0, 0, 8, 0);
            root.Controls.Add(leftGroup, 0, 0);

            GroupBox rightGroup = CreateRecentGroup();
            rightGroup.Dock = DockStyle.Fill;
            root.Controls.Add(rightGroup, 1, 0);
        }

        private GroupBox CreateFormGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "个人信息与发卡登记";
            gb.Padding = new Padding(10, 8, 10, 8);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.AutoScroll = true;

            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Top;
            form.AutoSize = true;
            form.ColumnCount = 2;
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            // Row 0: 卡号
            AddFormLabel(form, 0, "卡号信息：");
            FlowLayoutPanel cardRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            tbCardNum = new TextBox { Font = UiHelper.MonoFont, Width = 128, ReadOnly = true };
            tbCardNum.TextChanged += delegate { OnCardNumberEdited(); };

            btnReadCard = new Button { Text = "获取卡号", AutoSize = true, UseVisualStyleBackColor = true };
            btnReadCard.Click += BtnReadCard_Click;

            btnSimCard = new Button { Text = "仿真新卡", AutoSize = true, UseVisualStyleBackColor = true };
            btnSimCard.Click += BtnSimCard_Click;

            chkManualCard = new CheckBox { Text = "手输", AutoSize = true, Margin = new Padding(4, 4, 0, 0) };
            chkManualCard.CheckedChanged += delegate
            {
                tbCardNum.ReadOnly = !chkManualCard.Checked;
            };

            cardRow.Controls.AddRange(new Control[] { tbCardNum, btnReadCard, btnSimCard, chkManualCard });
            form.Controls.Add(cardRow, 1, 0);

            // Row 1: 卡号状态
            AddFormLabel(form, 1, "读卡提示：");
            lblCardStatus = new Label
            {
                Text = "将低频卡放到感应区，点击【获取卡号】",
                ForeColor = SystemColors.GrayText,
                AutoSize = true,
                Margin = new Padding(3, 5, 3, 4)
            };
            form.Controls.Add(lblCardStatus, 1, 1);

            // Row 2: 姓名
            AddFormLabel(form, 2, "姓名：");
            tbName = new TextBox { Width = 220, Margin = new Padding(3, 3, 3, 3) };
            form.Controls.Add(tbName, 1, 2);

            // Row 3: 学号/工号
            AddFormLabel(form, 3, "学号/工号：");
            tbStuId = new TextBox { Width = 220, Margin = new Padding(3, 3, 3, 3) };
            form.Controls.Add(tbStuId, 1, 3);

            // Row 4: 性别 & 身份
            AddFormLabel(form, 4, "性别与身份：");
            FlowLayoutPanel roleRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            cbSex = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 72 };
            cbSex.Items.AddRange(new object[] { "男", "女" });
            cbSex.SelectedIndex = 0;

            cbRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 142 };
            cbRole.Items.AddRange(CampusRoles.All);
            cbRole.SelectedIndex = 0;

            roleRow.Controls.AddRange(new Control[] { cbSex, cbRole });
            form.Controls.Add(roleRow, 1, 4);

            // Row 5: 院系/单位
            AddFormLabel(form, 5, "院系/单位：");
            cbDepartment = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Width = 220, Margin = new Padding(3, 3, 3, 3) };
            cbDepartment.Items.AddRange(CampusDepartments.All);
            cbDepartment.SelectedIndex = 0;
            form.Controls.Add(cbDepartment, 1, 5);

            // Row 6: 授权门区 & 状态
            AddFormLabel(form, 6, "门区与状态：");
            FlowLayoutPanel zoneRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            cbGateZone = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 142 };
            cbGateZone.Items.AddRange(CampusZones.All);
            cbGateZone.SelectedIndex = 0;

            cbStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 72 };
            cbStatus.Items.AddRange(CardStatuses.All);
            cbStatus.SelectedIndex = 0;

            zoneRow.Controls.AddRange(new Control[] { cbGateZone, cbStatus });
            form.Controls.Add(zoneRow, 1, 6);

            // Row 7: 有效期
            AddFormLabel(form, 7, "有效期：");
            FlowLayoutPanel validRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            dtpValidUntil = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Width = 128,
                Value = DateTime.Today.AddYears(1),
                Enabled = false
            };
            chkPermanent = new CheckBox { Text = "长期有效", AutoSize = true, Checked = true, Margin = new Padding(8, 4, 0, 0) };
            chkPermanent.CheckedChanged += delegate { dtpValidUntil.Enabled = !chkPermanent.Checked; };
            validRow.Controls.AddRange(new Control[] { dtpValidUntil, chkPermanent });
            form.Controls.Add(validRow, 1, 7);

            // Row 8: 操作按钮
            FlowLayoutPanel btnRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 2) };
            btnSave = new Button { Text = "注册 / 保存", AutoSize = true, UseVisualStyleBackColor = true };
            btnSave.Click += BtnSave_Click;

            btnLoadExisting = new Button { Text = "载入已有信息", AutoSize = true, Enabled = false, UseVisualStyleBackColor = true };
            btnLoadExisting.Click += BtnLoadExisting_Click;

            btnClear = new Button { Text = "清空", AutoSize = true, UseVisualStyleBackColor = true };
            btnClear.Click += delegate { ClearForm(); };

            btnRow.Controls.AddRange(new Control[] { btnSave, btnLoadExisting, btnClear });
            form.Controls.Add(btnRow, 1, 8);

            // Row 9: 状态反馈
            AddFormLabel(form, 9, "状态：");
            lblSaveResult = new Label { Text = "....", AutoSize = true, Margin = new Padding(3, 6, 3, 3) };
            form.Controls.Add(lblSaveResult, 1, 9);

            body.Controls.Add(form);
            gb.Controls.Add(body);
            return gb;
        }

        private GroupBox CreateRecentGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "最近注册记录（双击回填编辑）";
            gb.Padding = new Padding(8);

            dgvRecent = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(dgvRecent);
            dgvRecent.Columns.Add("cardnum", "卡号");
            dgvRecent.Columns.Add("name", "姓名");
            dgvRecent.Columns.Add("stuid", "学号/工号");
            dgvRecent.Columns.Add("role", "身份");
            dgvRecent.Columns.Add("status", "状态");
            dgvRecent.CellDoubleClick += DgvRecent_CellDoubleClick;

            gb.Controls.Add(dgvRecent);
            return gb;
        }

        private static void AddFormLabel(TableLayoutPanel panel, int row, string text)
        {
            Label lbl = new Label { Text = text, AutoSize = true, Margin = new Padding(0, 6, 4, 2) };
            panel.Controls.Add(lbl, 0, row);
        }

        private void BtnReadCard_Click(object sender, EventArgs e)
        {
            lblCardStatus.Text = "正在向 125K 阅读器发送寻卡请求...";
            lblCardStatus.ForeColor = SystemColors.ControlText;

            string err;
            if (!_protocol.RequestSingleCard(CardReadSource.RegisterTab, out err))
            {
                lblCardStatus.Text = err;
                lblCardStatus.ForeColor = Color.DarkRed;
                RaiseStatus(err);
            }
        }

        private void BtnSimCard_Click(object sender, EventArgs e)
        {
            string randomCard = "000" + _rng.Next(1000000, 9999999).ToString();
            _protocol.SimulateNoCard = false;
            _protocol.SimulatedCardNumber = randomCard;

            if (_protocol.IsSimulationMode)
            {
                BtnReadCard_Click(sender, e);
            }
            else
            {
                tbCardNum.Text = randomCard;
                lblCardStatus.Text = "已填入测试卡号（当前为实机模式，仅预览填号）";
                lblCardStatus.ForeColor = Color.DarkOrange;
            }
        }

        public void HandleCardRead(CardReadEventArgs e)
        {
            if (e == null) return;

            if (!e.CardFound)
            {
                tbCardNum.Text = string.Empty;
                lblCardStatus.Text = e.RawMessage + "，请将卡片贴近 125K 天线区";
                lblCardStatus.ForeColor = Color.DarkOrange;
                btnLoadExisting.Enabled = false;
                return;
            }

            tbCardNum.Text = e.CardNumber;
            CheckExistingCardStatus(e.CardNumber);
        }

        private void OnCardNumberEdited()
        {
            string card = tbCardNum.Text.Trim();
            if (string.IsNullOrEmpty(card))
            {
                btnLoadExisting.Enabled = false;
                return;
            }
            if (GateProtocolService.IsValidCardNumber(card))
            {
                CheckExistingCardStatus(card);
            }
            else
            {
                lblCardStatus.Text = "卡号格式应为 6~12 位数字（EM4100 标准为 10 位十进制）";
                lblCardStatus.ForeColor = Color.DarkOrange;
                btnLoadExisting.Enabled = false;
            }
        }

        private void CheckExistingCardStatus(string cardNumber)
        {
            CampusCardRecord existing = JsonFormat.FindCard(cardNumber);
            if (existing != null)
            {
                lblCardStatus.Text = string.Format("该卡已绑定【{0} / {1}】，可载入修改或覆盖保存", existing.name, existing.stuid);
                lblCardStatus.ForeColor = Color.DarkOrange;
                btnLoadExisting.Enabled = true;
            }
            else
            {
                lblCardStatus.Text = string.Format("读卡成功：{0}（新卡，可填写信息注册）", cardNumber);
                lblCardStatus.ForeColor = Color.DarkGreen;
                btnLoadExisting.Enabled = false;
            }
        }

        private void BtnLoadExisting_Click(object sender, EventArgs e)
        {
            CampusCardRecord rec = JsonFormat.FindCard(tbCardNum.Text.Trim());
            if (rec != null)
            {
                LoadRecordToForm(rec);
                lblSaveResult.Text = "已载入现有档案，修改后点击保存即可";
                lblSaveResult.ForeColor = Color.DarkBlue;
            }
        }

        public void LoadRecordToForm(CampusCardRecord rec)
        {
            if (rec == null) return;
            tbCardNum.Text = rec.cardnum;
            tbName.Text = rec.name;
            tbStuId.Text = rec.stuid;
            SelectComboValue(cbSex, rec.sex);
            SelectComboValue(cbRole, rec.role);
            cbDepartment.Text = rec.department;
            SelectComboValue(cbGateZone, rec.gateZone);
            SelectComboValue(cbStatus, rec.status);

            DateTime dt;
            if (!string.IsNullOrEmpty(rec.validUntil) && rec.validUntil != "长期有效" && DateTime.TryParse(rec.validUntil, out dt))
            {
                chkPermanent.Checked = false;
                dtpValidUntil.Value = dt;
            }
            else
            {
                chkPermanent.Checked = true;
            }
        }

        private static void SelectComboValue(ComboBox cb, string val)
        {
            if (cb.Items.Count == 0) return;
            int idx = cb.Items.IndexOf(val);
            cb.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            string card = tbCardNum.Text.Trim();
            if (!GateProtocolService.IsValidCardNumber(card))
            {
                lblSaveResult.Text = "注册失败：请先获取有效 125K 卡号（6~12 位数字）";
                lblSaveResult.ForeColor = Color.DarkRed;
                return;
            }

            if (string.IsNullOrEmpty(tbName.Text.Trim()) || string.IsNullOrEmpty(tbStuId.Text.Trim()))
            {
                lblSaveResult.Text = "注册失败：姓名与学号/工号不能为空";
                lblSaveResult.ForeColor = Color.DarkRed;
                return;
            }

            CampusCardRecord existing = JsonFormat.FindCard(card);
            if (existing != null)
            {
                DialogResult ans = MessageBox.Show(
                    string.Format("卡号 {0} 已注册给【{1}（{2}）】。\r\n是否使用当前填写的信息覆盖更新该卡片？", card, existing.name, existing.stuid),
                    "卡片重复确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;
            }

            CampusCardRecord record = new CampusCardRecord
            {
                cardnum = card,
                name = tbName.Text.Trim(),
                stuid = tbStuId.Text.Trim(),
                sex = cbSex.Text,
                role = cbRole.Text,
                department = string.IsNullOrEmpty(cbDepartment.Text.Trim()) ? CampusDepartments.All[0] : cbDepartment.Text.Trim(),
                gateZone = cbGateZone.Text,
                status = cbStatus.Text,
                validUntil = chkPermanent.Checked ? "长期有效" : dtpValidUntil.Value.ToString("yyyy-MM-dd")
            };

            if (JsonFormat.UpsertCard(record))
            {
                lblSaveResult.Text = string.Format("{0}成功：{1}（{2}）", existing != null ? "更新" : "注册", record.name, record.cardnum);
                lblSaveResult.ForeColor = Color.DarkGreen;
                CheckExistingCardStatus(record.cardnum);
                RefreshRecentList();
                RaiseStatus(lblSaveResult.Text);
                if (CardsChanged != null) CardsChanged(this, EventArgs.Empty);
            }
            else
            {
                lblSaveResult.Text = "保存失败：无法写入 db.json";
                lblSaveResult.ForeColor = Color.DarkRed;
            }
        }

        private void ClearForm()
        {
            tbCardNum.Text = string.Empty;
            tbName.Text = string.Empty;
            tbStuId.Text = string.Empty;
            cbSex.SelectedIndex = 0;
            cbRole.SelectedIndex = 0;
            cbDepartment.SelectedIndex = 0;
            cbGateZone.SelectedIndex = 0;
            cbStatus.SelectedIndex = 0;
            chkPermanent.Checked = true;
            btnLoadExisting.Enabled = false;
            lblCardStatus.Text = "将低频卡放到感应区，点击【获取卡号】";
            lblCardStatus.ForeColor = SystemColors.GrayText;
            lblSaveResult.Text = "表单已重置";
            lblSaveResult.ForeColor = SystemColors.GrayText;
        }

        public void RefreshRecentList()
        {
            List<CampusCardRecord> cards = JsonFormat.LoadCards();
            cards.Sort(delegate(CampusCardRecord a, CampusCardRecord b)
            {
                return string.Compare(b.updatedAt, a.updatedAt, StringComparison.Ordinal);
            });

            dgvRecent.Rows.Clear();
            int count = Math.Min(cards.Count, 12);
            for (int i = 0; i < count; i++)
            {
                CampusCardRecord c = cards[i];
                int rowIdx = dgvRecent.Rows.Add(c.cardnum, c.name, c.stuid, c.role, c.status);
                DataGridViewRow row = dgvRecent.Rows[rowIdx];
                if (c.status == CardStatuses.Lost)
                {
                    row.DefaultCellStyle.ForeColor = Color.DarkOrange;
                }
                else if (c.status == CardStatuses.Disabled)
                {
                    row.DefaultCellStyle.ForeColor = Color.DarkRed;
                }
            }
        }

        private void DgvRecent_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string cardNum = Convert.ToString(dgvRecent.Rows[e.RowIndex].Cells[0].Value);
            CampusCardRecord rec = JsonFormat.FindCard(cardNum);
            if (rec != null)
            {
                LoadRecordToForm(rec);
                CheckExistingCardStatus(cardNum);
                lblSaveResult.Text = "已载入选中卡片信息";
                lblSaveResult.ForeColor = Color.DarkBlue;
            }
        }

        private void RaiseStatus(string msg)
        {
            if (StatusMessage != null) StatusMessage(this, msg);
        }
    }
}
