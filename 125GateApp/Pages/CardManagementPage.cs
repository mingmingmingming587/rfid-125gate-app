using _125GateApp.Models;
using _125GateApp.Services;
using _125GateApp.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Pages
{
    public class CardManagementPage : UserControl
    {
        private Label lblSummary;

        private TextBox tbSearch;
        private ComboBox cbFilterRole;
        private ComboBox cbFilterStatus;
        private Button btnRefresh;
        private Button btnImportDemo;
        private Button btnExportCsv;

        private DataGridView dgvCards;

        private TextBox tbEditCard;
        private TextBox tbEditName;
        private TextBox tbEditStuId;
        private ComboBox cbEditSex;
        private ComboBox cbEditRole;
        private ComboBox cbEditDept;
        private ComboBox cbEditZone;
        private ComboBox cbEditStatus;
        private TextBox tbEditValid;

        private Button btnSaveEdit;
        private Button btnMarkLost;
        private Button btnMarkNormal;
        private Button btnMarkDisabled;
        private Button btnDelete;

        private List<CampusCardRecord> _allCards = new List<CampusCardRecord>();

        public event EventHandler CardsChanged;
        public event StatusTextEventHandler StatusMessage;

        public CardManagementPage()
        {
            InitializeLayout();
            RefreshGrid();
        }

        private void InitializeLayout()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(8);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this.Controls.Add(root);

            // Row 0: 汇总与筛选栏
            Panel topPanel = CreateTopFilterPanel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Margin = new Padding(0, 0, 0, 6);
            root.Controls.Add(topPanel, 0, 0);

            // Row 1: 表格
            dgvCards = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(dgvCards);
            dgvCards.Columns.Add("cardnum", "卡号");
            dgvCards.Columns.Add("name", "姓名");
            dgvCards.Columns.Add("stuid", "学号/工号");
            dgvCards.Columns.Add("sex", "性别");
            dgvCards.Columns.Add("role", "身份");
            dgvCards.Columns.Add("department", "院系/单位");
            dgvCards.Columns.Add("gateZone", "授权门区");
            dgvCards.Columns.Add("status", "状态");
            dgvCards.Columns.Add("validUntil", "有效期");
            dgvCards.Columns.Add("updatedAt", "更新时间");
            dgvCards.SelectionChanged += DgvCards_SelectionChanged;
            root.Controls.Add(dgvCards, 0, 1);

            // Row 2: 底部编辑栏
            GroupBox editGroup = CreateBottomEditorGroup();
            editGroup.Dock = DockStyle.Bottom;
            editGroup.Margin = new Padding(0, 6, 0, 0);
            root.Controls.Add(editGroup, 0, 2);
        }

        private Panel CreateTopFilterPanel()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.AutoSize = true;
            layout.ColumnCount = 1;
            layout.RowCount = 2;

            lblSummary = new Label
            {
                Text = "总注册卡：0   正常：0   挂失：0   禁用：0",
                AutoSize = true,
                Margin = new Padding(2, 0, 0, 4)
            };
            layout.Controls.Add(lblSummary, 0, 0);

            FlowLayoutPanel filterRow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0) };

            Label lblSearch = new Label { Text = "卡号/姓名/学号:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) };
            tbSearch = new TextBox { Width = 160, Margin = new Padding(0, 2, 8, 0) };
            tbSearch.TextChanged += delegate { ApplyFilter(); };

            Label lblRole = new Label { Text = "身份:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) };
            cbFilterRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 88, Margin = new Padding(0, 2, 8, 0) };
            cbFilterRole.Items.Add("全部");
            cbFilterRole.Items.AddRange(CampusRoles.All);
            cbFilterRole.SelectedIndex = 0;
            cbFilterRole.SelectedIndexChanged += delegate { ApplyFilter(); };

            Label lblStat = new Label { Text = "状态:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) };
            cbFilterStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 76, Margin = new Padding(0, 2, 8, 0) };
            cbFilterStatus.Items.Add("全部");
            cbFilterStatus.Items.AddRange(CardStatuses.All);
            cbFilterStatus.SelectedIndex = 0;
            cbFilterStatus.SelectedIndexChanged += delegate { ApplyFilter(); };

            btnRefresh = new Button { Text = "刷新", AutoSize = true, UseVisualStyleBackColor = true };
            btnRefresh.Click += delegate { RefreshGrid(); };

            btnImportDemo = new Button { Text = "导入测试数据", AutoSize = true, UseVisualStyleBackColor = true };
            btnImportDemo.Click += BtnImportDemo_Click;

            btnExportCsv = new Button { Text = "导出 CSV", AutoSize = true, UseVisualStyleBackColor = true };
            btnExportCsv.Click += BtnExportCsv_Click;

            filterRow.Controls.AddRange(new Control[]
            {
                lblSearch, tbSearch, lblRole, cbFilterRole, lblStat, cbFilterStatus,
                btnRefresh, btnImportDemo, btnExportCsv
            });
            layout.Controls.Add(filterRow, 0, 1);

            Panel wrap = new Panel { AutoSize = true };
            layout.Dock = DockStyle.Fill;
            wrap.Controls.Add(layout);
            return wrap;
        }

        private GroupBox CreateBottomEditorGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "编辑选中记录";
            gb.AutoSize = true;
            gb.Padding = new Padding(8, 6, 8, 6);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.AutoSize = true;
            layout.ColumnCount = 1;
            layout.RowCount = 3;

            FlowLayoutPanel row1 = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0) };
            tbEditCard = AddLabeledTextBox(row1, "卡号:", 105, true);
            tbEditCard.Font = UiHelper.MonoFont;
            tbEditName = AddLabeledTextBox(row1, "姓名:", 92, false);
            tbEditStuId = AddLabeledTextBox(row1, "学号/工号:", 108, false);
            cbEditSex = AddLabeledCombo(row1, "性别:", 58, new string[] { "男", "女" }, false);
            cbEditRole = AddLabeledCombo(row1, "身份:", 88, CampusRoles.All, false);

            FlowLayoutPanel row2 = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0) };
            cbEditDept = AddLabeledCombo(row2, "院系:", 150, CampusDepartments.All, true);
            cbEditZone = AddLabeledCombo(row2, "门区:", 142, CampusZones.All, false);
            cbEditStatus = AddLabeledCombo(row2, "状态:", 72, CardStatuses.All, false);
            tbEditValid = AddLabeledTextBox(row2, "有效期:", 100, false);

            FlowLayoutPanel actRow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 4, 0, 0) };
            btnSaveEdit = new Button { Text = "保存修改", AutoSize = true, UseVisualStyleBackColor = true };
            btnSaveEdit.Click += BtnSaveEdit_Click;

            btnMarkLost = new Button { Text = "设为挂失", AutoSize = true, UseVisualStyleBackColor = true };
            btnMarkLost.Click += delegate { ChangeSelectedStatus(CardStatuses.Lost); };

            btnMarkNormal = new Button { Text = "恢复正常", AutoSize = true, UseVisualStyleBackColor = true };
            btnMarkNormal.Click += delegate { ChangeSelectedStatus(CardStatuses.Normal); };

            btnMarkDisabled = new Button { Text = "禁用卡片", AutoSize = true, UseVisualStyleBackColor = true };
            btnMarkDisabled.Click += delegate { ChangeSelectedStatus(CardStatuses.Disabled); };

            btnDelete = new Button { Text = "删除选中", AutoSize = true, UseVisualStyleBackColor = true };
            btnDelete.Click += BtnDelete_Click;

            actRow.Controls.AddRange(new Control[] { btnSaveEdit, btnMarkLost, btnMarkNormal, btnMarkDisabled, btnDelete });

            layout.Controls.Add(row1, 0, 0);
            layout.Controls.Add(row2, 0, 1);
            layout.Controls.Add(actRow, 0, 2);
            gb.Controls.Add(layout);
            return gb;
        }

        private static TextBox AddLabeledTextBox(FlowLayoutPanel parent, string labelText, int width, bool readOnly)
        {
            Label lbl = new Label { Text = labelText, AutoSize = true, Margin = new Padding(2, 6, 2, 0) };
            TextBox tb = new TextBox { Width = width, ReadOnly = readOnly, Margin = new Padding(0, 2, 8, 2) };
            parent.Controls.Add(lbl);
            parent.Controls.Add(tb);
            return tb;
        }

        private static ComboBox AddLabeledCombo(FlowLayoutPanel parent, string labelText, int width, string[] items, bool editable)
        {
            Label lbl = new Label { Text = labelText, AutoSize = true, Margin = new Padding(2, 6, 2, 0) };
            ComboBox cb = new ComboBox
            {
                DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList,
                Width = width,
                Margin = new Padding(0, 2, 8, 2)
            };
            cb.Items.AddRange(items);
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
            parent.Controls.Add(lbl);
            parent.Controls.Add(cb);
            return cb;
        }

        public void RefreshGrid()
        {
            _allCards = JsonFormat.LoadCards();
            UpdateSummaryCounts();
            ApplyFilter();
        }

        private void UpdateSummaryCounts()
        {
            int total = _allCards.Count;
            int normal = 0, lost = 0, disabled = 0;
            for (int i = 0; i < _allCards.Count; i++)
            {
                string st = _allCards[i].status;
                if (st == CardStatuses.Normal) normal++;
                else if (st == CardStatuses.Lost) lost++;
                else if (st == CardStatuses.Disabled) disabled++;
            }
            lblSummary.Text = string.Format("总注册卡：{0}   正常：{1}   挂失：{2}   禁用：{3}", total, normal, lost, disabled);
        }

        private void ApplyFilter()
        {
            string kw = tbSearch.Text.Trim().ToLower();
            string roleFilter = cbFilterRole.Text;
            string statusFilter = cbFilterStatus.Text;

            dgvCards.Rows.Clear();
            for (int i = 0; i < _allCards.Count; i++)
            {
                CampusCardRecord c = _allCards[i];
                if (roleFilter != "全部" && c.role != roleFilter) continue;
                if (statusFilter != "全部" && c.status != statusFilter) continue;

                if (!string.IsNullOrEmpty(kw))
                {
                    bool match = (c.cardnum != null && c.cardnum.ToLower().Contains(kw))
                        || (c.name != null && c.name.ToLower().Contains(kw))
                        || (c.stuid != null && c.stuid.ToLower().Contains(kw))
                        || (c.department != null && c.department.ToLower().Contains(kw));
                    if (!match) continue;
                }

                int rowIdx = dgvCards.Rows.Add(
                    c.cardnum, c.name, c.stuid, c.sex, c.role,
                    c.department, c.gateZone, c.status, c.validUntil, c.updatedAt);
                DataGridViewRow row = dgvCards.Rows[rowIdx];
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

        private void DgvCards_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvCards.SelectedRows.Count == 0) return;
            string cardNum = Convert.ToString(dgvCards.SelectedRows[0].Cells[0].Value);
            CampusCardRecord rec = JsonFormat.FindCard(cardNum);
            if (rec == null) return;

            tbEditCard.Text = rec.cardnum;
            tbEditName.Text = rec.name;
            tbEditStuId.Text = rec.stuid;
            SelectCombo(cbEditSex, rec.sex);
            SelectCombo(cbEditRole, rec.role);
            cbEditDept.Text = rec.department;
            SelectCombo(cbEditZone, rec.gateZone);
            SelectCombo(cbEditStatus, rec.status);
            tbEditValid.Text = rec.validUntil;
        }

        private static void SelectCombo(ComboBox cb, string val)
        {
            int idx = cb.Items.IndexOf(val);
            cb.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void BtnSaveEdit_Click(object sender, EventArgs e)
        {
            string cardNum = tbEditCard.Text.Trim();
            if (string.IsNullOrEmpty(cardNum))
            {
                MessageBox.Show("请先在表格中选中一条记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.IsNullOrEmpty(tbEditName.Text.Trim()) || string.IsNullOrEmpty(tbEditStuId.Text.Trim()))
            {
                MessageBox.Show("姓名和学号/工号不能为空。", "校验提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            CampusCardRecord rec = new CampusCardRecord
            {
                cardnum = cardNum,
                name = tbEditName.Text.Trim(),
                stuid = tbEditStuId.Text.Trim(),
                sex = cbEditSex.Text,
                role = cbEditRole.Text,
                department = string.IsNullOrEmpty(cbEditDept.Text.Trim()) ? CampusDepartments.All[0] : cbEditDept.Text.Trim(),
                gateZone = cbEditZone.Text,
                status = cbEditStatus.Text,
                validUntil = string.IsNullOrEmpty(tbEditValid.Text.Trim()) ? "长期有效" : tbEditValid.Text.Trim()
            };

            if (JsonFormat.UpsertCard(rec))
            {
                RefreshGrid();
                NotifyCardsChanged(string.Format("已更新人员档案：{0}（{1}）", rec.name, rec.cardnum));
            }
        }

        private void ChangeSelectedStatus(string newStatus)
        {
            string cardNum = tbEditCard.Text.Trim();
            if (string.IsNullOrEmpty(cardNum))
            {
                MessageBox.Show("请先选中一张门禁卡。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (JsonFormat.UpdateCardStatus(cardNum, newStatus))
            {
                RefreshGrid();
                NotifyCardsChanged(string.Format("卡号 {0} 状态已变更为【{1}】", cardNum, newStatus));
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            string cardNum = tbEditCard.Text.Trim();
            if (string.IsNullOrEmpty(cardNum))
            {
                MessageBox.Show("请先选中要删除的记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult res = MessageBox.Show(
                string.Format("确定要注销并删除卡号 {0}（{1}）吗？", cardNum, tbEditName.Text),
                "确认删除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (res != DialogResult.Yes) return;

            if (JsonFormat.DeleteCard(cardNum))
            {
                tbEditCard.Text = string.Empty;
                tbEditName.Text = string.Empty;
                tbEditStuId.Text = string.Empty;
                RefreshGrid();
                NotifyCardsChanged("已注销卡片：" + cardNum);
            }
        }

        private void BtnImportDemo_Click(object sender, EventArgs e)
        {
            int added = JsonFormat.ImportDemoCampusCards();
            RefreshGrid();
            string msg = added > 0
                ? string.Format("已导入 {0} 条校园演示测试卡（含学生、教师、挂失卡与禁用卡）。", added)
                : "校园演示卡已全部存在，未重复导入。";
            NotifyCardsChanged(msg);
            MessageBox.Show(msg, "导入完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV 文件 (*.csv)|*.csv";
                dlg.FileName = "校园门禁人员档案_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    JsonFormat.ExportCardsCsv(dlg.FileName, _allCards);
                    NotifyCardsChanged("已导出人员档案 CSV：" + dlg.FileName);
                    MessageBox.Show("导出成功！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void NotifyCardsChanged(string msg)
        {
            if (StatusMessage != null) StatusMessage(this, msg);
            if (CardsChanged != null) CardsChanged(this, EventArgs.Empty);
        }
    }
}
