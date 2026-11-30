using _125GateApp.Data;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Tabs
{
    /// <summary>
    /// 页面4：用户与记录（双子页设计：人员台账维护 + 通行流水查询与导出）。
    /// </summary>
    public class TabUserAndRecords : UserControl
    {
        private List<CardOwner> _allOwners = new List<CardOwner>();
        private List<CardOwner> _filteredOwners = new List<CardOwner>();
        private List<GateRecord> _allRecords = new List<GateRecord>();
        private List<GateRecord> _filteredRecords = new List<GateRecord>();

        private TextBox _txtOwnerKw;
        private ComboBox _cbOwnerState;
        private DataGridView _dgvOwners;
        private Label _lblOwnerSummary;

        private TextBox _txtRecKw;
        private ComboBox _cbRecType;
        private DataGridView _dgvRecords;
        private Label _lblRecSummary;

        public event EventHandler<CardOwnerEventArgs> EditOwnerRequested;
        public event EventHandler OwnersUpdated;
        public event EventHandler RecordsCleared;

        public TabUserAndRecords()
        {
            BuildLayout();
        }

        public void ReloadAll()
        {
            ReloadOwners();
            ReloadRecords();
        }

        public void ReloadOwners()
        {
            _allOwners = DoorStorage.LoadOwners();
            ApplyOwnerFilter();
        }

        public void ReloadRecords()
        {
            _allRecords = DoorStorage.LoadRecords();
            ApplyRecordFilter();
        }

        private void BuildLayout()
        {
            Size = new Size(896, 466);
            BackColor = Color.White;
            ForeColor = Color.Black;
            Font = PlainStyle.UiFont;

            TabControl subTab = new TabControl
            {
                Size = new Size(896, 466),
                Dock = DockStyle.Fill,
                Appearance = TabAppearance.Normal
            };

            TabPage tpOwners = new TabPage("人员台账管理")
            {
                Size = new Size(888, 438),
                BackColor = Color.White,
                ForeColor = Color.Black,
                UseVisualStyleBackColor = false
            };
            TabPage tpRecords = new TabPage("通行流水记录")
            {
                Size = new Size(888, 438),
                BackColor = Color.White,
                ForeColor = Color.Black,
                UseVisualStyleBackColor = false
            };

            BuildOwnersPage(tpOwners);
            BuildRecordsPage(tpRecords);

            subTab.TabPages.Add(tpOwners);
            subTab.TabPages.Add(tpRecords);
            Controls.Add(subTab);
        }

        private void BuildOwnersPage(TabPage page)
        {
            Label lblKw = new Label { Text = "关键字：", Location = new Point(12, 16), AutoSize = true };
            _txtOwnerKw = new TextBox { Location = new Point(68, 12), Size = new Size(185, 24) };
            _txtOwnerKw.TextChanged += delegate { ApplyOwnerFilter(); };

            Label lblState = new Label { Text = "权限状态：", Location = new Point(268, 16), AutoSize = true };
            _cbOwnerState = new ComboBox { Location = new Point(338, 12), Size = new Size(100, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cbOwnerState.Items.AddRange(new object[] { "全部", "仅启用", "仅停用" });
            _cbOwnerState.SelectedIndex = 0;
            _cbOwnerState.SelectedIndexChanged += delegate { ApplyOwnerFilter(); };

            Button btnRefresh = PlainStyle.CreateButton("刷新列表", 452, 11, 86, 26);
            btnRefresh.Click += delegate { ReloadOwners(); };

            _dgvOwners = new DataGridView
            {
                Location = new Point(12, 46),
                Size = new Size(824, 336),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            PlainStyle.ApplyPlainGrid(_dgvOwners);
            _dgvOwners.Columns.Add("oCard", "卡号");
            _dgvOwners.Columns.Add("oName", "姓名");
            _dgvOwners.Columns.Add("oStu", "学号/工号");
            _dgvOwners.Columns.Add("oSex", "性别");
            _dgvOwners.Columns.Add("oDept", "部门/身份");
            _dgvOwners.Columns.Add("oState", "状态");
            _dgvOwners.Columns.Add("oNote", "备注");
            _dgvOwners.Columns[3].FillWeight = 45;
            _dgvOwners.Columns[5].FillWeight = 55;
            _dgvOwners.CellDoubleClick += delegate { EditSelectedOwner(); };

            _lblOwnerSummary = new Label
            {
                Text = "共 0 人",
                Location = new Point(12, 396),
                Size = new Size(280, 24),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Button btnEdit = PlainStyle.CreateButton("编辑选中", 412, 392, 92, 28);
            btnEdit.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnEdit.Click += delegate { EditSelectedOwner(); };

            Button btnToggle = PlainStyle.CreateButton("启用 / 停用", 512, 392, 96, 28);
            btnToggle.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnToggle.Click += OnToggleOwnerClick;

            Button btnDelete = PlainStyle.CreateButton("删除选中", 616, 392, 92, 28);
            btnDelete.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnDelete.Click += OnDeleteOwnerClick;

            Button btnExport = PlainStyle.CreateButton("导出台账 CSV", 716, 392, 120, 28);
            btnExport.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnExport.Click += OnExportOwnersClick;

            page.Controls.AddRange(new Control[] {
                lblKw, _txtOwnerKw, lblState, _cbOwnerState, btnRefresh,
                _dgvOwners, _lblOwnerSummary,
                btnEdit, btnToggle, btnDelete, btnExport
            });
        }

        private void BuildRecordsPage(TabPage page)
        {
            Label lblKw = new Label { Text = "关键字：", Location = new Point(12, 16), AutoSize = true };
            _txtRecKw = new TextBox { Location = new Point(68, 12), Size = new Size(185, 24) };
            _txtRecKw.TextChanged += delegate { ApplyRecordFilter(); };

            Label lblType = new Label { Text = "筛选条件：", Location = new Point(268, 16), AutoSize = true };
            _cbRecType = new ComboBox { Location = new Point(338, 12), Size = new Size(125, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cbRecType.Items.AddRange(new object[] { "全部流水", "允许通过", "拒绝通行", "进门记录", "出门记录", "门控操作" });
            _cbRecType.SelectedIndex = 0;
            _cbRecType.SelectedIndexChanged += delegate { ApplyRecordFilter(); };

            Button btnRefresh = PlainStyle.CreateButton("刷新流水", 476, 11, 86, 26);
            btnRefresh.Click += delegate { ReloadRecords(); };

            _dgvRecords = new DataGridView
            {
                Location = new Point(12, 46),
                Size = new Size(824, 336),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            PlainStyle.ApplyPlainGrid(_dgvRecords);
            _dgvRecords.Columns.Add("rTime", "时间");
            _dgvRecords.Columns.Add("rCard", "卡号");
            _dgvRecords.Columns.Add("rName", "姓名");
            _dgvRecords.Columns.Add("rStu", "学号/工号");
            _dgvRecords.Columns.Add("rDir", "方向");
            _dgvRecords.Columns.Add("rRes", "判定结果");
            _dgvRecords.Columns.Add("rNote", "说明");
            _dgvRecords.Columns[0].FillWeight = 125;
            _dgvRecords.Columns[4].FillWeight = 55;
            _dgvRecords.Columns[5].FillWeight = 78;

            _lblRecSummary = new Label
            {
                Text = "共 0 条 | 通过 0 次 | 拒绝 0 次",
                Location = new Point(12, 396),
                Size = new Size(420, 24),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Button btnExport = PlainStyle.CreateButton("导出流水 CSV", 590, 392, 120, 28);
            btnExport.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnExport.Click += OnExportRecordsClick;

            Button btnClear = PlainStyle.CreateButton("清空全部流水", 718, 392, 118, 28);
            btnClear.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClear.Click += OnClearRecordsClick;

            page.Controls.AddRange(new Control[] {
                lblKw, _txtRecKw, lblType, _cbRecType, btnRefresh,
                _dgvRecords, _lblRecSummary,
                btnExport, btnClear
            });
        }

        private void ApplyOwnerFilter()
        {
            string kw = _txtOwnerKw.Text.Trim().ToLowerInvariant();
            string st = _cbOwnerState.Text;
            _filteredOwners.Clear();
            _dgvOwners.Rows.Clear();

            int enabledCnt = 0;
            for (int i = 0; i < _allOwners.Count; i++)
            {
                CardOwner o = _allOwners[i];
                if (o.enabled) enabledCnt++;

                if (st == "仅启用" && !o.enabled) continue;
                if (st == "仅停用" && o.enabled) continue;

                if (!string.IsNullOrEmpty(kw))
                {
                    string hay = string.Format("{0} {1} {2} {3} {4}",
                        o.cardnum, o.name, o.stuid, o.dept, o.remark).ToLowerInvariant();
                    if (!hay.Contains(kw)) continue;
                }

                _filteredOwners.Add(o);
                _dgvOwners.Rows.Add(o.cardnum, o.name, o.stuid, o.sex, o.dept, o.enabled ? "启用" : "停用", o.remark);
            }

            _lblOwnerSummary.Text = string.Format("共 {0} 人 | 启用 {1} 人 | 停用 {2} 人（当前显示 {3} 条）",
                _allOwners.Count, enabledCnt, _allOwners.Count - enabledCnt, _filteredOwners.Count);
        }

        private void ApplyRecordFilter()
        {
            string kw = _txtRecKw.Text.Trim().ToLowerInvariant();
            string tp = _cbRecType.Text;
            _filteredRecords.Clear();
            _dgvRecords.Rows.Clear();

            int passCnt = 0;
            int denyCnt = 0;
            for (int i = 0; i < _allRecords.Count; i++)
            {
                GateRecord r = _allRecords[i];
                if (r.result == "允许通过") passCnt++;
                else if (r.result == "拒绝通行") denyCnt++;

                if (tp == "允许通过" && r.result != "允许通过") continue;
                if (tp == "拒绝通行" && r.result != "拒绝通行") continue;
                if (tp == "进门记录" && r.direction != "进门") continue;
                if (tp == "出门记录" && r.direction != "出门") continue;
                if (tp == "门控操作" && r.result != "自动关门" && r.result != "手动开门" && r.result != "手动关门") continue;

                if (!string.IsNullOrEmpty(kw))
                {
                    string hay = string.Format("{0} {1} {2} {3} {4} {5}",
                        r.time, r.cardnum, r.name, r.stuid, r.result, r.note).ToLowerInvariant();
                    if (!hay.Contains(kw)) continue;
                }

                _filteredRecords.Add(r);
                _dgvRecords.Rows.Add(r.time, r.cardnum, r.name, r.stuid, r.direction, r.result, r.note);
            }

            _lblRecSummary.Text = string.Format("总计 {0} 条 | 通过 {1} 次 | 拒绝 {2} 次（显示 {3} 条）",
                _allRecords.Count, passCnt, denyCnt, _filteredRecords.Count);
        }

        private CardOwner SelectedOwner()
        {
            if (_dgvOwners.SelectedRows.Count == 0) return null;
            int idx = _dgvOwners.SelectedRows[0].Index;
            if (idx < 0 || idx >= _filteredOwners.Count) return null;
            return _filteredOwners[idx];
        }

        private void EditSelectedOwner()
        {
            CardOwner owner = SelectedOwner();
            if (owner == null)
            {
                MessageBox.Show("请先选中一位持卡人。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (EditOwnerRequested != null)
            {
                EditOwnerRequested(this, new CardOwnerEventArgs { Owner = owner });
            }
        }

        private void OnToggleOwnerClick(object sender, EventArgs e)
        {
            CardOwner owner = SelectedOwner();
            if (owner == null)
            {
                MessageBox.Show("请先选中需要切换状态的持卡人。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            owner.enabled = !owner.enabled;
            if (DoorStorage.UpsertOwner(owner))
            {
                ReloadOwners();
                if (OwnersUpdated != null) OwnersUpdated(this, EventArgs.Empty);
            }
        }

        private void OnDeleteOwnerClick(object sender, EventArgs e)
        {
            CardOwner owner = SelectedOwner();
            if (owner == null)
            {
                MessageBox.Show("请先选中需要删除的持卡人。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult res = MessageBox.Show(
                string.Format("确定永久删除 {0}（卡号：{1}）吗？", owner.name, owner.cardnum),
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (res != DialogResult.Yes) return;

            if (DoorStorage.RemoveOwner(owner.cardnum))
            {
                ReloadOwners();
                if (OwnersUpdated != null) OwnersUpdated(this, EventArgs.Empty);
            }
        }

        private void OnExportOwnersClick(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV 文件 (*.csv)|*.csv";
                sfd.FileName = string.Format("门禁人员台账_{0}.csv", DateTime.Now.ToString("yyyyMMdd_HHmm"));
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    if (DoorStorage.ExportOwnersCsv(sfd.FileName, _filteredOwners))
                    {
                        MessageBox.Show("人员台账导出成功。", "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("导出失败，请确认文件未被其他程序占用。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnExportRecordsClick(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV 文件 (*.csv)|*.csv";
                sfd.FileName = string.Format("门禁通行流水_{0}.csv", DateTime.Now.ToString("yyyyMMdd_HHmm"));
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    if (DoorStorage.ExportRecordsCsv(sfd.FileName, _filteredRecords))
                    {
                        MessageBox.Show("通行流水导出成功。", "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("导出失败，请确认文件未被其他程序占用。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnClearRecordsClick(object sender, EventArgs e)
        {
            if (_allRecords.Count == 0) return;
            DialogResult res = MessageBox.Show("确认清空全部历史通行流水吗？此操作不可撤销。",
                "清空确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (res != DialogResult.Yes) return;

            if (DoorStorage.ClearRecords())
            {
                ReloadRecords();
                if (RecordsCleared != null) RecordsCleared(this, EventArgs.Empty);
            }
        }
    }

    public class CardOwnerEventArgs : EventArgs
    {
        public CardOwner Owner { get; set; }
    }
}
