using _125GateApp.Models;
using _125GateApp.Pages;
using _125GateApp.Services;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp
{
    public partial class Form125GateApp : Form
    {
        private GateProtocolService _protocol;
        private AppSettings _settings;

        private DeviceDebugPage _debugPage;
        private RegisterPage _registerPage;
        private GateMonitorPage _monitorPage;
        private CardManagementPage _managePage;
        private AccessLogsPage _logsPage;

        private bool _protocolExpanded = true;

        public Form125GateApp()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 兼容原 F-Table 宿主调用接口。
        /// </summary>
        public void Init_Com(string name, int baud)
        {
            if (_protocol == null || string.IsNullOrEmpty(name)) return;
            string err;
            if (_protocol.OpenPort(name, baud, out err))
            {
                if (_debugPage != null) _debugPage.LoadCurrentSettingsToUI();
                UpdateHeaderStatus();
            }
        }

        private void Form125GateApp_Load(object sender, EventArgs e)
        {
            JsonFormat.EnsureInitialized();
            _settings = JsonFormat.LoadSettings();
            _protocol = new GateProtocolService();

            WireProtocolEvents();
            InitializePages();
            InitializeHardwareConnection();
            UpdateHeaderStatus();
        }

        private void InitializePages()
        {
            _debugPage = new DeviceDebugPage(_protocol, _settings);
            _registerPage = new RegisterPage(_protocol);
            _monitorPage = new GateMonitorPage(_protocol, _settings);
            _managePage = new CardManagementPage();
            _logsPage = new AccessLogsPage();

            tabPageDevice.Controls.Add(_debugPage);
            tabPageRegister.Controls.Add(_registerPage);
            tabPageMonitor.Controls.Add(_monitorPage);
            tabPageManage.Controls.Add(_managePage);
            tabPageLogs.Controls.Add(_logsPage);

            _registerPage.CardsChanged += delegate
            {
                _managePage.RefreshGrid();
            };

            _managePage.CardsChanged += delegate
            {
                _registerPage.RefreshRecentList();
            };

            _monitorPage.LogsUpdated += delegate
            {
                _logsPage.RefreshData();
            };

            _debugPage.ConnectionChanged += delegate
            {
                UpdateHeaderStatus();
            };

            _debugPage.StatusMessage += delegate(object s, string msg) { tsLblMessage.Text = msg; };
            _registerPage.StatusMessage += delegate(object s, string msg) { tsLblMessage.Text = msg; };
            _monitorPage.StatusMessage += delegate(object s, string msg) { tsLblMessage.Text = msg; };
            _managePage.StatusMessage += delegate(object s, string msg) { tsLblMessage.Text = msg; };
            _logsPage.StatusMessage += delegate(object s, string msg) { tsLblMessage.Text = msg; };
        }

        private void WireProtocolEvents()
        {
            _protocol.FrameSent += delegate(object s, ProtocolFrameEventArgs args)
            {
                SafeUiInvoke(delegate
                {
                    AppendProtocolLine(tbSend, string.Format("[{0}] {1} -> {2}", DateTime.Now.ToString("HH:mm:ss"), args.Description, args.HexText));
                });
            };

            _protocol.FrameReceived += delegate(object s, ProtocolFrameEventArgs args)
            {
                SafeUiInvoke(delegate
                {
                    AppendProtocolLine(tbMsg, string.Format("[{0}] {1} <- {2}", DateTime.Now.ToString("HH:mm:ss"), args.Description, args.HexText));
                });
            };

            _protocol.CardReadCompleted += delegate(object s, CardReadEventArgs args)
            {
                SafeUiInvoke(delegate
                {
                    if (args.Source == CardReadSource.RegisterTab)
                    {
                        _registerPage.HandleCardRead(args);
                    }
                    else
                    {
                        _monitorPage.HandleCardRead(args);
                    }
                });
            };

            _protocol.MotorActionCompleted += delegate(object s, MotorResultEventArgs args)
            {
                SafeUiInvoke(delegate
                {
                    _monitorPage.HandleMotorAck(args);
                });
            };

            _protocol.AlarmActionCompleted += delegate(object s, AlarmResultEventArgs args)
            {
                SafeUiInvoke(delegate
                {
                    _monitorPage.HandleAlarmAck(args);
                });
            };

            _protocol.ConnectionStatusChanged += delegate
            {
                SafeUiInvoke(UpdateHeaderStatus);
            };
        }

        private void InitializeHardwareConnection()
        {
            ComConfig cfg = JsonFormat.LoadComConfig();
            string err;
            if (!_protocol.OpenPort(cfg.COM, cfg.BAUD, out err))
            {
                tsLblMessage.Text = "未连接到 " + cfg.COM + "，请在设备连接页选择串口并点击连接";
            }
            _debugPage.LoadCurrentSettingsToUI();
        }

        private void UpdateHeaderStatus()
        {
            if (_protocol == null) return;

            if (_protocol.IsPortOpen)
            {
                tsLblConn.Text = string.Format("串口已连接：{0} ({1})", _protocol.CurrentPortName, _protocol.CurrentBaudRate);
                tsLblConn.ForeColor = Color.DarkGreen;
            }
            else
            {
                tsLblConn.Text = "串口未连接";
                tsLblConn.ForeColor = Color.DarkOrange;
            }
        }

        private void btnToggleProtocol_Click(object sender, EventArgs e)
        {
            _protocolExpanded = !_protocolExpanded;
            panel2.Visible = _protocolExpanded;
            tsBtnToggleProtocol.Text = _protocolExpanded ? "隐藏协议区" : "显示协议区";
        }

        private void tabMain_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabMain.SelectedTab == tabPageManage)
            {
                _managePage.RefreshGrid();
            }
            else if (tabMain.SelectedTab == tabPageLogs)
            {
                _logsPage.RefreshData();
            }
            else if (tabMain.SelectedTab == tabPageMonitor)
            {
                _monitorPage.RefreshRecentLogs();
            }
            else if (tabMain.SelectedTab == tabPageRegister)
            {
                _registerPage.RefreshRecentList();
            }
        }

        private void SafeUiInvoke(MethodInvoker action)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch
            {
            }
        }

        private static void AppendProtocolLine(TextBox tb, string line)
        {
            if (tb.Lines.Length >= 200)
            {
                tb.Clear();
            }
            tb.AppendText(line + Environment.NewLine);
            tb.SelectionStart = tb.TextLength;
            tb.ScrollToCaret();
        }

        private void llSendClear_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            tbSend.Text = string.Empty;
        }

        private void llRecClear_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            tbMsg.Text = string.Empty;
        }

        private void Form125GateApp_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_monitorPage != null)
            {
                _monitorPage.StopPollingIfRunning();
            }
            if (_protocol != null)
            {
                _protocol.Dispose();
            }
        }
    }
}
