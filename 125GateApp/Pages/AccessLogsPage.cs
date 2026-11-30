using _125GateApp.Models;
using _125GateApp.Services;
using _125GateApp.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Pages
{
    public class AccessLogsPage : UserControl
    {
        private Label lblSummaryMain;
        private Label lblSummaryDetail;

        private DateTimePicker dtpStart;
        private DateTimePicker dtpEnd;
        private ComboBox cbFilterResult;
        private TextBox tbSearch;
        private DataGridView dgvLogs;

        private List<AccessLogEntry> _allLogs = new List<AccessLogEntry>();
        private List<AccessLogEntry> _filteredLogs = new List<AccessLogEntry>();

        public event StatusTextEventHandler StatusMessage;

        public AccessLogsPage()
        {
            InitializeLayout();
            RefreshData();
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
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.Controls.Add(root);

            // Row 0: 纯文字统计摘要
            GroupBox statsGroup = CreateSummaryGroup();
            statsGroup.Dock = DockStyle.Top;
            statsGroup.Margin = new Padding(0, 0, 0, 6);
            root.Controls.Add(statsGroup, 0, 0);

            // Row 1: 筛选工具条
            FlowLayoutPanel filterBar = CreateFilterBar();
            filterBar.Dock = DockStyle.Top;
            filterBar.Margin = new Padding(0, 0, 0, 6);
            root.Controls.Add(filterBar, 0, 1);

            // Row 2: 历史日志表
            dgvLogs = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(dgvLogs);
            dgvLogs.Columns.Add("timestamp", "时间");
            dgvLogs.Columns.Add("cardnum", "卡号");
            dgvLogs.Columns.Add("name", "姓名");
            dgvLogs.Columns.Add("stuid", "学号/工号");
            dgvLogs.Columns.Add("role", "身份");
            dgvLogs.Columns.Add("department", "院系/位置");
            dgvLogs.Columns.Add("eventType", "事件类型");
            dgvLogs.Columns.Add("result", "判定结果");
            dgvLogs.Columns.Add("source", "触发来源");
            dgvLogs.Columns.Add("detail", "详情");
            root.Controls.Add(dgvLogs, 0, 2);
        }

        private GroupBox CreateSummaryGroup()
        {
            GroupBox gb = new GroupBox();
            gb.Text = "通行统计汇总";
            gb.AutoSize = true;
            gb.Padding = new Padding(8, 4, 8, 6);

            TableLayoutPanel tbl = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2 };

            lblSummaryMain = new Label
            {
                Text = "今日刷卡：0   累计事件：0   合法放行：0   异常拦截：0   通过率：100.0%",
                Font = UiHelper.BoldFont,
                AutoSize = true,
                Margin = new Padding(2, 2, 2, 2)
            };

            lblSummaryDetail = new Label
            {
                Text = "事件分布：合法通行 0 | 未注册拦截 0 | 挂失/禁用/过期/越区 0 | 手动/自动控制 0",
                ForeColor = SystemColors.GrayText,
                AutoSize = true,
                Margin = new Padding(2, 2, 2, 0)
            };

            tbl.Controls.Add(lblSummaryMain, 0, 0);
            tbl.Controls.Add(lblSummaryDetail, 0, 1);
            gb.Controls.Add(tbl);
            return gb;
        }

        private FlowLayoutPanel CreateFilterBar()
        {
            FlowLayoutPanel flow = new FlowLayoutPanel { AutoSize = true, WrapContents = true };

            Label lblDate = new Label { Text = "日期:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) };
            dtpStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 98, Value = DateTime.Today.AddDays(-7) };
            Label lblTo = new Label { Text = "至", AutoSize = true, Margin = new Padding(2, 6, 2, 0) };
            dtpEnd = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 98, Value = DateTime.Today };

            Label lblRes = new Label { Text = "结果:", AutoSize = true, Margin = new Padding(6, 6, 3, 0) };
            cbFilterResult = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 96 };
            cbFilterResult.Items.AddRange(new object[] { "全部", "允许通行", "拒绝并报警", "设备动作" });
            cbFilterResult.SelectedIndex = 0;

            Label lblKw = new Label { Text = "关键词:", AutoSize = true, Margin = new Padding(6, 6, 3, 0) };
            tbSearch = new TextBox { Width = 112 };

            Button btnQuery = new Button { Text = "筛选", AutoSize = true, UseVisualStyleBackColor = true };
            btnQuery.Click += delegate { ApplyFilter(); };

            Button btnReset = new Button { Text = "重置", AutoSize = true, UseVisualStyleBackColor = true };
            btnReset.Click += delegate
            {
                dtpStart.Value = DateTime.Today.AddDays(-7);
                dtpEnd.Value = DateTime.Today;
                cbFilterResult.SelectedIndex = 0;
                tbSearch.Text = string.Empty;
                RefreshData();
            };

            Button btnExport = new Button { Text = "导出 CSV", AutoSize = true, UseVisualStyleBackColor = true };
            btnExport.Click += BtnExport_Click;

            Button btnClear = new Button { Text = "清空日志", AutoSize = true, UseVisualStyleBackColor = true };
            btnClear.Click += BtnClear_Click;

            flow.Controls.AddRange(new Control[]
            {
                lblDate, dtpStart, lblTo, dtpEnd, lblRes, cbFilterResult,
                lblKw, tbSearch, btnQuery, btnReset, btnExport, btnClear
            });
            return flow;
        }

        public void RefreshData()
        {
            _allLogs = JsonFormat.LoadLogs();
            UpdateSummary();
            ApplyFilter();
        }

        private void UpdateSummary()
        {
            string todayPrefix = DateTime.Now.ToString("yyyy-MM-dd");
            int todaySwipes = 0;
            int total = _allLogs.Count;
            int grants = 0;
            int denies = 0;
            int passCnt = 0, unregCnt = 0, statusBlockCnt = 0, ctrlCnt = 0;

            for (int i = 0; i < _allLogs.Count; i++)
            {
                AccessLogEntry log = _allLogs[i];
                if (log.result == "允许通行")
                {
                    grants++;
                    if (log.timestamp != null && log.timestamp.StartsWith(todayPrefix)) todaySwipes++;
                }
                else if (log.result == "拒绝并报警")
                {
                    denies++;
                    if (log.timestamp != null && log.timestamp.StartsWith(todayPrefix)) todaySwipes++;
                }

                if (log.eventType == "合法通行") passCnt++;
                else if (log.eventType == "未注册拦截") unregCnt++;
                else if (log.result == "拒绝并报警") statusBlockCnt++;
                else ctrlCnt++;
            }

            int swipeTotal = grants + denies;
            double rate = swipeTotal > 0 ? (grants * 100.0 / swipeTotal) : 100.0;

            lblSummaryMain.Text = string.Format(
                "今日刷卡：{0}   累计事件：{1}   合法放行：{2}   异常拦截：{3}   通过率：{4:0.0}%",
                todaySwipes, total, grants, denies, rate);
            lblSummaryDetail.Text = string.Format(
                "事件分布：合法通行 {0} | 未注册拦截 {1} | 挂失/禁用/过期/越区 {2} | 手动/自动控制 {3}",
                passCnt, unregCnt, statusBlockCnt, ctrlCnt);
        }

        private void ApplyFilter()
        {
            DateTime start = dtpStart.Value.Date;
            DateTime end = dtpEnd.Value.Date.AddDays(1).AddSeconds(-1);
            string resFilter = cbFilterResult.Text;
            string kw = tbSearch.Text.Trim().ToLower();

            _filteredLogs.Clear();
            dgvLogs.Rows.Clear();

            for (int i = 0; i < _allLogs.Count; i++)
            {
                AccessLogEntry log = _allLogs[i];
                DateTime ts;
                if (DateTime.TryParse(log.timestamp, out ts))
                {
                    if (ts < start || ts > end) continue;
                }
                if (resFilter != "全部" && log.result != resFilter) continue;

                if (!string.IsNullOrEmpty(kw))
                {
                    bool hit = (log.cardnum != null && log.cardnum.ToLower().Contains(kw))
                        || (log.name != null && log.name.ToLower().Contains(kw))
                        || (log.stuid != null && log.stuid.ToLower().Contains(kw))
                        || (log.eventType != null && log.eventType.ToLower().Contains(kw));
                    if (!hit) continue;
                }

                _filteredLogs.Add(log);
                int idx = dgvLogs.Rows.Add(
                    log.timestamp, log.cardnum, log.name, log.stuid,
                    log.role, log.department, log.eventType, log.result, log.source, log.detail);
                DataGridViewRow row = dgvLogs.Rows[idx];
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

        private void BtnExport_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV 报表 (*.csv)|*.csv";
                dlg.FileName = "校园门禁通行日志_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    JsonFormat.ExportLogsCsv(dlg.FileName, _filteredLogs);
                    if (StatusMessage != null) StatusMessage(this, "已导出通行报表：" + dlg.FileName);
                    MessageBox.Show("导出通行报表成功！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            DialogResult res = MessageBox.Show("确定要清空全部历史通行日志吗？", "确认清空", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (res != DialogResult.Yes) return;

            JsonFormat.ClearLogs();
            RefreshData();
            if (StatusMessage != null) StatusMessage(this, "历史通行日志已清空");
        }
    }
}
