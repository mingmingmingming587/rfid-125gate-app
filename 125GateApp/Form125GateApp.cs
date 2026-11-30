using _125GateApp.Data;
using _125GateApp.Hardware;
using _125GateApp.Tabs;
using System;
using System.Windows.Forms;

namespace _125GateApp
{
    /// <summary>
    /// 主窗体：极简黑白原生风格 4 页结构（设备与串口、卡片注册、门禁验证、用户与记录）。
    /// </summary>
    public partial class Form125GateApp : Form
    {
        private readonly PortTransport _transport;
        private readonly DeviceFrameProtocol _protocol;

        private TabDeviceControl _tabDevice;
        private TabCardEnroll _tabEnroll;
        private TabGateVerify _tabVerify;
        private TabUserAndRecords _tabUsersRecords;

        public Form125GateApp()
        {
            InitializeComponent();
            DoorStorage.EnsureStorageFiles();

            _transport = new PortTransport();
            _protocol = new DeviceFrameProtocol(_transport);

            MountFourTabs();
            WireEvents();
        }

        private void MountFourTabs()
        {
            _tabDevice = new TabDeviceControl { Dock = DockStyle.Fill };
            _tabEnroll = new TabCardEnroll { Dock = DockStyle.Fill };
            _tabVerify = new TabGateVerify { Dock = DockStyle.Fill };
            _tabUsersRecords = new TabUserAndRecords { Dock = DockStyle.Fill };

            _tabDevice.BindServices(_transport, _protocol);
            _tabEnroll.BindServices(_transport, _protocol);
            _tabVerify.BindServices(_transport, _protocol);
            _tabUsersRecords.ReloadAll();

            tpDevice.Controls.Add(_tabDevice);
            tpEnroll.Controls.Add(_tabEnroll);
            tpVerify.Controls.Add(_tabVerify);
            tpUsersRecords.Controls.Add(_tabUsersRecords);
        }

        private void WireEvents()
        {
            _transport.FrameTraced += OnFrameTraced;
            _transport.StateChanged += OnPortStateChanged;
            _protocol.CardArrived += OnCardArrived;
            _protocol.ReplyArrived += OnHardwareReply;

            _tabDevice.OptionsUpdated += delegate
            {
                _tabVerify.SyncOptions();
                lblStatusHint.Text = "门禁运行参数已更新并生效";
            };

            _tabEnroll.BeforeHardwareRead += delegate
            {
                _tabVerify.PausePolling();
            };

            _tabEnroll.OwnersChanged += delegate
            {
                _tabUsersRecords.ReloadOwners();
                lblStatusHint.Text = "人员卡片台账已同步更新";
            };

            _tabVerify.RecordsChanged += delegate
            {
                _tabUsersRecords.ReloadRecords();
            };

            _tabUsersRecords.RecordsCleared += delegate
            {
                _tabVerify.RefreshRecentRecords();
            };

            _tabUsersRecords.EditOwnerRequested += delegate(object s, CardOwnerEventArgs args)
            {
                if (args != null && args.Owner != null)
                {
                    _tabEnroll.LoadOwnerForEdit(args.Owner);
                    tabMain.SelectedTab = tpEnroll;
                }
            };

            tabMain.SelectedIndexChanged += delegate
            {
                if (tabMain.SelectedTab != tpVerify)
                {
                    _tabVerify.PausePolling();
                }
                if (tabMain.SelectedTab == tpUsersRecords)
                {
                    _tabUsersRecords.ReloadAll();
                }
            };

            FormClosing += OnFormClosingHandler;
        }

        private void OnFrameTraced(object sender, FrameTraceEventArgs e)
        {
            if (e == null) return;
            SafeInvoke(delegate
            {
                TextBox box = e.IsOutgoing ? tbSend : tbMsg;
                if (box.TextLength > 6000)
                {
                    box.Clear();
                }
                string prefix = string.IsNullOrEmpty(e.Tag) ? string.Empty : string.Format("[{0}] ", e.Tag);
                string line = string.Format("{0} {1}{2}", DateTime.Now.ToString("HH:mm:ss"), prefix, e.HexString);
                if (box.TextLength > 0)
                {
                    box.AppendText(Environment.NewLine);
                }
                box.AppendText(line);
            });
        }

        private void OnPortStateChanged(object sender, PortStateEventArgs e)
        {
            if (e == null) return;
            SafeInvoke(delegate
            {
                _tabDevice.ApplyPortState(e.Connected, e.StatusText);
                _tabVerify.OnPortStateChanged(e.Connected);
                lblStatusPort.Text = "串口：" + e.StatusText;
                lblStatusHint.Text = e.Connected
                    ? "真实硬件串口已就绪 | 执行机构：步进电机（020B）"
                    : "串口已断开 | 请在[1. 设备与串口]重新连接";
            });
        }

        private void OnCardArrived(object sender, CardArrivedEventArgs e)
        {
            if (e == null) return;
            SafeInvoke(delegate
            {
                if (string.Equals(e.Caller, "ENROLL", StringComparison.OrdinalIgnoreCase))
                {
                    _tabEnroll.HandleCardArrived(e);
                }
                else
                {
                    _tabVerify.HandleCardArrived(e);
                }
            });
        }

        private void OnHardwareReply(object sender, HardwareReplyEventArgs e)
        {
            if (e == null) return;
            SafeInvoke(delegate
            {
                _tabDevice.ShowHardwareReply(e);
                lblStatusHint.Text = e.Detail;
            });
        }

        private void SafeInvoke(MethodInvoker action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);
                }
                catch
                {
                }
            }
            else
            {
                action();
            }
        }

        private void OnFormClosingHandler(object sender, FormClosingEventArgs e)
        {
            _tabVerify.PausePolling();
            _transport.FrameTraced -= OnFrameTraced;
            _transport.StateChanged -= OnPortStateChanged;
            _protocol.CardArrived -= OnCardArrived;
            _protocol.ReplyArrived -= OnHardwareReply;
            _transport.Dispose();
        }

        private void llSendClear_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            tbSend.Clear();
        }

        private void llRecClear_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            tbMsg.Clear();
        }
    }
}
