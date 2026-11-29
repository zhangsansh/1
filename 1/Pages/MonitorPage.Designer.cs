using System.Windows.Forms.DataVisualization.Charting;

namespace _1.Pages
{
    partial class MonitorPage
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

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            ChartArea chartArea1 = new ChartArea("ChartArea1");
            Legend legend1 = new Legend("Legend1");
            this.labelInterval = new System.Windows.Forms.Label();
            this.numInterval = new System.Windows.Forms.NumericUpDown();
            this.checkDemo = new System.Windows.Forms.CheckBox();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnPause = new System.Windows.Forms.Button();
            this.btnStop = new System.Windows.Forms.Button();
            this.btnRefreshStatus = new System.Windows.Forms.Button();
            this.btnExport = new System.Windows.Forms.Button();
            this.lblAcquireState = new System.Windows.Forms.Label();
            this.chart1 = new System.Windows.Forms.DataVisualization.Charting.Chart();
            this.panelStatus = new System.Windows.Forms.Panel();
            this.lblChannelTitle = new System.Windows.Forms.Label();
            this.lblTcpServer = new System.Windows.Forms.Label();
            this.lblTcpClient = new System.Windows.Forms.Label();
            this.lblSerial = new System.Windows.Forms.Label();
            this.lblPlc = new System.Windows.Forms.Label();
            this.lblStatsTitle = new System.Windows.Forms.Label();
            this.lblSamples = new System.Windows.Forms.Label();
            this.lblAlarms = new System.Windows.Forms.Label();
            this.lblLastSample = new System.Windows.Forms.Label();
            this.lblThreshold = new System.Windows.Forms.Label();
            this.numThreshold = new System.Windows.Forms.NumericUpDown();
            this.labelSource = new System.Windows.Forms.Label();
            this.cmbSource = new System.Windows.Forms.ComboBox();
            this.labelGrid = new System.Windows.Forms.Label();
            this.dataGridView1 = new System.Windows.Forms.DataGridView();
            this.labelLog = new System.Windows.Forms.Label();
            this.richTextBox1 = new System.Windows.Forms.RichTextBox();
            ((System.ComponentModel.ISupportInitialize)(this.numInterval)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.chart1)).BeginInit();
            this.panelStatus.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numThreshold)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            this.SuspendLayout();
            // 
            // labelInterval
            // 
            this.labelInterval.AutoSize = true;
            this.labelInterval.Location = new System.Drawing.Point(14, 20);
            this.labelInterval.Name = "labelInterval";
            this.labelInterval.Size = new System.Drawing.Size(128, 18);
            this.labelInterval.TabIndex = 0;
            this.labelInterval.Text = "采集间隔(ms)：";
            // 
            // numInterval
            // 
            this.numInterval.Increment = new decimal(new int[] { 100, 0, 0, 0 });
            this.numInterval.Location = new System.Drawing.Point(150, 16);
            this.numInterval.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.numInterval.Minimum = new decimal(new int[] { 200, 0, 0, 0 });
            this.numInterval.Name = "numInterval";
            this.numInterval.Size = new System.Drawing.Size(90, 28);
            this.numInterval.TabIndex = 1;
            this.numInterval.Value = new decimal(new int[] { 1000, 0, 0, 0 });
            // 
            // checkDemo
            // 
            this.checkDemo.AutoSize = true;
            this.checkDemo.Location = new System.Drawing.Point(258, 20);
            this.checkDemo.Name = "checkDemo";
            this.checkDemo.Size = new System.Drawing.Size(250, 22);
            this.checkDemo.TabIndex = 2;
            this.checkDemo.Text = "PLC未连接时使用模拟数据";
            this.checkDemo.UseVisualStyleBackColor = true;
            // 
            // btnStart
            // 
            this.btnStart.Location = new System.Drawing.Point(520, 8);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(120, 40);
            this.btnStart.TabIndex = 3;
            this.btnStart.Text = "启动采集";
            this.btnStart.UseVisualStyleBackColor = true;
            // 
            // btnPause
            // 
            this.btnPause.Location = new System.Drawing.Point(650, 8);
            this.btnPause.Name = "btnPause";
            this.btnPause.Size = new System.Drawing.Size(110, 40);
            this.btnPause.TabIndex = 4;
            this.btnPause.Text = "暂停";
            this.btnPause.UseVisualStyleBackColor = true;
            // 
            // btnStop
            // 
            this.btnStop.Location = new System.Drawing.Point(770, 8);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(110, 40);
            this.btnStop.TabIndex = 5;
            this.btnStop.Text = "终止";
            this.btnStop.UseVisualStyleBackColor = true;
            // 
            // btnRefreshStatus
            // 
            this.btnRefreshStatus.Location = new System.Drawing.Point(890, 8);
            this.btnRefreshStatus.Name = "btnRefreshStatus";
            this.btnRefreshStatus.Size = new System.Drawing.Size(120, 40);
            this.btnRefreshStatus.TabIndex = 6;
            this.btnRefreshStatus.Text = "刷新状态";
            this.btnRefreshStatus.UseVisualStyleBackColor = true;
            // 
            // btnExport
            // 
            this.btnExport.Location = new System.Drawing.Point(1020, 8);
            this.btnExport.Name = "btnExport";
            this.btnExport.Size = new System.Drawing.Size(110, 40);
            this.btnExport.TabIndex = 7;
            this.btnExport.Text = "导出CSV";
            this.btnExport.UseVisualStyleBackColor = true;
            // 
            // lblAcquireState
            // 
            this.lblAcquireState.AutoSize = true;
            this.lblAcquireState.ForeColor = System.Drawing.Color.DimGray;
            this.lblAcquireState.Location = new System.Drawing.Point(1150, 20);
            this.lblAcquireState.Name = "lblAcquireState";
            this.lblAcquireState.Size = new System.Drawing.Size(98, 18);
            this.lblAcquireState.TabIndex = 8;
            this.lblAcquireState.Text = "采集：未启动";
            // 
            // chart1
            // 
            chartArea1.AxisX.IsLabelAutoFit = false;
            chartArea1.AxisX.LabelStyle.Angle = -30;
            chartArea1.AxisX.LabelStyle.Format = "HH:mm:ss";
            chartArea1.AxisX.MajorGrid.LineColor = System.Drawing.Color.Gainsboro;
            chartArea1.AxisX.Title = "时间";
            chartArea1.AxisY.MajorGrid.LineColor = System.Drawing.Color.Gainsboro;
            chartArea1.AxisY.Title = "数值";
            chartArea1.Name = "ChartArea1";
            this.chart1.ChartAreas.Add(chartArea1);
            legend1.Docking = System.Windows.Forms.DataVisualization.Charting.Docking.Top;
            legend1.Name = "Legend1";
            this.chart1.Legends.Add(legend1);
            this.chart1.Location = new System.Drawing.Point(14, 62);
            this.chart1.Name = "chart1";
            this.chart1.Size = new System.Drawing.Size(1055, 360);
            this.chart1.TabIndex = 9;
            this.chart1.Text = "chart1";
            // 
            // panelStatus
            // 
            this.panelStatus.BackColor = System.Drawing.Color.White;
            this.panelStatus.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panelStatus.Controls.Add(this.lblChannelTitle);
            this.panelStatus.Controls.Add(this.lblTcpServer);
            this.panelStatus.Controls.Add(this.lblTcpClient);
            this.panelStatus.Controls.Add(this.lblSerial);
            this.panelStatus.Controls.Add(this.lblPlc);
            this.panelStatus.Controls.Add(this.lblStatsTitle);
            this.panelStatus.Controls.Add(this.lblSamples);
            this.panelStatus.Controls.Add(this.lblAlarms);
            this.panelStatus.Controls.Add(this.lblLastSample);
            this.panelStatus.Controls.Add(this.lblThreshold);
            this.panelStatus.Controls.Add(this.numThreshold);
            this.panelStatus.Controls.Add(this.labelSource);
            this.panelStatus.Controls.Add(this.cmbSource);
            this.panelStatus.Location = new System.Drawing.Point(1084, 62);
            this.panelStatus.Name = "panelStatus";
            this.panelStatus.Size = new System.Drawing.Size(552, 360);
            this.panelStatus.TabIndex = 10;
            // 
            // lblChannelTitle
            // 
            this.lblChannelTitle.AutoSize = true;
            this.lblChannelTitle.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Bold);
            this.lblChannelTitle.Location = new System.Drawing.Point(16, 12);
            this.lblChannelTitle.Name = "lblChannelTitle";
            this.lblChannelTitle.Size = new System.Drawing.Size(86, 21);
            this.lblChannelTitle.TabIndex = 0;
            this.lblChannelTitle.Text = "通道状态";
            // 
            // lblTcpServer
            // 
            this.lblTcpServer.AutoSize = true;
            this.lblTcpServer.ForeColor = System.Drawing.Color.DimGray;
            this.lblTcpServer.Location = new System.Drawing.Point(16, 52);
            this.lblTcpServer.Name = "lblTcpServer";
            this.lblTcpServer.Size = new System.Drawing.Size(134, 18);
            this.lblTcpServer.TabIndex = 1;
            this.lblTcpServer.Text = "● TCP 服务端：—";
            // 
            // lblTcpClient
            // 
            this.lblTcpClient.AutoSize = true;
            this.lblTcpClient.ForeColor = System.Drawing.Color.DimGray;
            this.lblTcpClient.Location = new System.Drawing.Point(16, 92);
            this.lblTcpClient.Name = "lblTcpClient";
            this.lblTcpClient.Size = new System.Drawing.Size(134, 18);
            this.lblTcpClient.TabIndex = 2;
            this.lblTcpClient.Text = "● TCP 客户端：—";
            // 
            // lblSerial
            // 
            this.lblSerial.AutoSize = true;
            this.lblSerial.ForeColor = System.Drawing.Color.DimGray;
            this.lblSerial.Location = new System.Drawing.Point(16, 132);
            this.lblSerial.Name = "lblSerial";
            this.lblSerial.Size = new System.Drawing.Size(98, 18);
            this.lblSerial.TabIndex = 3;
            this.lblSerial.Text = "● 串口：—";
            // 
            // lblPlc
            // 
            this.lblPlc.AutoSize = true;
            this.lblPlc.ForeColor = System.Drawing.Color.DimGray;
            this.lblPlc.Location = new System.Drawing.Point(16, 172);
            this.lblPlc.Name = "lblPlc";
            this.lblPlc.Size = new System.Drawing.Size(86, 18);
            this.lblPlc.TabIndex = 4;
            this.lblPlc.Text = "● PLC：—";
            // 
            // lblStatsTitle
            // 
            this.lblStatsTitle.AutoSize = true;
            this.lblStatsTitle.Font = new System.Drawing.Font("宋体", 10.5F, System.Drawing.FontStyle.Bold);
            this.lblStatsTitle.Location = new System.Drawing.Point(16, 214);
            this.lblStatsTitle.Name = "lblStatsTitle";
            this.lblStatsTitle.Size = new System.Drawing.Size(86, 21);
            this.lblStatsTitle.TabIndex = 5;
            this.lblStatsTitle.Text = "采集统计";
            // 
            // lblSamples
            // 
            this.lblSamples.AutoSize = true;
            this.lblSamples.Location = new System.Drawing.Point(16, 252);
            this.lblSamples.Name = "lblSamples";
            this.lblSamples.Size = new System.Drawing.Size(116, 18);
            this.lblSamples.TabIndex = 6;
            this.lblSamples.Text = "采样次数：0";
            // 
            // lblAlarms
            // 
            this.lblAlarms.AutoSize = true;
            this.lblAlarms.Location = new System.Drawing.Point(16, 292);
            this.lblAlarms.Name = "lblAlarms";
            this.lblAlarms.Size = new System.Drawing.Size(116, 18);
            this.lblAlarms.TabIndex = 7;
            this.lblAlarms.Text = "报警次数：0";
            // 
            // lblLastSample
            // 
            this.lblLastSample.AutoSize = true;
            this.lblLastSample.ForeColor = System.Drawing.Color.DimGray;
            this.lblLastSample.Location = new System.Drawing.Point(16, 330);
            this.lblLastSample.Name = "lblLastSample";
            this.lblLastSample.Size = new System.Drawing.Size(188, 18);
            this.lblLastSample.TabIndex = 8;
            this.lblLastSample.Text = "最后采样：—";
            // 
            // lblThreshold
            // 
            this.lblThreshold.AutoSize = true;
            this.lblThreshold.Location = new System.Drawing.Point(300, 214);
            this.lblThreshold.Name = "lblThreshold";
            this.lblThreshold.Size = new System.Drawing.Size(170, 18);
            this.lblThreshold.TabIndex = 9;
            this.lblThreshold.Text = "浮点超限阈值：";
            // 
            // numThreshold
            // 
            this.numThreshold.DecimalPlaces = 1;
            this.numThreshold.Increment = new decimal(new int[] { 10, 0, 0, 0 });
            this.numThreshold.Location = new System.Drawing.Point(300, 248);
            this.numThreshold.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this.numThreshold.Name = "numThreshold";
            this.numThreshold.Size = new System.Drawing.Size(140, 28);
            this.numThreshold.TabIndex = 10;
            this.numThreshold.Value = new decimal(new int[] { 100, 0, 0, 0 });
            // 
            // labelSource
            // 
            this.labelSource.AutoSize = true;
            this.labelSource.Location = new System.Drawing.Point(300, 292);
            this.labelSource.Name = "labelSource";
            this.labelSource.Size = new System.Drawing.Size(80, 18);
            this.labelSource.TabIndex = 11;
            this.labelSource.Text = "数据源：";
            // 
            // cmbSource
            // 
            this.cmbSource.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbSource.FormattingEnabled = true;
            this.cmbSource.Location = new System.Drawing.Point(368, 288);
            this.cmbSource.Name = "cmbSource";
            this.cmbSource.Size = new System.Drawing.Size(150, 26);
            this.cmbSource.TabIndex = 12;
            // 
            // labelGrid
            // 
            this.labelGrid.AutoSize = true;
            this.labelGrid.Location = new System.Drawing.Point(14, 436);
            this.labelGrid.Name = "labelGrid";
            this.labelGrid.Size = new System.Drawing.Size(98, 18);
            this.labelGrid.TabIndex = 11;
            this.labelGrid.Text = "当前点位值";
            // 
            // dataGridView1
            // 
            this.dataGridView1.AllowUserToAddRows = false;
            this.dataGridView1.AllowUserToDeleteRows = false;
            this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Location = new System.Drawing.Point(14, 468);
            this.dataGridView1.MultiSelect = false;
            this.dataGridView1.Name = "dataGridView1";
            this.dataGridView1.ReadOnly = true;
            this.dataGridView1.RowHeadersWidth = 51;
            this.dataGridView1.RowTemplate.Height = 28;
            this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridView1.Size = new System.Drawing.Size(740, 304);
            this.dataGridView1.TabIndex = 12;
            // 
            // labelLog
            // 
            this.labelLog.AutoSize = true;
            this.labelLog.Location = new System.Drawing.Point(772, 436);
            this.labelLog.Name = "labelLog";
            this.labelLog.Size = new System.Drawing.Size(98, 18);
            this.labelLog.TabIndex = 13;
            this.labelLog.Text = "报警与事件";
            // 
            // richTextBox1
            // 
            this.richTextBox1.BackColor = System.Drawing.Color.White;
            this.richTextBox1.Location = new System.Drawing.Point(772, 468);
            this.richTextBox1.Name = "richTextBox1";
            this.richTextBox1.ReadOnly = true;
            this.richTextBox1.Size = new System.Drawing.Size(864, 304);
            this.richTextBox1.TabIndex = 14;
            this.richTextBox1.Text = "";
            // 
            // MonitorPage
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 18F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.richTextBox1);
            this.Controls.Add(this.labelLog);
            this.Controls.Add(this.dataGridView1);
            this.Controls.Add(this.labelGrid);
            this.Controls.Add(this.panelStatus);
            this.Controls.Add(this.chart1);
            this.Controls.Add(this.lblAcquireState);
            this.Controls.Add(this.btnExport);
            this.Controls.Add(this.btnRefreshStatus);
            this.Controls.Add(this.btnStop);
            this.Controls.Add(this.btnPause);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.checkDemo);
            this.Controls.Add(this.numInterval);
            this.Controls.Add(this.labelInterval);
            this.Name = "MonitorPage";
            this.Size = new System.Drawing.Size(1650, 792);
            ((System.ComponentModel.ISupportInitialize)(this.numInterval)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.chart1)).EndInit();
            this.panelStatus.ResumeLayout(false);
            this.panelStatus.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numThreshold)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label labelInterval;
        private System.Windows.Forms.NumericUpDown numInterval;
        private System.Windows.Forms.CheckBox checkDemo;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnPause;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.Button btnRefreshStatus;
        private System.Windows.Forms.Button btnExport;
        private System.Windows.Forms.Label lblAcquireState;
        private System.Windows.Forms.DataVisualization.Charting.Chart chart1;
        private System.Windows.Forms.Panel panelStatus;
        private System.Windows.Forms.Label lblChannelTitle;
        private System.Windows.Forms.Label lblTcpServer;
        private System.Windows.Forms.Label lblTcpClient;
        private System.Windows.Forms.Label lblSerial;
        private System.Windows.Forms.Label lblPlc;
        private System.Windows.Forms.Label lblStatsTitle;
        private System.Windows.Forms.Label lblSamples;
        private System.Windows.Forms.Label lblAlarms;
        private System.Windows.Forms.Label lblLastSample;
        private System.Windows.Forms.Label lblThreshold;
        private System.Windows.Forms.NumericUpDown numThreshold;
        private System.Windows.Forms.Label labelSource;
        private System.Windows.Forms.ComboBox cmbSource;
        private System.Windows.Forms.Label labelGrid;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Label labelLog;
        private System.Windows.Forms.RichTextBox richTextBox1;
    }
}
