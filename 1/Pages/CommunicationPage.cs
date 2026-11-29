using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using _1.Helper;

namespace _1.Pages
{
    /// <summary>
    /// 通讯页面：TCP 服务端 / 串口 / HTTP / PLC / TCP 客户端 / Modbus 六个页签的收发与调试。
    /// </summary>
    public partial class CommunicationPage : UserControl
    {
        #region 常量与字段
        /// <summary>单个日志窗口最大行数，超出后裁剪一半，避免 RichTextBox 无限膨胀</summary>
        private const int LogMaxLine = 2000;

        /// <summary>连接超时（毫秒）</summary>
        private const int ConnectTimeoutMs = 5000;

        private static readonly Color ColorSend = Color.FromArgb(0, 102, 204);   // 发送：蓝
        private static readonly Color ColorRecv = Color.FromArgb(0, 128, 64);    // 接收：绿
        private static readonly Color ColorError = Color.FromArgb(192, 32, 32);  // 异常：红
        private static readonly Color ColorInfo = Color.FromArgb(96, 96, 96);    // 普通：灰

        // 各通道运行状态，仅用于界面防呆，真实状态以 Helper 为准
        private bool _tcpServerRunning;
        private bool _tcpClientConnected;
        private bool _serialOpen;
        private bool _plcConnected;
        private bool _loaded;

        private HttpCommHelper _http;
        #endregion

        public CommunicationPage()
        {
            InitializeComponent();

            InitContextMenu();
            InitReadOnlyPanel();
            InitModbusGrid();
            BindEvents();
        }

        #region 事件绑定
        private void BindEvents()
        {
            this.Load += CommunicationPage_Load;
            this.Disposed += CommunicationPage_Disposed;

            // TCP 服务端
            TCPStartbutton10.Click += (s, e) => RunSafe(StartTcpServer, "启动Tcp服务");
            TCPSettbutton5.Click += (s, e) => RunSafe(StopTcpServer, "停止Tcp服务");
            TCPSavebutton4.Click += (s, e) => RunSafe(SaveTcpServerConfig, "保存Tcp服务配置");
            TCPSendbutton6.Click += (s, e) => RunSafe(SendTcpServerMsg, "Tcp服务发送");

            // 串口
            SerialPortbutton1.Click += (s, e) => RunSafe(SaveSerialConfig, "保存串口配置");
            SerialPortbutton2.Click += (s, e) => RunSafe(ToggleSerialPort, "串口开关");
            StartSerialProtbutton1.Click += (s, e) => RunSafe(RefreshSerialPorts, "刷新串口列表");
            SerialPortSendbutton3.Click += (s, e) => RunSafe(SendSerialMsg, "串口发送");

            // Http
            HttpsCentcebutton7.Click += (s, e) => RunSafe(TestHttpConnect, "Http测试连接");
            HttpsSendbutton8.Click += (s, e) => RunSafe(SendHttpMsg, "Http发送");

            // PLC
            PLCCentcebutton9.Click += (s, e) => RunSafe(ConnectPlc, "PLC连接");
            PLCstopbutton10.Click += (s, e) => RunSafe(DisconnectPlc, "PLC断开");
            PICReadbutton11.Click += (s, e) => RunSafe(ReadPlcDb, "PLC读取");
            PLCWritebutton12.Click += (s, e) => RunSafe(WritePlcDb, "PLC写入");

            // TCP 客户端
            StartTCPClient.Click += (s, e) => RunSafe(ConnectTcpClient, "TcpClient连接");
            TCPClientSetting.Click += (s, e) => RunSafe(DisconnectTcpClient, "TcpClient断开");
            TCPClientSave.Click += (s, e) => RunSafe(SaveTcpClientConfig, "保存TcpClient配置");
            SendTCPClientbutton11.Click += (s, e) => RunSafe(SendTcpClientMsg, "TcpClient发送");

            // Modbus
            btnModbusConnect.Click += (s, e) => RunSafe(ConnectModbus, "Modbus连接");
            btnModbusDisconnect.Click += (s, e) => RunSafe(DisconnectModbus, "Modbus断开");
            btnReadHolding.Click += (s, e) => RunSafe(ReadModbusHolding, "Modbus读保持寄存器");
            btnReadInput.Click += (s, e) => RunSafe(ReadModbusInput, "Modbus读输入寄存器");
            btnReadCoil.Click += (s, e) => RunSafe(ReadModbusCoils, "Modbus读线圈");
            btnWriteSingle.Click += (s, e) => RunSafe(WriteModbusSingle, "Modbus写单个寄存器");
            btnWriteMulti.Click += (s, e) => RunSafe(WriteModbusMulti, "Modbus写多个寄存器");
            btnWriteCoil.Click += (s, e) => RunSafe(WriteModbusCoil, "Modbus写线圈");
        }

        /// <summary>下拉串口列表时自动重新扫描</summary>
        private void PortComboBox_DropDown(object sender, EventArgs e)
        {
            RefreshSerialPorts();
        }
        #endregion

        #region 统一异步包装 + 异常捕获
        private void RunSafe(Func<Task> action, string actionName)
        {
            RunSafeAsync(action, actionName);
        }

        private async void RunSafeAsync(Func<Task> action, string actionName)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                LogHelper2.Error(string.Format("{0} 异常：{1}", actionName, ex.Message), ex);

                var box = CurrentLogBox();
                if (box != null)
                {
                    AppendLine(box, string.Format("{0} [异常] {1}：{2}", Stamp, actionName, ex.Message), ColorError);
                }
                else
                {
                    // PLC 页没有日志框，异常写进状态栏
                    UpdatePlcStatus(actionName + "失败：" + ex.Message, ColorError);
                }
                MessageBox.Show(string.Format("{0} 失败：{1}", actionName, ex.Message),
                    "操作异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>按当前选中的页签决定异常日志输出到哪里</summary>
        private RichTextBox CurrentLogBox()
        {
            switch (tabControl1.SelectedIndex)
            {
                case 0: return TCPLogrichTextBox2;
                case 1: return SerialPortrichTextBox1;
                case 2: return HttpsLogrichTextBox6;
                case 4: return TCPClientLog;
                case 5: return ModbusLogRichTextBox;
                default: return null; // PLC 页没有日志框，靠状态栏 + 弹窗
            }
        }
        #endregion

        #region 日志输出
        private static string Stamp
        {
            get { return string.Format("[{0:HH:mm:ss.fff}]", DateTime.Now); }
        }

        /// <summary>跨线程安全追加一行，带颜色与行数上限</summary>
        private void AppendLine(RichTextBox rtb, string msg, Color color)
        {
            if (rtb == null || rtb.IsDisposed) return;

            if (rtb.InvokeRequired)
            {
                try
                {
                    rtb.BeginInvoke(new Action(() => AppendLine(rtb, msg, color)));
                }
                catch { /* 控件已释放 */ }
                return;
            }

            try
            {
                rtb.SelectionStart = rtb.TextLength;
                rtb.SelectionLength = 0;
                rtb.SelectionColor = color;
                rtb.AppendText(msg + Environment.NewLine);
                rtb.SelectionColor = rtb.ForeColor;

                if (rtb.Lines.Length > LogMaxLine)
                {
                    rtb.Lines = rtb.Lines.Skip(rtb.Lines.Length - LogMaxLine / 2).ToArray();
                }
                rtb.ScrollToCaret();
            }
            catch { /* 控件正在销毁 */ }
        }

        private void LogInfo(RichTextBox rtb, string msg)
        {
            AppendLine(rtb, string.Format("{0} {1}", Stamp, msg), ColorInfo);
        }

        private void LogOk(RichTextBox rtb, string msg)
        {
            AppendLine(rtb, string.Format("{0} [成功] {1}", Stamp, msg), ColorRecv);
        }

        private void LogError(RichTextBox rtb, string msg)
        {
            AppendLine(rtb, string.Format("{0} [错误] {1}", Stamp, msg), ColorError);
        }

        private void LogTx(RichTextBox rtb, string msg)
        {
            AppendLine(rtb, string.Format("{0} [发送] {1}", Stamp, msg), ColorSend);
        }

        private void LogRx(RichTextBox rtb, string peer, string msg)
        {
            var head = peer == null ? "[接收]" : "[接收 " + peer + "]";
            AppendLine(rtb, string.Format("{0} {1} {2}", Stamp, head, msg), ColorRecv);
        }

        /// <summary>把回调切回 UI 线程执行</summary>
        private void UiInvoke(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(action); }
                catch { /* 控件已释放 */ }
            }
            else
            {
                action();
            }
        }
        #endregion

        #region 日志右键菜单（清空 / 复制 / 另存）
        private void InitContextMenu()
        {
            var boxes = new RichTextBox[]
            {
                TCPLogrichTextBox2, TCPReceiverichTextBox1,
                SerialPortrichTextBox1,
                HttpsLogrichTextBox6, HttpsRecevicerichTextBox4,
                TCPClientLog, TCPClientRecevice,
                ModbusLogRichTextBox
            };

            foreach (var box in boxes)
            {
                var menu = new ContextMenuStrip();
                menu.Items.Add("清空", null, (s, e) => box.Clear());
                menu.Items.Add("复制全部", null, (s, e) =>
                {
                    if (box.TextLength > 0) Clipboard.SetText(box.Text);
                });
                menu.Items.Add("另存为...", null, (s, e) => SaveLogToFile(box));
                box.ContextMenuStrip = menu;
            }
        }

        private void SaveLogToFile(RichTextBox box)
        {
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = "文本文件 (*.txt)|*.txt";
                dialog.FileName = string.Format("通讯日志_{0:yyyyMMdd_HHmmss}.txt", DateTime.Now);
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

                try
                {
                    File.WriteAllText(dialog.FileName, box.Text, Encoding.UTF8);
                    MessageBox.Show("已保存：" + dialog.FileName, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("保存失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
        #endregion

        #region 页面加载 / 释放
        private void CommunicationPage_Load(object sender, EventArgs e)
        {
            InitializePage();
        }

        public void InitializePage()
        {
            if (_loaded) return;
            _loaded = true;

            try
            {
                PortcomboBox1.DropDown += PortComboBox_DropDown;

                RefreshSerialPorts();
                LoadTcpServerConfig();
                LoadSerialConfig();
                LoadHttpConfig();
                LoadPlcConfig();
                LoadTcpClientConfig();
                LoadModbusConfig();

                LogInfo(TCPLogrichTextBox2, "通讯页面加载完成，请按页签选择需要使用的通道");
            }
            catch (Exception ex)
            {
                LogHelper2.Error("通讯页面初始化异常：" + ex.Message, ex);
                MessageBox.Show("页面初始化异常：" + ex.Message, "加载失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CommunicationPage_Disposed(object sender, EventArgs e)
        {
            try { if (TcpServerHelper.IsRunning) TcpServerHelper.Stop(); }
            catch { /* 忽略 */ }
            try { TcpClientHelper.Close(); }
            catch { /* 忽略 */ }
            try { if (SerialHelper.IsOpen) SerialHelper.Close(); }
            catch { /* 忽略 */ }
            try { PlcHelper.Disconnect(); }
            catch { /* 忽略 */ }
            try { if (_modbusMaster != null) _modbusMaster.Close(); }
            catch { /* 忽略 */ }
            try { if (_http != null) _http.Dispose(); }
            catch { /* 忽略 */ }
        }
        #endregion

        #region 配置加载
        private void LoadTcpServerConfig()
        {
            TCPIPtextBox1.Text = AppConfigHelper.Get("TcpServerIp", "0.0.0.0");
            TCPortextBox2.Text = AppConfigHelper.Get("TcpServerPort", "8080");
        }

        private void LoadSerialConfig()
        {
            var portName = AppConfigHelper.Get("SerialPortName", "");
            if (!string.IsNullOrWhiteSpace(portName)) PortcomboBox1.Text = portName;

            BaudRatetextBox2.Text = AppConfigHelper.Get("SerialBaud", "9600");
            DataBitstextBox3.Text = AppConfigHelper.Get("SerialDataBits", "8");
            StopBitstextBox4.Text = AppConfigHelper.Get("SerialStopBits", "1");
            ParitytextBox1.Text = AppConfigHelper.Get("SerialParity", "None");
        }

        private void LoadHttpConfig()
        {
            HttpsAddresstextBox4.Text = AppConfigHelper.Get("HttpAddress", "");
        }

        private void LoadPlcConfig()
        {
            PLCIPtextBox5.Text = AppConfigHelper.Get("PlcIp", "");
            PLCPortextBox6.Text = AppConfigHelper.Get("PlcPort", "102");
        }

        private void LoadTcpClientConfig()
        {
            TCPClientIPtextBox9.Text = AppConfigHelper.Get("TcpClientIp", "127.0.0.1");
            TCPClientIPtextBox8.Text = AppConfigHelper.Get("TcpClientPort", "8080");
        }
        #endregion

        #region 配置保存
        private Task SaveTcpServerConfig()
        {
            var ip = TCPIPtextBox1.Text.Trim();
            var portStr = TCPortextBox2.Text.Trim();

            if (!ValidateIpPort(ip, portStr, out int port))
            {
                MessageBox.Show("监听 IP 或端口格式不正确（IP 需为本机 IP，端口 1~65535）",
                    "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return Task.CompletedTask;
            }

            AppConfigHelper.Set("TcpServerIp", ip);
            AppConfigHelper.Set("TcpServerPort", port.ToString());
            LogOk(TCPLogrichTextBox2, string.Format("Tcp服务配置已保存：{0}:{1}", ip, port));
            return Task.CompletedTask;
        }

        private Task SaveSerialConfig()
        {
            var portName = PortcomboBox1.Text.Trim();
            if (!TryParseSerialParams(portName, BaudRatetextBox2.Text, DataBitstextBox3.Text,
                StopBitstextBox4.Text, ParitytextBox1.Text,
                out int baud, out int dataBits, out StopBits stopBits, out Parity parity))
            {
                MessageBox.Show("串口参数校验失败，请检查端口、波特率、数据位、停止位、校验位",
                    "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return Task.CompletedTask;
            }

            AppConfigHelper.Set("SerialPortName", portName);
            AppConfigHelper.Set("SerialBaud", baud.ToString());
            AppConfigHelper.Set("SerialDataBits", dataBits.ToString());
            AppConfigHelper.Set("SerialStopBits", StopBitsToText(stopBits));
            AppConfigHelper.Set("SerialParity", parity.ToString());

            LogOk(SerialPortrichTextBox1, string.Format("串口配置已保存：{0} {1},{2},{3},{4}",
                portName, baud, dataBits, stopBits, parity));
            return Task.CompletedTask;
        }

        private Task SaveTcpClientConfig()
        {
            var ip = TCPClientIPtextBox9.Text.Trim();
            var portStr = TCPClientIPtextBox8.Text.Trim();

            if (!ValidateHostPort(ip, portStr, out int port))
            {
                MessageBox.Show("TcpClient 服务器地址或端口格式不正确",
                    "校验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return Task.CompletedTask;
            }

            AppConfigHelper.Set("TcpClientIp", ip);
            AppConfigHelper.Set("TcpClientPort", port.ToString());
            LogOk(TCPClientLog, string.Format("TcpClient 配置已保存：{0}:{1}", ip, port));
            return Task.CompletedTask;
        }
        #endregion

        #region 参数校验
        /// <summary>IP 必须是可解析的本机/网段 IP，端口 1~65535</summary>
        private static bool ValidateIpPort(string ip, string portStr, out int port)
        {
            port = 0;
            if (string.IsNullOrWhiteSpace(ip)) return false;
            if (!IPAddress.TryParse(ip.Trim(), out IPAddress address)) return false;
            if (!int.TryParse((portStr ?? string.Empty).Trim(), out port)) return false;
            return port > 0 && port <= 65535;
        }

        /// <summary>允许 IPv4 或主机名（如 localhost）</summary>
        private static bool ValidateHostPort(string host, string portStr, out int port)
        {
            port = 0;
            if (string.IsNullOrWhiteSpace(host)) return false;
            if (!int.TryParse((portStr ?? string.Empty).Trim(), out port)) return false;
            return port > 0 && port <= 65535;
        }

        private static bool TryParseSerialParams(string portName, string baudStr, string dataBitsStr,
            string stopBitsStr, string parityStr,
            out int baud, out int dataBits, out StopBits stopBits, out Parity parity)
        {
            baud = 0;
            dataBits = 8;
            stopBits = StopBits.One;
            parity = Parity.None;

            if (string.IsNullOrWhiteSpace(portName)) return false;
            if (!int.TryParse((baudStr ?? string.Empty).Trim(), out baud) || baud <= 0) return false;
            if (!int.TryParse((dataBitsStr ?? string.Empty).Trim(), out dataBits) || dataBits < 5 || dataBits > 8) return false;

            switch ((stopBitsStr ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "1":
                case "one":
                    stopBits = StopBits.One;
                    break;
                case "1.5":
                case "onepointfive":
                    stopBits = StopBits.OnePointFive;
                    break;
                case "2":
                case "two":
                    stopBits = StopBits.Two;
                    break;
                default:
                    return false;
            }

            switch ((parityStr ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "":
                case "none":
                case "无":
                case "n":
                    parity = Parity.None;
                    break;
                case "odd":
                case "奇":
                case "o":
                    parity = Parity.Odd;
                    break;
                case "even":
                case "偶":
                case "e":
                    parity = Parity.Even;
                    break;
                case "mark":
                case "标记":
                case "m":
                    parity = Parity.Mark;
                    break;
                case "space":
                case "空格":
                case "s":
                    parity = Parity.Space;
                    break;
                default:
                    return false;
            }

            return true;
        }

        private static string StopBitsToText(StopBits stopBits)
        {
            switch (stopBits)
            {
                case StopBits.OnePointFive: return "1.5";
                case StopBits.Two: return "2";
                default: return "1";
            }
        }

        private static bool IsHttpUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            var text = url.Trim().ToLowerInvariant();
            return text.StartsWith("http://") || text.StartsWith("https://");
        }
        #endregion

        #region TCP 服务端
        private async Task StartTcpServer()
        {
            if (_tcpServerRunning || TcpServerHelper.IsRunning)
            {
                MessageBox.Show("Tcp服务已经在运行，如需重启请先停止", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var ip = TCPIPtextBox1.Text.Trim();
            var portStr = TCPortextBox2.Text.Trim();
            if (!ValidateIpPort(ip, portStr, out int port))
            {
                MessageBox.Show("IP/端口校验失败，请填写本机 IP 与 1~65535 的端口", "启动失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            TCPStartbutton10.Enabled = false;
            try
            {
                LogInfo(TCPLogrichTextBox2, string.Format("正在启动 TcpServer {0}:{1} ...", ip, port));

                bool ok = await TcpServerHelper.StartAsync(ip, port, OnTcpServerReceive, OnTcpServerPeersChanged);
                _tcpServerRunning = ok;

                if (ok)
                {
                    LogOk(TCPLogrichTextBox2, string.Format("TcpServer 启动成功，监听 {0}:{1}", ip, port));
                    TCPStartbutton10.Text = "已启动";
                    RefreshPeerList(TcpServerHelper.Peers);
                }
            }
            finally
            {
                TCPStartbutton10.Enabled = !_tcpServerRunning;
            }
        }

        private Task StopTcpServer()
        {
            if (!_tcpServerRunning && !TcpServerHelper.IsRunning)
            {
                MessageBox.Show("Tcp服务当前未运行", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return Task.CompletedTask;
            }

            TcpServerHelper.Stop(OnTcpServerPeersChanged);
            _tcpServerRunning = false;
            TCPStartbutton10.Enabled = true;
            TCPStartbutton10.Text = "启动服务";
            LogOk(TCPLogrichTextBox2, "TcpServer 已停止，所有客户端连接已断开");
            return Task.CompletedTask;
        }

        /// <summary>服务端收到数据（后台线程）</summary>
        private void OnTcpServerReceive(string peerKey, string text)
        {
            LogRx(TCPReceiverichTextBox1, peerKey, text);
        }

        /// <summary>在线客户端列表变化（可能来自后台线程）</summary>
        private void OnTcpServerPeersChanged(IReadOnlyList<TcpServerPeer> peers)
        {
            RefreshPeerList(peers);
        }

        private void RefreshPeerList(IReadOnlyList<TcpServerPeer> peers)
        {
            UiInvoke(() =>
            {
                if (TCPListrichTextBox3.IsDisposed) return;

                var builder = new StringBuilder();
                builder.AppendFormat("在线客户端（{0}）", peers == null ? 0 : peers.Count);
                builder.AppendLine();

                if (peers != null)
                {
                    foreach (var peer in peers)
                    {
                        builder.AppendFormat("{0}:{1}  接入 {2:HH:mm:ss}", peer.Address, peer.Port, peer.ConnectedAt);
                        builder.AppendLine();
                    }
                }

                TCPListrichTextBox3.Text = builder.ToString();
            });
        }

        private async Task SendTcpServerMsg()
        {
            if (!_tcpServerRunning)
            {
                MessageBox.Show("Tcp服务未启动，无法发送", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var content = TCPSendtextBox1.Text;
            if (string.IsNullOrEmpty(content))
            {
                MessageBox.Show("发送内容为空", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (TcpServerHelper.PeerCount == 0)
            {
                MessageBox.Show("当前没有客户端在线，无法发送", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int sent = await TcpServerHelper.SendAsync(content);
            if (sent > 0)
            {
                LogTx(TCPReceiverichTextBox1, string.Format("{0}（群发成功 {1} 个客户端）", content, sent));
                LogOk(TCPLogrichTextBox2, string.Format("群发完成，成功 {0} 个客户端", sent));
            }
            else
            {
                LogError(TCPLogrichTextBox2, "群发失败，所有客户端均发送异常");
            }
        }
        #endregion

        #region 串口
        private Task RefreshSerialPorts()
        {
            var current = PortcomboBox1.Text;

            var ports = SerialPort.GetPortNames()
                .OrderBy(p => GetComNumber(p))
                .ToList();

            PortcomboBox1.Items.Clear();
            foreach (var name in ports)
            {
                PortcomboBox1.Items.Add(name);
            }

            if (!string.IsNullOrEmpty(current))
            {
                PortcomboBox1.Text = current;
            }
            else if (ports.Count > 0)
            {
                PortcomboBox1.SelectedIndex = 0;
            }

            LogInfo(SerialPortrichTextBox1, ports.Count > 0
                ? string.Format("扫描到 {0} 个串口：{1}", ports.Count, string.Join(", ", ports))
                : "未扫描到可用串口，请检查设备与驱动");

            return Task.CompletedTask;
        }

        private static int GetComNumber(string portName)
        {
            var digits = new string((portName ?? string.Empty).Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out int number)) return number;
            return int.MaxValue;
        }

        private Task ToggleSerialPort()
        {
            if (SerialHelper.IsOpen)
            {
                SerialHelper.Close();
                _serialOpen = false;
                SerialPortbutton2.Text = "打开串口";
                LogOk(SerialPortrichTextBox1, "串口已关闭");
                return Task.CompletedTask;
            }

            var portName = PortcomboBox1.Text.Trim();
            if (!TryParseSerialParams(portName, BaudRatetextBox2.Text, DataBitstextBox3.Text,
                StopBitstextBox4.Text, ParitytextBox1.Text,
                out int baud, out int dataBits, out StopBits stopBits, out Parity parity))
            {
                MessageBox.Show("串口参数校验失败，请检查端口、波特率、数据位、停止位、校验位",
                    "打开失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return Task.CompletedTask;
            }

            bool ok = SerialHelper.Open(portName, baud, dataBits, stopBits, parity, OnSerialReceive, OnSerialError);
            _serialOpen = ok;

            if (ok)
            {
                SerialPortbutton2.Text = "关闭串口";
                LogOk(SerialPortrichTextBox1, string.Format("串口已打开：{0}（{1},{2},{3},{4}）",
                    portName, baud, dataBits, stopBits, parity));
            }

            return Task.CompletedTask;
        }

        private void OnSerialReceive(string text)
        {
            LogRx(SerialPortrichTextBox1, null, text);
        }

        private void OnSerialError(string message)
        {
            LogError(SerialPortrichTextBox1, "串口运行异常：" + message);
        }

        private Task SendSerialMsg()
        {
            if (!SerialHelper.IsOpen)
            {
                MessageBox.Show("串口未打开，无法发送", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return Task.CompletedTask;
            }

            var content = SerialsendtextBox5.Text;
            if (string.IsNullOrEmpty(content))
            {
                MessageBox.Show("发送内容为空", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return Task.CompletedTask;
            }

            SerialHelper.Send(content);
            LogTx(SerialPortrichTextBox1, content);
            return Task.CompletedTask;
        }
        #endregion

        #region Http
        private HttpCommHelper GetHttp()
        {
            if (_http == null)
            {
                _http = new HttpCommHelper(
                    msg => LogInfo(HttpsLogrichTextBox6, msg),
                    msg => LogRx(HttpsRecevicerichTextBox4, null, msg));
            }
            return _http;
        }

        private async Task TestHttpConnect()
        {
            var url = HttpsAddresstextBox4.Text.Trim();
            if (!IsHttpUrl(url))
            {
                MessageBox.Show("请填写以 http:// 或 https:// 开头的请求地址", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AppConfigHelper.Set("HttpAddress", url);
            HttpsCentcebutton7.Enabled = false;
            try
            {
                LogInfo(HttpsLogrichTextBox6, "测试连接：" + url);
                var result = await GetHttp().TestConnectAsync(url);
                if (result.Success) LogOk(HttpsLogrichTextBox6, "测试连接通过，状态码 " + result.StatusCode);
                else LogError(HttpsLogrichTextBox6, "测试连接失败：" + result.Error);
            }
            finally
            {
                HttpsCentcebutton7.Enabled = true;
            }
        }

        private async Task SendHttpMsg()
        {
            var url = HttpsAddresstextBox4.Text.Trim();
            if (!IsHttpUrl(url))
            {
                MessageBox.Show("请填写以 http:// 或 https:// 开头的请求地址", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AppConfigHelper.Set("HttpAddress", url);

            var body = HttpsSendrichTextBox5.Text;
            // 报文为空按 GET，非空按 POST（JSON）
            var method = string.IsNullOrWhiteSpace(body) ? "GET" : "POST";

            HttpsSendbutton8.Enabled = false;
            try
            {
                LogInfo(HttpsLogrichTextBox6, string.Format("发起 {0} 请求：{1}", method, url));
                if (!string.IsNullOrWhiteSpace(body))
                {
                    LogTx(HttpsLogrichTextBox6, body);
                }

                var result = await GetHttp().SendAsync(method, url, body);
                if (result.Success)
                {
                    LogOk(HttpsLogrichTextBox6, string.Format("请求完成，状态码 {0}，耗时 {1} ms",
                        result.StatusCode, result.ElapsedMs));
                }
                else
                {
                    LogError(HttpsLogrichTextBox6, "请求失败：" + result.Error);
                }
            }
            finally
            {
                HttpsSendbutton8.Enabled = true;
            }
        }
        #endregion

        #region PLC
        private async Task ConnectPlc()
        {
            if (_plcConnected || PlcHelper.IsConnected)
            {
                MessageBox.Show("PLC 已经连接，如需重连请先断开", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var ip = PLCIPtextBox5.Text.Trim();
            var portStr = PLCPortextBox6.Text.Trim();
            if (!ValidateIpPort(ip, portStr, out int port))
            {
                MessageBox.Show("PLC IP/端口校验失败", "连接失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            PLCCentcebutton9.Enabled = false;
            UpdatePlcStatus("正在连接 " + ip + " ...", ColorInfo);
            try
            {
                bool ok = await PlcHelper.ConnectAsync(ip, port);
                _plcConnected = ok;

                if (ok)
                {
                    AppConfigHelper.Set("PlcIp", ip);
                    AppConfigHelper.Set("PlcPort", port.ToString());
                    UpdatePlcStatus(string.Format("已连接（{0}，DB{1}）",
                        PlcHelper.Options.Ip, PlcHelper.Options.DbNumber), ColorRecv);
                }
                else
                {
                    UpdatePlcStatus("连接失败", ColorError);
                    MessageBox.Show("PLC 连接失败：" + (PlcHelper.LastError ?? "未知原因"),
                        "连接失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                PLCCentcebutton9.Enabled = !_plcConnected;
                PLCstopbutton10.Enabled = true;
            }
        }

        private async Task DisconnectPlc()
        {
            if (!_plcConnected && !PlcHelper.IsConnected)
            {
                MessageBox.Show("PLC 当前未连接", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            await PlcHelper.DisconnectAsync();
            _plcConnected = false;
            PLCCentcebutton9.Enabled = true;
            UpdatePlcStatus("未连接", ColorInfo);
        }

        private async Task ReadPlcDb()
        {
            if (!_plcConnected)
            {
                MessageBox.Show("PLC 未连接，不能读取 DB", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            PICReadbutton11.Enabled = false;
            try
            {
                var snapshot = await PlcHelper.ReadDbAsync();
                FillReadPanel(snapshot);
                PrefillWritePanel(snapshot);

                UpdatePlcStatus(string.Format("读取成功 {0:HH:mm:ss}（DB{1}，{2}）",
                    DateTime.Now, PlcHelper.Options.DbNumber, PlcHelper.StatisticsText()), ColorRecv);
            }
            finally
            {
                PICReadbutton11.Enabled = true;
            }
        }

        private async Task WritePlcDb()
        {
            if (!_plcConnected)
            {
                MessageBox.Show("PLC 未连接，不能写入 DB", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 空单元格视为“不写”，避免误覆盖 PLC 内部数据
            float?[] floats = new float?[PlcHelper.FloatCount];
            int?[] ints = new int?[PlcHelper.IntCount];
            bool?[] bools = new bool?[PlcHelper.BoolCount];

            var floatBoxes = WriteFloatBoxes;
            var intBoxes = WriteIntBoxes;
            var boolBoxes = WriteBoolBoxes;

            try
            {
                for (int i = 0; i < floatBoxes.Length; i++)
                {
                    floats[i] = ParseFloatOrNull(floatBoxes[i].Text, "浮点数据第 " + (i + 1) + " 项");
                }
                for (int i = 0; i < intBoxes.Length; i++)
                {
                    ints[i] = ParseIntOrNull(intBoxes[i].Text, "整型数据第 " + (i + 1) + " 项");
                }
                for (int i = 0; i < boolBoxes.Length; i++)
                {
                    bools[i] = ParseBoolOrNull(boolBoxes[i].Text, "布尔数据第 " + (i + 1) + " 项");
                }
            }
            catch (FormatException ex)
            {
                MessageBox.Show(ex.Message, "数据格式错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (floats.All(v => !v.HasValue) && ints.All(v => !v.HasValue) && bools.All(v => !v.HasValue))
            {
                MessageBox.Show("写入区没有任何数据，请先填写需要写入的值", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            PLCWritebutton12.Enabled = false;
            try
            {
                int written = await PlcHelper.WriteDbAsync(floats, ints, bools);
                UpdatePlcStatus(string.Format("写入成功 {0:HH:mm:ss}（DB{1}，{2} 个点）",
                    DateTime.Now, PlcHelper.Options.DbNumber, written), ColorRecv);

                // 写后回读，确认实际落库值
                var snapshot = await PlcHelper.ReadDbAsync();
                FillReadPanel(snapshot);
            }
            finally
            {
                PLCWritebutton12.Enabled = true;
            }
        }

        private void UpdatePlcStatus(string text, Color color)
        {
            UiInvoke(() =>
            {
                if (PlcStatusLabel.IsDisposed) return;
                PlcStatusLabel.Text = "PLC：" + text;
                PlcStatusLabel.ForeColor = color;
            });
        }

        private void InitReadOnlyPanel()
        {
            foreach (var box in ReadFloatBoxes.Concat(ReadIntBoxes).Concat(ReadBoolBoxes))
            {
                box.ReadOnly = true;
                box.BackColor = Color.FromArgb(245, 245, 245);
            }
        }

        private TextBox[] ReadFloatBoxes
        {
            get { return new[] { FloatextBox7, FloatextBox8, FloatextBox9, FloatextBox10, FloatextBox11 }; }
        }

        private TextBox[] ReadIntBoxes
        {
            get { return new[] { IntextBox16, IntextBox15, IntextBox14, IntextBox13, IntextBox12 }; }
        }

        private TextBox[] ReadBoolBoxes
        {
            get { return new[] { BooltextBox21, BooltextBox20, BooltextBox19, BooltextBox18, BooltextBox17 }; }
        }

        private TextBox[] WriteFloatBoxes
        {
            get { return new[] { Float1textBox36, Float1textBox35, Float1textBox34, Float1textBox33, Float1textBox32 }; }
        }

        private TextBox[] WriteIntBoxes
        {
            get { return new[] { Int1textBox31, Int1textBox30, Int1textBox29, Int1textBox28, Int1textBox27 }; }
        }

        private TextBox[] WriteBoolBoxes
        {
            get { return new[] { Bool1textBox26, Bool1textBox25, Bool1textBox24, Bool1textBox23, Bool1textBox22 }; }
        }

        private void FillReadPanel(PlcDbSnapshot snapshot)
        {
            if (snapshot == null) return;

            var floatBoxes = ReadFloatBoxes;
            var intBoxes = ReadIntBoxes;
            var boolBoxes = ReadBoolBoxes;

            for (int i = 0; i < floatBoxes.Length; i++)
            {
                floatBoxes[i].Text = snapshot.Floats[i].ToString("0.####");
            }
            for (int i = 0; i < intBoxes.Length; i++)
            {
                intBoxes[i].Text = snapshot.Ints[i].ToString();
            }
            for (int i = 0; i < boolBoxes.Length; i++)
            {
                boolBoxes[i].Text = snapshot.Bools[i] ? "1" : "0";
            }
        }

        /// <summary>把读取值回填到写入区，只填空格，不覆盖用户已输入的数值</summary>
        private void PrefillWritePanel(PlcDbSnapshot snapshot)
        {
            if (snapshot == null) return;

            var floatBoxes = WriteFloatBoxes;
            var intBoxes = WriteIntBoxes;
            var boolBoxes = WriteBoolBoxes;

            for (int i = 0; i < floatBoxes.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(floatBoxes[i].Text))
                    floatBoxes[i].Text = snapshot.Floats[i].ToString("0.####");
            }
            for (int i = 0; i < intBoxes.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(intBoxes[i].Text))
                    intBoxes[i].Text = snapshot.Ints[i].ToString();
            }
            for (int i = 0; i < boolBoxes.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(boolBoxes[i].Text))
                    boolBoxes[i].Text = snapshot.Bools[i] ? "1" : "0";
            }
        }

        private static float? ParseFloatOrNull(string text, string fieldName)
        {
            var value = (text ?? string.Empty).Trim();
            if (value.Length == 0) return null;
            if (!float.TryParse(value, out float result))
            {
                throw new FormatException(fieldName + " 不是有效数字：" + text);
            }
            return result;
        }

        private static int? ParseIntOrNull(string text, string fieldName)
        {
            var value = (text ?? string.Empty).Trim();
            if (value.Length == 0) return null;
            if (!int.TryParse(value, out int result))
            {
                throw new FormatException(fieldName + " 不是有效整数：" + text);
            }
            if (result < short.MinValue || result > ushort.MaxValue)
            {
                throw new FormatException(fieldName + " 超出 WORD 范围（-32768 ~ 65535）：" + text);
            }
            return result;
        }

        private static bool? ParseBoolOrNull(string text, string fieldName)
        {
            var value = (text ?? string.Empty).Trim().ToLowerInvariant();
            if (value.Length == 0) return null;

            if (value == "1" || value == "true" || value == "on" || value == "yes" || value == "是") return true;
            if (value == "0" || value == "false" || value == "off" || value == "no" || value == "否") return false;

            throw new FormatException(fieldName + " 只能填 1/0、True/False、ON/OFF：" + text);
        }
        #endregion

        #region TCP 客户端
        private async Task ConnectTcpClient()
        {
            if (_tcpClientConnected || TcpClientHelper.IsConnected)
            {
                MessageBox.Show("TcpClient 已连接，如需重连请先断开", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var host = TCPClientIPtextBox9.Text.Trim();
            var portStr = TCPClientIPtextBox8.Text.Trim();
            if (!ValidateHostPort(host, portStr, out int port))
            {
                MessageBox.Show("TcpClient 服务器地址/端口校验失败", "连接失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            StartTCPClient.Enabled = false;
            LogInfo(TCPClientLog, string.Format("TcpClient 正在连接 {0}:{1} ...", host, port));
            try
            {
                await TcpClientHelper.ConnectAsync(host, port, ConnectTimeoutMs, OnTcpClientReceive, OnTcpClientDisconnected);

                _tcpClientConnected = true;
                StartTCPClient.Text = "已连接";

                AppConfigHelper.Set("TcpClientIp", host);
                AppConfigHelper.Set("TcpClientPort", port.ToString());

                LogOk(TCPClientLog, string.Format("TcpClient 连接成功：{0}:{1}", host, port));
            }
            catch (Exception ex)
            {
                _tcpClientConnected = false;
                StartTCPClient.Text = "连接";
                LogError(TCPClientLog, string.Format("连接 {0}:{1} 失败：{2}", host, port, ex.Message));
                throw;
            }
            finally
            {
                StartTCPClient.Enabled = !_tcpClientConnected;
            }
        }

        private Task DisconnectTcpClient()
        {
            if (!_tcpClientConnected && !TcpClientHelper.IsConnected)
            {
                MessageBox.Show("TcpClient 当前未连接", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return Task.CompletedTask;
            }

            TcpClientHelper.Close();
            _tcpClientConnected = false;
            StartTCPClient.Text = "连接";
            StartTCPClient.Enabled = true;
            LogOk(TCPClientLog, "TcpClient 已主动断开");
            return Task.CompletedTask;
        }

        private void OnTcpClientReceive(string text)
        {
            LogRx(TCPClientRecevice, null, text);
        }

        /// <summary>被动断开（后台线程）</summary>
        private void OnTcpClientDisconnected(string reason)
        {
            _tcpClientConnected = false;

            UiInvoke(() =>
            {
                StartTCPClient.Text = "连接";
                StartTCPClient.Enabled = true;
                LogError(TCPClientLog, "TcpClient 连接已断开：" + reason);
            });
        }

        private async Task SendTcpClientMsg()
        {
            if (!_tcpClientConnected)
            {
                MessageBox.Show("TcpClient 未连接，无法发送", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var content = SendTCPClienttextBox7.Text;
            if (string.IsNullOrEmpty(content))
            {
                MessageBox.Show("发送内容为空", "发送提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await TcpClientHelper.SendAsync(content);
            LogTx(TCPClientRecevice, content);
        }
        #endregion

        #region Modbus
        /// <summary>Modbus 主站实例；为空表示未连接，读写前统一走 EnsureModbus 校验</summary>
        private ModbusTcpMaster _modbusMaster;

        private void InitModbusGrid()
        {
            dgvModbus.AutoGenerateColumns = false;
            dgvModbus.Columns.Clear();

            dgvModbus.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colAddress",
                HeaderText = "地址",
                Width = 180
            });
            dgvModbus.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colValue",
                HeaderText = "值",
                Width = 180
            });
            dgvModbus.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colHex",
                HeaderText = "十六进制",
                Width = 160
            });
            dgvModbus.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colDesc",
                HeaderText = "说明",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            dgvModbus.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252);
            dgvModbus.RowHeadersVisible = false;
        }

        private void LoadModbusConfig()
        {
            txtModbusIp.Text = AppConfigHelper.Get("ModbusIp", "192.168.0.2");
            txtModbusPort.Text = AppConfigHelper.GetInt("ModbusPort", ModbusHelper.DefaultPort).ToString();
            numModbusUnit.Value = AppConfigHelper.GetInt("ModbusUnitId", 1);
            numModbusStart.Value = AppConfigHelper.GetInt("ModbusStartAddress", 0);

            int count = AppConfigHelper.GetInt("ModbusCount", 10);
            if (count >= numModbusCount.Minimum && count <= numModbusCount.Maximum)
                numModbusCount.Value = count;

            UpdateModbusStatus("未连接", ColorInfo);
        }

        private void UpdateModbusStatus(string text, Color color)
        {
            UiInvoke(() =>
            {
                if (lblModbusStatus.IsDisposed) return;
                lblModbusStatus.Text = "Modbus：" + text;
                lblModbusStatus.ForeColor = color;
            });
        }

        private async Task ConnectModbus()
        {
            if (_modbusMaster != null && _modbusMaster.IsConnected)
            {
                LogInfo(ModbusLogRichTextBox, "Modbus 已经连接，如需重连请先断开");
                return;
            }

            var ip = txtModbusIp.Text.Trim();
            int port;
            if (!int.TryParse(txtModbusPort.Text.Trim(), out port) || port <= 0 || port > 65535)
            {
                MessageBox.Show("Modbus 端口号应为 1 ~ 65535 的整数", "参数错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!ValidateIpPort(ip, "502", out _))
            {
                MessageBox.Show("Modbus 从站 IP 格式不正确", "参数错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int unit = (int)numModbusUnit.Value;
            int timeout = AppConfigHelper.GetInt("ModbusTimeoutMs", 3000);

            btnModbusConnect.Enabled = false;
            UpdateModbusStatus("正在连接 " + ip + ":" + port + " ...", ColorInfo);
            LogInfo(ModbusLogRichTextBox, string.Format("正在连接 Modbus 从站 {0}:{1}，从站地址 {2}", ip, port, unit));

            try
            {
                var master = new ModbusTcpMaster(ip, port, (byte)unit, timeout);
                await Task.Run(() => master.Connect());

                _modbusMaster = master;
                AppConfigHelper.Set("ModbusIp", ip);
                AppConfigHelper.Set("ModbusPort", port.ToString());
                AppConfigHelper.Set("ModbusUnitId", unit.ToString());

                UpdateModbusStatus("已连接（" + master.EndPoint + "）", ColorRecv);
                LogOk(ModbusLogRichTextBox, "Modbus 连接成功：" + master.EndPoint);
            }
            catch (Exception ex)
            {
                UpdateModbusStatus("连接失败", ColorError);
                LogError(ModbusLogRichTextBox, "Modbus 连接失败：" + ex.Message);
                MessageBox.Show("Modbus 连接失败：" + ex.Message, "连接失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnModbusConnect.Enabled = true;
            }
        }

        private Task DisconnectModbus()
        {
            if (_modbusMaster == null)
            {
                LogInfo(ModbusLogRichTextBox, "Modbus 当前未连接");
                return Task.CompletedTask;
            }

            try { _modbusMaster.Close(); }
            catch (Exception ex) { LogHelper2.Warn("Modbus 断开异常：" + ex.Message); }

            _modbusMaster = null;
            UpdateModbusStatus("未连接", ColorInfo);
            LogOk(ModbusLogRichTextBox, "Modbus 已断开");
            return Task.CompletedTask;
        }

        private ModbusTcpMaster EnsureModbus()
        {
            if (_modbusMaster == null || !_modbusMaster.IsConnected)
                throw new InvalidOperationException("Modbus 未连接，请先点击【建立连接】");

            return _modbusMaster;
        }

        private async Task ReadModbusHolding()
        {
            var master = EnsureModbus();
            int start = (int)numModbusStart.Value;
            int count = (int)numModbusCount.Value;

            btnReadHolding.Enabled = false;
            try
            {
                var values = await master.ReadHoldingRegistersAsync(start, count);
                FillModbusGrid(values, start, "保持寄存器", 4);
                LogRx(ModbusLogRichTextBox, null, string.Format("读保持寄存器(03) 起始 {0}，共 {1} 个", start, values.Length));
                UpdateModbusStatus("读取成功 " + DateTime.Now.ToString("HH:mm:ss"), ColorRecv);
            }
            finally
            {
                btnReadHolding.Enabled = true;
            }
        }

        private async Task ReadModbusInput()
        {
            var master = EnsureModbus();
            int start = (int)numModbusStart.Value;
            int count = (int)numModbusCount.Value;

            btnReadInput.Enabled = false;
            try
            {
                var values = await master.ReadInputRegistersAsync(start, count);
                FillModbusGrid(values, start, "输入寄存器", 3);
                LogRx(ModbusLogRichTextBox, null, string.Format("读输入寄存器(04) 起始 {0}，共 {1} 个", start, values.Length));
                UpdateModbusStatus("读取成功 " + DateTime.Now.ToString("HH:mm:ss"), ColorRecv);
            }
            finally
            {
                btnReadInput.Enabled = true;
            }
        }

        private async Task ReadModbusCoils()
        {
            var master = EnsureModbus();
            int start = (int)numModbusStart.Value;
            int count = Math.Min(64, (int)numModbusCount.Value);

            btnReadCoil.Enabled = false;
            try
            {
                var bits = await Task.Run(() => master.ReadCoils(start, count));

                dgvModbus.Rows.Clear();
                for (int i = 0; i < bits.Length; i++)
                {
                    string address = "0" + (start + i + 1).ToString("0000");
                    dgvModbus.Rows.Add(address, bits[i] ? "ON" : "OFF", "0x" + (bits[i] ? "0001" : "0000"), "线圈");
                }

                LogRx(ModbusLogRichTextBox, null, string.Format("读线圈(01) 起始 {0}，共 {1} 个", start, bits.Length));
                UpdateModbusStatus("读取成功 " + DateTime.Now.ToString("HH:mm:ss"), ColorRecv);
            }
            finally
            {
                btnReadCoil.Enabled = true;
            }
        }

        /// <summary>寄存器读取结果填到表格，displayPrefix 为 4（保持）或 3（输入）</summary>
        private void FillModbusGrid(ushort[] values, int start, string desc, int displayPrefix)
        {
            dgvModbus.Rows.Clear();
            for (int i = 0; i < values.Length; i++)
            {
                string address = displayPrefix + (start + i + 1).ToString("0000");
                dgvModbus.Rows.Add(address, values[i].ToString(), "0x" + values[i].ToString("X4"), desc);
            }
        }

        private async Task WriteModbusSingle()
        {
            var master = EnsureModbus();

            int address;
            if (!TryParseModbusAddress(txtWriteAddr.Text, out address)) return;

            ushort value;
            if (!TryParseModbusValue(txtWriteValue.Text, out value)) return;

            await Task.Run(() => master.WriteSingleRegister(address, value));
            LogTx(ModbusLogRichTextBox, string.Format("写单个寄存器(06) 地址 {0} = {1}（0x{2:X4}）", address, value, value));
            UpdateModbusStatus("写入成功 " + DateTime.Now.ToString("HH:mm:ss"), ColorRecv);
            return;
        }

        private async Task WriteModbusMulti()
        {
            var master = EnsureModbus();

            int address;
            if (!TryParseModbusAddress(txtWriteAddr.Text, out address)) return;

            var text = txtWriteMultiValues.Text ?? string.Empty;
            var parts = text.Split(new[] { ',', '，', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                MessageBox.Show("请填写要写入的多个寄存器值，用英文逗号分隔", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var values = new ushort[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                ushort v;
                if (!TryParseModbusValue(parts[i], out v)) return;
                values[i] = v;
            }

            await Task.Run(() => master.WriteMultipleRegisters(address, values));
            LogTx(ModbusLogRichTextBox, string.Format("写多个寄存器(16) 起始 {0}，共 {1} 个：{2}",
                address, values.Length, string.Join(",", values)));
            UpdateModbusStatus("写入成功 " + DateTime.Now.ToString("HH:mm:ss"), ColorRecv);
            return;
        }

        private async Task WriteModbusCoil()
        {
            var master = EnsureModbus();

            int address;
            if (!TryParseModbusAddress(txtCoilAddr.Text, out address)) return;

            bool value = chkCoilValue.Checked;
            await Task.Run(() => master.WriteSingleCoil(address, value));

            LogTx(ModbusLogRichTextBox, string.Format("写线圈(05) 地址 {0} = {1}", address, value ? "ON" : "OFF"));
            UpdateModbusStatus("写入成功 " + DateTime.Now.ToString("HH:mm:ss"), ColorRecv);
            return;
        }

        private bool TryParseModbusAddress(string text, out int address)
        {
            address = 0;
            if (!int.TryParse((text ?? string.Empty).Trim(), out address) || address < 0 || address > 65535)
            {
                MessageBox.Show("Modbus 地址应为 0 ~ 65535 的整数（协议偏移，不是 4xxxx 编号）", "参数错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private bool TryParseModbusValue(string text, out ushort value)
        {
            value = 0;
            int raw;
            if (!int.TryParse((text ?? string.Empty).Trim(), out raw) || raw < 0 || raw > 65535)
            {
                MessageBox.Show("Modbus 值应为 0 ~ 65535 的整数", "参数错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            value = (ushort)raw;
            return true;
        }
        #endregion
    }
}


