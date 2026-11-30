namespace _125GateApp
{
    partial class Form125GateApp
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        private void InitializeComponent()
        {
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tabPageDevice = new System.Windows.Forms.TabPage();
            this.tabPageRegister = new System.Windows.Forms.TabPage();
            this.tabPageMonitor = new System.Windows.Forms.TabPage();
            this.tabPageManage = new System.Windows.Forms.TabPage();
            this.tabPageLogs = new System.Windows.Forms.TabPage();

            this.panel2 = new System.Windows.Forms.Panel();
            this.tblProtocol = new System.Windows.Forms.TableLayoutPanel();
            this.pnlSendHeader = new System.Windows.Forms.Panel();
            this.label2 = new System.Windows.Forms.Label();
            this.llSendClear = new System.Windows.Forms.LinkLabel();
            this.tbSend = new System.Windows.Forms.TextBox();
            this.pnlRecHeader = new System.Windows.Forms.Panel();
            this.label5 = new System.Windows.Forms.Label();
            this.llRecClear = new System.Windows.Forms.LinkLabel();
            this.tbMsg = new System.Windows.Forms.TextBox();

            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.tsLblConn = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsLblMessage = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsBtnSwitchSim = new System.Windows.Forms.ToolStripButton();
            this.tsBtnToggleProtocol = new System.Windows.Forms.ToolStripButton();

            this.tabMain.SuspendLayout();
            this.panel2.SuspendLayout();
            this.tblProtocol.SuspendLayout();
            this.pnlSendHeader.SuspendLayout();
            this.pnlRecHeader.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();

            //
            // tabMain
            //
            this.tabMain.Controls.Add(this.tabPageDevice);
            this.tabMain.Controls.Add(this.tabPageRegister);
            this.tabMain.Controls.Add(this.tabPageMonitor);
            this.tabMain.Controls.Add(this.tabPageManage);
            this.tabMain.Controls.Add(this.tabPageLogs);
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.SelectedIndexChanged += new System.EventHandler(this.tabMain_SelectedIndexChanged);

            this.tabPageDevice.Name = "tabPageDevice";
            this.tabPageDevice.Text = "设备连接";
            this.tabPageDevice.BackColor = System.Drawing.Color.White;
            this.tabPageDevice.UseVisualStyleBackColor = false;

            this.tabPageRegister.Name = "tabPageRegister";
            this.tabPageRegister.Text = "卡片注册";
            this.tabPageRegister.BackColor = System.Drawing.Color.White;
            this.tabPageRegister.UseVisualStyleBackColor = false;

            this.tabPageMonitor.Name = "tabPageMonitor";
            this.tabPageMonitor.Text = "门禁验证";
            this.tabPageMonitor.BackColor = System.Drawing.Color.White;
            this.tabPageMonitor.UseVisualStyleBackColor = false;

            this.tabPageManage.Name = "tabPageManage";
            this.tabPageManage.Text = "用户管理";
            this.tabPageManage.BackColor = System.Drawing.Color.White;
            this.tabPageManage.UseVisualStyleBackColor = false;

            this.tabPageLogs.Name = "tabPageLogs";
            this.tabPageLogs.Text = "通行日志";
            this.tabPageLogs.BackColor = System.Drawing.Color.White;
            this.tabPageLogs.UseVisualStyleBackColor = false;

            //
            // panel2 (底部发送/接收通信协议)
            //
            this.panel2.Name = "panel2";
            this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel2.Height = 118;
            this.panel2.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.panel2.Controls.Add(this.tblProtocol);

            this.tblProtocol.Name = "tblProtocol";
            this.tblProtocol.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblProtocol.ColumnCount = 2;
            this.tblProtocol.RowCount = 2;
            this.tblProtocol.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tblProtocol.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tblProtocol.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.tblProtocol.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));

            this.pnlSendHeader.Name = "pnlSendHeader";
            this.pnlSendHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(2, 3);
            this.label2.Name = "label2";
            this.label2.Text = "发送通信协议";
            this.llSendClear.AutoSize = true;
            this.llSendClear.Dock = System.Windows.Forms.DockStyle.Right;
            this.llSendClear.Padding = new System.Windows.Forms.Padding(0, 3, 6, 0);
            this.llSendClear.Name = "llSendClear";
            this.llSendClear.Text = "清空";
            this.llSendClear.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.llSendClear_LinkClicked);
            this.pnlSendHeader.Controls.Add(this.label2);
            this.pnlSendHeader.Controls.Add(this.llSendClear);

            this.pnlRecHeader.Name = "pnlRecHeader";
            this.pnlRecHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(2, 3);
            this.label5.Name = "label5";
            this.label5.Text = "接收通信协议";
            this.llRecClear.AutoSize = true;
            this.llRecClear.Dock = System.Windows.Forms.DockStyle.Right;
            this.llRecClear.Padding = new System.Windows.Forms.Padding(0, 3, 4, 0);
            this.llRecClear.Name = "llRecClear";
            this.llRecClear.Text = "清空";
            this.llRecClear.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.llRecClear_LinkClicked);
            this.pnlRecHeader.Controls.Add(this.label5);
            this.pnlRecHeader.Controls.Add(this.llRecClear);

            this.tbSend.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tbSend.Font = new System.Drawing.Font("Consolas", 8.5F);
            this.tbSend.Multiline = true;
            this.tbSend.ReadOnly = true;
            this.tbSend.BackColor = System.Drawing.SystemColors.Window;
            this.tbSend.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbSend.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.tbSend.Name = "tbSend";

            this.tbMsg.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tbMsg.Font = new System.Drawing.Font("Consolas", 8.5F);
            this.tbMsg.Multiline = true;
            this.tbMsg.ReadOnly = true;
            this.tbMsg.BackColor = System.Drawing.SystemColors.Window;
            this.tbMsg.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbMsg.Margin = new System.Windows.Forms.Padding(6, 2, 0, 0);
            this.tbMsg.Name = "tbMsg";

            this.tblProtocol.Controls.Add(this.pnlSendHeader, 0, 0);
            this.tblProtocol.Controls.Add(this.pnlRecHeader, 1, 0);
            this.tblProtocol.Controls.Add(this.tbSend, 0, 1);
            this.tblProtocol.Controls.Add(this.tbMsg, 1, 1);

            //
            // statusStrip1 (底部原生状态栏)
            //
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.SizingGrip = false;
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.tsLblConn,
                this.tsLblMessage,
                this.tsBtnSwitchSim,
                this.tsBtnToggleProtocol
            });

            this.tsLblConn.Name = "tsLblConn";
            this.tsLblConn.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Right;
            this.tsLblConn.Padding = new System.Windows.Forms.Padding(4, 0, 8, 0);
            this.tsLblConn.Text = "正在初始化...";

            this.tsLblMessage.Name = "tsLblMessage";
            this.tsLblMessage.Spring = true;
            this.tsLblMessage.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.tsLblMessage.Text = "就绪";

            this.tsBtnSwitchSim.Name = "tsBtnSwitchSim";
            this.tsBtnSwitchSim.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.tsBtnSwitchSim.Text = "切换仿真模式";
            this.tsBtnSwitchSim.Click += new System.EventHandler(this.btnQuickSimToggle_Click);

            this.tsBtnToggleProtocol.Name = "tsBtnToggleProtocol";
            this.tsBtnToggleProtocol.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.tsBtnToggleProtocol.Text = "隐藏协议区";
            this.tsBtnToggleProtocol.Click += new System.EventHandler(this.btnToggleProtocol_Click);

            //
            // Form125GateApp
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular);
            this.ClientSize = new System.Drawing.Size(1060, 680);
            this.MinimumSize = new System.Drawing.Size(960, 600);
            this.Name = "Form125GateApp";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "125GateApp - 低频 RFID 门禁实验";

            this.Controls.Add(this.tabMain);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.statusStrip1);

            this.Load += new System.EventHandler(this.Form125GateApp_Load);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form125GateApp_FormClosing);

            this.tabMain.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.tblProtocol.ResumeLayout(false);
            this.tblProtocol.PerformLayout();
            this.pnlSendHeader.ResumeLayout(false);
            this.pnlSendHeader.PerformLayout();
            this.pnlRecHeader.ResumeLayout(false);
            this.pnlRecHeader.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tabPageDevice;
        private System.Windows.Forms.TabPage tabPageRegister;
        private System.Windows.Forms.TabPage tabPageMonitor;
        private System.Windows.Forms.TabPage tabPageManage;
        private System.Windows.Forms.TabPage tabPageLogs;

        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.TableLayoutPanel tblProtocol;
        private System.Windows.Forms.Panel pnlSendHeader;
        private System.Windows.Forms.Panel pnlRecHeader;
        private System.Windows.Forms.LinkLabel llRecClear;
        private System.Windows.Forms.LinkLabel llSendClear;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox tbSend;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox tbMsg;

        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel tsLblConn;
        private System.Windows.Forms.ToolStripStatusLabel tsLblMessage;
        private System.Windows.Forms.ToolStripButton tsBtnSwitchSim;
        private System.Windows.Forms.ToolStripButton tsBtnToggleProtocol;
    }
}
