using _1.Helper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace _1.Pages
{
    /// <summary>
    /// 监控页面：定时采集 PLC 实时数据，绘制趋势曲线，统计通道状态并产生报警。
    /// 页面本身不负责连接 PLC，连接动作在“通讯页面”完成；未连接时可勾选模拟数据预览界面。
    /// </summary>
    /// <summary>
    /// 监控页面：PLC / Modbus 定时采集、趋势曲线、点位表、报警事件与 CSV 导出。
    /// </summary>
    public partial class MonitorPage : UserControl
    {
        /// <summary>趋势曲线最多保留的采样点</summary>
        private const int MaxTrendPoints = 120;

        private static readonly Color OkColor = Color.SeaGreen;
        private static readonly Color BadColor = Color.Crimson;
        private static readonly Color IdleColor = Color.DimGray;
        private static readonly Color WarnColor = Color.DarkOrange;

        private static readonly Color[] SeriesColors =
        {
            Color.FromArgb(0, 112, 192),
            Color.FromArgb(0, 153, 102),
            Color.FromArgb(204, 102, 0),
            Color.FromArgb(136, 77, 204),
            Color.FromArgb(204, 51, 102)
        };

        private class SamplePoint
        {
            public DateTime Time { get; set; }
            public float[] Floats { get; set; }
        }

        private readonly Timer _timer = new Timer();
        private readonly List<SamplePoint> _trend = new List<SamplePoint>();
        private readonly bool[] _floatAlarmState = new bool[PlcHelper.FloatCount];

        private DataTable _table;
        private bool _acquiring;
        private bool _busy;
        private int _sampleCount;
        private int _alarmCount;
        private double _demoPhase;

        private bool? _lastTcpServer;
        private bool? _lastTcpClient;
        private bool? _lastSerial;
        private bool? _lastPlc;

        private ModbusTcpMaster _modbus;
        private bool _modbusFaultReported;
        private bool _initializingSource;

        public MonitorPage()
        {
            InitializeComponent();
            InitGrid();
            InitChart();
            InitSourceCombo();
            BindEvents();
        }

        public void InitializePage()
        {
            if (_table == null)
            {
                InitGrid();
                InitChart();
                InitSourceCombo();
            }
        }

        /// <summary>数据源下拉框：PLC（S7）/ Modbus TCP</summary>
        private void InitSourceCombo()
        {
            cmbSource.Items.Clear();
            cmbSource.Items.Add("PLC（S7）");
            cmbSource.Items.Add("Modbus TCP");

            var cfg = AppConfigHelper.Get("MonitorSource", "PLC");
            _initializingSource = true;
            cmbSource.SelectedIndex = cfg.Equals("Modbus", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _initializingSource = false;
            ApplySourceLabels();

            cmbSource.SelectedIndexChanged += (s, e) =>
            {
                if (_initializingSource) return;

                _lastPlc = null;
                ApplySourceLabels();
                AddEvent("数据源切换为：" + CurrentSourceName);
            };
        }

        private bool UseModbus
        {
            get { return cmbSource.SelectedIndex == 1; }
        }

        private string CurrentSourceName
        {
            get { return UseModbus ? "Modbus" : "PLC"; }
        }

        /// <summary>点位表按数据源改写地址与类型说明</summary>
        private void ApplySourceLabels()
        {
            if (_table == null) return;

            int row = 0;
            if (UseModbus)
            {
                int start = ModbusHelper.ConfiguredStartAddress;
                for (int i = 0; i < PlcHelper.FloatCount; i++)
                    SetRowLabel(row++, "4" + (start + i + 1).ToString("0000"), "保持寄存器");
                for (int i = 0; i < PlcHelper.IntCount; i++)
                    SetRowLabel(row++, "3" + (start + i + 1).ToString("0000"), "输入寄存器");
                for (int i = 0; i < PlcHelper.BoolCount; i++)
                    SetRowLabel(row++, "0" + (start + i + 1).ToString("0000"), "线圈 Coil");
            }
            else
            {
                for (int i = 0; i < PlcHelper.FloatCount; i++)
                    SetRowLabel(row++, "DBD" + (PlcHelper.FloatBase + i * 4), "浮点 Real");
                for (int i = 0; i < PlcHelper.IntCount; i++)
                    SetRowLabel(row++, "DBW" + (PlcHelper.IntBase + i * 2), "整型 Word");
                for (int i = 0; i < PlcHelper.BoolCount; i++)
                    SetRowLabel(row++, "DBX" + PlcHelper.BoolBase + "." + i, "布尔 Bool");
            }
        }

        private void SetRowLabel(int index, string address, string type)
        {
            if (index < 0 || index >= _table.Rows.Count) return;
            _table.Rows[index]["点位"] = address;
            _table.Rows[index]["类型"] = type;
        }

        #region 初始化

        private void InitChart()
        {
            chart1.Series.Clear();
            for (int i = 0; i < PlcHelper.FloatCount; i++)
            {
                var series = new Series("浮点" + (i + 1))
                {
                    ChartType = SeriesChartType.Spline,
                    XValueType = ChartValueType.DateTime,
                    BorderWidth = 2,
                    Color = SeriesColors[i % SeriesColors.Length],
                    IsValueShownAsLabel = false
                };
                chart1.Series.Add(series);
            }

            var area = chart1.ChartAreas[0];
            area.AxisX.LabelStyle.Format = "HH:mm:ss";
            area.AxisX.LabelStyle.Angle = -30;
            area.AxisX.MajorGrid.LineColor = Color.Gainsboro;
            area.AxisY.MajorGrid.LineColor = Color.Gainsboro;
            area.AxisY.IsStartedFromZero = false;

            chart1.Titles.Clear();
            var title = new Title("PLC 浮点量实时趋势", Docking.Top, new Font("宋体", 12F, FontStyle.Bold), Color.DimGray);
            chart1.Titles.Add(title);
        }

        private void InitGrid()
        {
            _table = new DataTable("points");
            _table.Columns.Add("点位", typeof(string));
            _table.Columns.Add("类型", typeof(string));
            _table.Columns.Add("当前值", typeof(string));
            _table.Columns.Add("更新时间", typeof(string));

            for (int i = 0; i < PlcHelper.FloatCount; i++)
                _table.Rows.Add("DBD" + (PlcHelper.FloatBase + i * 4), "浮点 Real", "—", "—");
            for (int i = 0; i < PlcHelper.IntCount; i++)
                _table.Rows.Add("DBW" + (PlcHelper.IntBase + i * 2), "整型 Word", "—", "—");
            for (int i = 0; i < PlcHelper.BoolCount; i++)
                _table.Rows.Add("DBX" + PlcHelper.BoolBase + "." + i, "布尔 Bool", "—", "—");

            dataGridView1.AutoGenerateColumns = true;
            dataGridView1.DataSource = _table;
            dataGridView1.AllowUserToResizeRows = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("宋体", 9F, FontStyle.Bold);
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252);
            dataGridView1.RowHeadersVisible = false;

            foreach (DataGridViewColumn column in dataGridView1.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
        }

        private void BindEvents()
        {
            this.Load += MonitorPage_Load;
            this.Disposed += MonitorPage_Disposed;

            btnStart.Click += (s, e) => StartAcquire();
            btnPause.Click += (s, e) => PauseAcquire();
            btnStop.Click += (s, e) => StopAcquire();
            btnRefreshStatus.Click += (s, e) =>
            {
                RefreshStatus();
                AddEvent("已刷新通道状态");
            };
            btnExport.Click += (s, e) => ExportCsv();

            numInterval.ValueChanged += (s, e) =>
            {
                if (_acquiring) _timer.Interval = (int)numInterval.Value;
            };

            _timer.Tick += async (s, e) => await OnTimerTickAsync();
        }

        private void MonitorPage_Load(object sender, EventArgs e)
        {
            ApplyConfigDefaults();
            RefreshStatus();
            SetAcquireState("未启动", IdleColor);
            AddEvent("监控页面就绪：设置采集间隔后点击【启动采集】，通道状态每秒自动刷新");
        }

        private void MonitorPage_Disposed(object sender, EventArgs e)
        {
            _timer.Stop();

            if (_modbus != null)
            {
                try { _modbus.Dispose(); } catch { /* 忽略 */ }
                _modbus = null;
            }
        }

        private void ApplyConfigDefaults()
        {
            try
            {
                int interval = int.Parse(AppConfigHelper.Get("MonitorIntervalMs", "1000").Trim());
                if (interval >= (int)numInterval.Minimum && interval <= (int)numInterval.Maximum)
                    numInterval.Value = interval;

                double threshold = double.Parse(AppConfigHelper.Get("MonitorThreshold", "100").Trim());
                if (threshold >= 0 && threshold <= (double)numThreshold.Maximum)
                    numThreshold.Value = (decimal)threshold;
            }
            catch
            {
                // 配置异常时保留界面默认值
            }
        }

        #endregion

        #region 对外接口（Form1 的启动 / 暂停 / 终止按钮调用）

        /// <summary>开始采集</summary>
        public void StartAcquire()
        {
            if (_acquiring) return;

            _timer.Interval = Math.Max((int)numInterval.Minimum, (int)numInterval.Value);
            _acquiring = true;
            _timer.Start();

            SetAcquireState("采集中", OkColor);
            AddEvent(string.Format("开始采集，数据源 {0}，间隔 {1} ms", CurrentSourceName, _timer.Interval));

            if (UseModbus)
            {
                AddEvent("Modbus 数据源：将在首次采样时自动连接（地址见 App.config 的 ModbusIp / ModbusPort）");
            }
            else if (!PlcHelper.IsConnected && !checkDemo.Checked)
            {
                AddEvent("PLC 尚未连接：请在【通讯页面】建立连接，或勾选模拟数据");
            }
        }

        /// <summary>暂停采集（保留已采集的数据）</summary>
        public void PauseAcquire()
        {
            if (!_acquiring) return;

            _acquiring = false;
            _timer.Stop();
            SetAcquireState("已暂停", WarnColor);
            AddEvent("采集已暂停");
        }

        /// <summary>终止采集并清空当前数据</summary>
        public void StopAcquire()
        {
            _acquiring = false;
            _timer.Stop();

            _trend.Clear();
            foreach (var series in chart1.Series)
                series.Points.Clear();

            _sampleCount = 0;
            _alarmCount = 0;
            for (int i = 0; i < _floatAlarmState.Length; i++) _floatAlarmState[i] = false;

            foreach (DataRow row in _table.Rows)
            {
                row["当前值"] = "—";
                row["更新时间"] = "—";
            }

            lblSamples.Text = "采样次数：0";
            lblAlarms.Text = "报警次数：0";
            lblLastSample.Text = "最后采样：—";

            richTextBox1.Clear();
            SetAcquireState("已终止", IdleColor);
            AddEvent("采集已终止，数据已清空");
        }

        /// <summary>当前是否处于采集中</summary>
        public bool IsAcquiring
        {
            get { return _acquiring; }
        }

        #endregion

        #region 采集主流程

        private async System.Threading.Tasks.Task OnTimerTickAsync()
        {
            if (_busy) return;

            _busy = true;
            try
            {
                RefreshStatus();
                await SampleOnceAsync();
            }
            catch (Exception ex)
            {
                AddAlarm("采集异常：" + ex.Message);
                LogHelper2.Error("监控采集异常", ex);
            }
            finally
            {
                _busy = false;
            }
        }

        private async System.Threading.Tasks.Task SampleOnceAsync()
        {
            PlcDbSnapshot snapshot;
            string source;

            if (UseModbus)
            {
                snapshot = await ReadModbusSnapshotAsync();
                if (snapshot == null) return;
                source = "Modbus";
            }
            else if (PlcHelper.IsConnected)
            {
                snapshot = await PlcHelper.ReadDbAsync();
                source = "PLC";
            }
            else if (checkDemo.Checked)
            {
                snapshot = BuildDemoSnapshot();
                source = "模拟";
            }
            else
            {
                lblLastSample.Text = "最后采样：—（PLC 未连接，等待连接）";
                return;
            }

            _sampleCount++;
            var point = new SamplePoint { Time = DateTime.Now, Floats = snapshot.Floats };
            _trend.Add(point);
            if (_trend.Count > MaxTrendPoints)
                _trend.RemoveAt(0);

            RenderTrend();
            UpdateGrid(snapshot);
            CheckThresholds(snapshot);

            lblSamples.Text = "采样次数：" + _sampleCount;
            lblLastSample.Text = string.Format("最后采样：{0}（{1}）{2}",
                point.Time.ToString("HH:mm:ss"), source,
                source == "模拟" ? " 模拟" : string.Empty);
        }

        /// <summary>
        /// 从 Modbus 从站读取一组点位：保持寄存器 → 浮点/整型，线圈 → 布尔。
        /// 连接按需建立，失败只报警一次，避免每个周期刷屏。
        /// </summary>
        private async System.Threading.Tasks.Task<PlcDbSnapshot> ReadModbusSnapshotAsync()
        {
            try
            {
                if (_modbus == null || !_modbus.IsConnected)
                {
                    if (_modbus != null)
                    {
                        try { _modbus.Dispose(); } catch { /* 忽略 */ }
                    }

                    _modbus = ModbusHelper.CreateFromConfig();
                    _modbus.Connect();
                    _modbusFaultReported = false;
                    AddEvent("Modbus 已连接：" + _modbus.EndPoint);
                }

                int start = ModbusHelper.ConfiguredStartAddress;
                int count = Math.Max(PlcHelper.FloatCount, PlcHelper.IntCount);

                var registers = await _modbus.ReadHoldingRegistersAsync(start, count);
                var coils = await System.Threading.Tasks.Task.Run(() => _modbus.ReadCoils(start, PlcHelper.BoolCount));

                var floats = new float[PlcHelper.FloatCount];
                var ints = new int[PlcHelper.IntCount];

                for (int i = 0; i < floats.Length; i++)
                    floats[i] = i < registers.Length ? registers[i] : 0f;

                for (int i = 0; i < ints.Length; i++)
                    ints[i] = i < registers.Length ? registers[i] : 0;

                return new PlcDbSnapshot { Floats = floats, Ints = ints, Bools = coils };
            }
            catch (Exception ex)
            {
                try { if (_modbus != null) _modbus.Close(); } catch { /* 忽略 */ }

                if (!_modbusFaultReported)
                {
                    AddAlarm("Modbus 读取失败：" + ex.Message);
                    _modbusFaultReported = true;
                }
                else
                {
                    LogHelper2.Warn("Modbus 读取失败（已抑制重复报警）：" + ex.Message);
                }

                lblLastSample.Text = "最后采样：—（Modbus 通讯异常）";
                return null;
            }
        }

        private PlcDbSnapshot BuildDemoSnapshot()
        {
            _demoPhase += 0.15;

            var floats = new float[PlcHelper.FloatCount];
            for (int i = 0; i < floats.Length; i++)
            {
                floats[i] = (float)(Math.Sin(_demoPhase + i) * 40 + 50 + i * 3);
            }

            var ints = new int[PlcHelper.IntCount];
            for (int i = 0; i < ints.Length; i++)
                ints[i] = (int)(Math.Round(200 + Math.Cos(_demoPhase + i) * 60));

            var bools = new bool[PlcHelper.BoolCount];
            for (int i = 0; i < bools.Length; i++)
                bools[i] = ((int)(_demoPhase * 10 + i) % 3) == 0;

            return new PlcDbSnapshot { Floats = floats, Ints = ints, Bools = bools };
        }

        private void RenderTrend()
        {
            for (int i = 0; i < chart1.Series.Count; i++)
            {
                var series = chart1.Series[i];
                series.Points.Clear();
                foreach (var p in _trend)
                {
                    if (p.Floats == null || i >= p.Floats.Length) continue;
                    series.Points.AddXY(p.Time, p.Floats[i]);
                }
                if (series.Points.Count > 0)
                    series.Points[series.Points.Count - 1].MarkerStyle = MarkerStyle.Circle;
            }

            if (_trend.Count > 0)
            {
                // 只有一个采样点时起止时间相同，坐标轴需要至少 1 秒区间，否则会抛出异常
                var first = _trend[0].Time;
                var last = _trend[_trend.Count - 1].Time;
                if (last <= first) last = first.AddSeconds(1);

                var area = chart1.ChartAreas[0];
                area.AxisX.Minimum = first.ToOADate();
                area.AxisX.Maximum = last.ToOADate();
            }
        }

        private void UpdateGrid(PlcDbSnapshot snapshot)
        {
            string now = DateTime.Now.ToString("HH:mm:ss");
            for (int i = 0; i < PlcHelper.FloatCount && i < _table.Rows.Count; i++)
            {
                _table.Rows[i]["当前值"] = (snapshot.Floats != null && i < snapshot.Floats.Length)
                    ? snapshot.Floats[i].ToString("0.###")
                    : "—";
                _table.Rows[i]["更新时间"] = now;
            }

            int rowBase = PlcHelper.FloatCount;
            for (int i = 0; i < PlcHelper.IntCount && rowBase + i < _table.Rows.Count; i++)
            {
                _table.Rows[rowBase + i]["当前值"] = (snapshot.Ints != null && i < snapshot.Ints.Length)
                    ? snapshot.Ints[i].ToString()
                    : "—";
                _table.Rows[rowBase + i]["更新时间"] = now;
            }

            int boolBase = PlcHelper.FloatCount + PlcHelper.IntCount;
            for (int i = 0; i < PlcHelper.BoolCount && boolBase + i < _table.Rows.Count; i++)
            {
                _table.Rows[boolBase + i]["当前值"] = (snapshot.Bools != null && i < snapshot.Bools.Length)
                    ? (snapshot.Bools[i] ? "TRUE" : "FALSE")
                    : "—";
                _table.Rows[boolBase + i]["更新时间"] = now;
            }
        }

        private void CheckThresholds(PlcDbSnapshot snapshot)
        {
            double threshold = (double)numThreshold.Value;
            if (threshold <= 0 || snapshot.Floats == null) return;

            for (int i = 0; i < snapshot.Floats.Length && i < _floatAlarmState.Length; i++)
            {
                double value = snapshot.Floats[i];
                bool over = Math.Abs(value) > threshold;

                if (over && !_floatAlarmState[i])
                    AddAlarm(string.Format("浮点{0} 超过阈值：{1:0.###}（阈值 {2}）", i + 1, value, threshold));

                _floatAlarmState[i] = over;
            }
        }

        #endregion

        #region 通道状态

        private void RefreshStatus()
        {
            UpdateChannelLabel(lblTcpServer, "TCP 服务端", TcpServerHelper.IsRunning,
                TcpServerHelper.IsRunning ? TcpServerHelper.PeerCount + " 个客户端在线" : "未启动");
            TrackChannel(ref _lastTcpServer, "TCP 服务端", TcpServerHelper.IsRunning);

            UpdateChannelLabel(lblTcpClient, "TCP 客户端", TcpClientHelper.IsConnected,
                TcpClientHelper.IsConnected
                    ? (string.IsNullOrEmpty(TcpClientHelper.ServerEndPoint) ? "已连接" : "已连接 " + TcpClientHelper.ServerEndPoint)
                    : "未连接");
            TrackChannel(ref _lastTcpClient, "TCP 客户端", TcpClientHelper.IsConnected);

            UpdateChannelLabel(lblSerial, "串口", SerialHelper.IsOpen,
                SerialHelper.IsOpen ? SerialHelper.PortName + " 已打开" : "未打开");
            TrackChannel(ref _lastSerial, "串口", SerialHelper.IsOpen);

            if (UseModbus)
            {
                bool modbusOk = _modbus != null && _modbus.IsConnected;
                UpdateChannelLabel(lblPlc, "Modbus", modbusOk, modbusOk ? _modbus.EndPoint : "未连接");
                TrackChannel(ref _lastPlc, "Modbus", modbusOk);
            }
            else
            {
                bool plcOk = PlcHelper.IsConnected;
                string plcText = plcOk
                    ? (PlcHelper.Options != null ? PlcHelper.Options.Ip + ":" + PlcHelper.Options.Port : "已连接")
                    : "未连接";
                UpdateChannelLabel(lblPlc, "PLC", plcOk, plcText);
                TrackChannel(ref _lastPlc, "PLC", plcOk);
            }
        }

        private void UpdateChannelLabel(Label label, string name, bool ok, string detail)
        {
            label.Text = string.Format("● {0}：{1}", name, detail);
            label.ForeColor = ok ? OkColor : BadColor;
        }

        private void TrackChannel(ref bool? last, string name, bool current)
        {
            if (last.HasValue && last.Value != current)
            {
                if (current) AddEvent(name + " 已恢复连接");
                else AddAlarm(name + " 连接断开");
            }
            last = current;
        }

        #endregion

        #region 日志 / 导出

        private void SetAcquireState(string text, Color color)
        {
            lblAcquireState.Text = "采集：" + text;
            lblAcquireState.ForeColor = color;
        }

        private void AddAlarm(string text)
        {
            _alarmCount++;
            lblAlarms.Text = "报警次数：" + _alarmCount;

            AppendRich(string.Format("[{0}] [报警] {1}", DateTime.Now.ToString("HH:mm:ss"), text), BadColor);
            LogHelper2.Warn("监控报警：" + text);
        }

        private void AddEvent(string text)
        {
            AppendRich(string.Format("[{0}] {1}", DateTime.Now.ToString("HH:mm:ss"), text), Color.DimGray);
        }

        private void AppendRich(string text, Color color)
        {
            if (richTextBox1.IsDisposed) return;

            if (richTextBox1.InvokeRequired)
            {
                richTextBox1.BeginInvoke(new Action(() => AppendRich(text, color)));
                return;
            }

            if (richTextBox1.TextLength > 120000)
                richTextBox1.Clear();

            richTextBox1.SelectionStart = richTextBox1.TextLength;
            richTextBox1.SelectionColor = color;
            richTextBox1.AppendText(text + Environment.NewLine);
            richTextBox1.SelectionStart = richTextBox1.TextLength;
            richTextBox1.ScrollToCaret();
        }

        private void ExportCsv()
        {
            if (_trend.Count == 0)
            {
                MessageBox.Show("暂无采集数据可导出。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialog = new SaveFileDialog())
            {
                dialog.Title = "导出监控数据";
                dialog.Filter = "CSV 文件 (*.csv)|*.csv";
                dialog.FileName = "monitor_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    var sb = new StringBuilder();
                    sb.Append("时间");
                    for (int i = 0; i < PlcHelper.FloatCount; i++)
                        sb.Append(",浮点" + (i + 1));
                    sb.AppendLine();

                    foreach (var p in _trend)
                    {
                        sb.Append(p.Time.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                        for (int i = 0; i < PlcHelper.FloatCount; i++)
                        {
                            float v = (p.Floats != null && i < p.Floats.Length) ? p.Floats[i] : 0f;
                            sb.Append("," + v.ToString("0.###"));
                        }
                        sb.AppendLine();
                    }

                    File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
                    AddEvent("数据已导出：" + dialog.FileName);
                    MessageBox.Show("导出成功：\r\n" + dialog.FileName, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    LogHelper2.Error("监控数据导出失败", ex);
                }
            }
        }

        #endregion
    }
}
