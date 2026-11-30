namespace _125GateApp
{
    partial class Form125GateApp
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tpDevice = new System.Windows.Forms.TabPage();
            this.tpEnroll = new System.Windows.Forms.TabPage();
            this.tpVerify = new System.Windows.Forms.TabPage();
            this.tpUsersRecords = new System.Windows.Forms.TabPage();
            this.panel2 = new System.Windows.Forms.Panel();
            this.llRecClear = new System.Windows.Forms.LinkLabel();
            this.llSendClear = new System.Windows.Forms.LinkLabel();
            this.label5 = new System.Windows.Forms.Label();
            this.tbSend = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.tbMsg = new System.Windows.Forms.TextBox();
            this.statusStripMain = new System.Windows.Forms.StatusStrip();
            this.lblStatusPort = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblStatusHint = new System.Windows.Forms.ToolStripStatusLabel();
            this.tabMain.SuspendLayout();
            this.panel2.SuspendLayout();
            this.statusStripMain.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabMain
            // 
            this.tabMain.Controls.Add(this.tpDevice);
            this.tabMain.Controls.Add(this.tpEnroll);
            this.tabMain.Controls.Add(this.tpVerify);
            this.tabMain.Controls.Add(this.tpUsersRecords);
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Font = new System.Drawing.Font("微软雅黑", 9.5F, System.Drawing.FontStyle.Regular);
            this.tabMain.Location = new System.Drawing.Point(0, 0);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(904, 496);
            this.tabMain.TabIndex = 0;
            // 
            // tpDevice
            // 
            this.tpDevice.BackColor = System.Drawing.Color.White;
            this.tpDevice.ForeColor = System.Drawing.Color.Black;
            this.tpDevice.Location = new System.Drawing.Point(4, 26);
            this.tpDevice.Name = "tpDevice";
            this.tpDevice.Padding = new System.Windows.Forms.Padding(2);
            this.tpDevice.Size = new System.Drawing.Size(896, 466);
            this.tpDevice.TabIndex = 0;
            this.tpDevice.Text = "1. 设备与串口";
            // 
            // tpEnroll
            // 
            this.tpEnroll.BackColor = System.Drawing.Color.White;
            this.tpEnroll.ForeColor = System.Drawing.Color.Black;
            this.tpEnroll.Location = new System.Drawing.Point(4, 26);
            this.tpEnroll.Name = "tpEnroll";
            this.tpEnroll.Padding = new System.Windows.Forms.Padding(2);
            this.tpEnroll.Size = new System.Drawing.Size(896, 466);
            this.tpEnroll.TabIndex = 1;
            this.tpEnroll.Text = "2. 卡片注册";
            // 
            // tpVerify
            // 
            this.tpVerify.BackColor = System.Drawing.Color.White;
            this.tpVerify.ForeColor = System.Drawing.Color.Black;
            this.tpVerify.Location = new System.Drawing.Point(4, 26);
            this.tpVerify.Name = "tpVerify";
            this.tpVerify.Padding = new System.Windows.Forms.Padding(2);
            this.tpVerify.Size = new System.Drawing.Size(896, 466);
            this.tpVerify.TabIndex = 2;
            this.tpVerify.Text = "3. 门禁验证";
            // 
            // tpUsersRecords
            // 
            this.tpUsersRecords.BackColor = System.Drawing.Color.White;
            this.tpUsersRecords.ForeColor = System.Drawing.Color.Black;
            this.tpUsersRecords.Location = new System.Drawing.Point(4, 26);
            this.tpUsersRecords.Name = "tpUsersRecords";
            this.tpUsersRecords.Padding = new System.Windows.Forms.Padding(2);
            this.tpUsersRecords.Size = new System.Drawing.Size(896, 466);
            this.tpUsersRecords.TabIndex = 3;
            this.tpUsersRecords.Text = "4. 用户与记录";
            // 
            // panel2
            // 
            this.panel2.BackColor = System.Drawing.Color.FromArgb(248, 248, 248);
            this.panel2.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panel2.Controls.Add(this.llRecClear);
            this.panel2.Controls.Add(this.llSendClear);
            this.panel2.Controls.Add(this.label5);
            this.panel2.Controls.Add(this.tbSend);
            this.panel2.Controls.Add(this.label2);
            this.panel2.Controls.Add(this.tbMsg);
            this.panel2.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel2.Location = new System.Drawing.Point(0, 496);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(904, 108);
            this.panel2.TabIndex = 1;
            // 
            // llRecClear
            // 
            this.llRecClear.ActiveLinkColor = System.Drawing.Color.Black;
            this.llRecClear.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.llRecClear.AutoSize = true;
            this.llRecClear.LinkColor = System.Drawing.Color.Black;
            this.llRecClear.Location = new System.Drawing.Point(858, 76);
            this.llRecClear.Name = "llRecClear";
            this.llRecClear.Size = new System.Drawing.Size(32, 17);
            this.llRecClear.TabIndex = 5;
            this.llRecClear.TabStop = true;
            this.llRecClear.Text = "清空";
            this.llRecClear.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.llRecClear_LinkClicked);
            // 
            // llSendClear
            // 
            this.llSendClear.ActiveLinkColor = System.Drawing.Color.Black;
            this.llSendClear.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.llSendClear.AutoSize = true;
            this.llSendClear.LinkColor = System.Drawing.Color.Black;
            this.llSendClear.Location = new System.Drawing.Point(858, 18);
            this.llSendClear.Name = "llSendClear";
            this.llSendClear.Size = new System.Drawing.Size(32, 17);
            this.llSendClear.TabIndex = 4;
            this.llSendClear.TabStop = true;
            this.llSendClear.Text = "清空";
            this.llSendClear.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.llSendClear_LinkClicked);
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.ForeColor = System.Drawing.Color.Black;
            this.label5.Location = new System.Drawing.Point(10, 12);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(92, 17);
            this.label5.TabIndex = 0;
            this.label5.Text = "发送通信协议：";
            // 
            // tbSend
            // 
            this.tbSend.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tbSend.BackColor = System.Drawing.Color.White;
            this.tbSend.Font = new System.Drawing.Font("Consolas", 9F);
            this.tbSend.ForeColor = System.Drawing.Color.Black;
            this.tbSend.Location = new System.Drawing.Point(108, 9);
            this.tbSend.Multiline = true;
            this.tbSend.Name = "tbSend";
            this.tbSend.ReadOnly = true;
            this.tbSend.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbSend.Size = new System.Drawing.Size(742, 42);
            this.tbSend.TabIndex = 1;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.ForeColor = System.Drawing.Color.Black;
            this.label2.Location = new System.Drawing.Point(10, 62);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(92, 17);
            this.label2.TabIndex = 2;
            this.label2.Text = "接收通信协议：";
            // 
            // tbMsg
            // 
            this.tbMsg.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tbMsg.BackColor = System.Drawing.Color.White;
            this.tbMsg.Font = new System.Drawing.Font("Consolas", 9F);
            this.tbMsg.ForeColor = System.Drawing.Color.Black;
            this.tbMsg.Location = new System.Drawing.Point(108, 57);
            this.tbMsg.Multiline = true;
            this.tbMsg.Name = "tbMsg";
            this.tbMsg.ReadOnly = true;
            this.tbMsg.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbMsg.Size = new System.Drawing.Size(742, 42);
            this.tbMsg.TabIndex = 3;
            // 
            // statusStripMain
            // 
            this.statusStripMain.BackColor = System.Drawing.Color.FromArgb(242, 242, 242);
            this.statusStripMain.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblStatusPort,
            this.lblStatusHint});
            this.statusStripMain.Location = new System.Drawing.Point(0, 604);
            this.statusStripMain.Name = "statusStripMain";
            this.statusStripMain.Size = new System.Drawing.Size(904, 24);
            this.statusStripMain.SizingGrip = false;
            this.statusStripMain.TabIndex = 2;
            // 
            // lblStatusPort
            // 
            this.lblStatusPort.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Right;
            this.lblStatusPort.ForeColor = System.Drawing.Color.Black;
            this.lblStatusPort.Name = "lblStatusPort";
            this.lblStatusPort.Size = new System.Drawing.Size(210, 19);
            this.lblStatusPort.Text = "串口：未连接（仅支持真实硬件）";
            // 
            // lblStatusHint
            // 
            this.lblStatusHint.ForeColor = System.Drawing.Color.Black;
            this.lblStatusHint.Name = "lblStatusHint";
            this.lblStatusHint.Size = new System.Drawing.Size(679, 19);
            this.lblStatusHint.Spring = true;
            this.lblStatusHint.Text = "执行机构：步进电机（正转开门 / 反转关门） | 系统就绪";
            this.lblStatusHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // Form125GateApp
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(904, 628);
            this.Controls.Add(this.tabMain);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.statusStripMain);
            this.Font = new System.Drawing.Font("微软雅黑", 9F, System.Drawing.FontStyle.Regular);
            this.ForeColor = System.Drawing.Color.Black;
            this.MinimumSize = new System.Drawing.Size(900, 620);
            this.Name = "Form125GateApp";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "125K 低频 RFID 门禁与步进闸机控制系统";
            this.tabMain.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.statusStripMain.ResumeLayout(false);
            this.statusStripMain.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tpDevice;
        private System.Windows.Forms.TabPage tpEnroll;
        private System.Windows.Forms.TabPage tpVerify;
        private System.Windows.Forms.TabPage tpUsersRecords;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.LinkLabel llRecClear;
        private System.Windows.Forms.LinkLabel llSendClear;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox tbSend;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox tbMsg;
        private System.Windows.Forms.StatusStrip statusStripMain;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusPort;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusHint;
    }
}
