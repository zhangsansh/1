using _1.Helper;
using _1.SqlHepler;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace _1.Pages
{
    /// <summary>
    /// 帮助页面：功能目录 + 使用说明 + 通讯调试要点 + 配置项说明 + 常见问题 + 运行环境信息。
    /// </summary>
    /// <summary>
    /// 帮助页面：目录树 + 章节文档 + 运行环境信息 + 常用入口（日志目录、程序目录）。
    /// </summary>
    public partial class HelperPage : UserControl
    {
        private const string HeadingMark = "## ";
        private const string SubHeadingMark = "### ";
        private const string BulletMark = "- ";

        private readonly Dictionary<string, string> _sections = new Dictionary<string, string>();

        public HelperPage()
        {
            InitializeComponent();
            BuildSections();

            this.Load += HelperPage_Load;
            treeView1.AfterSelect += (s, e) => RenderNode(e.Node);
            btnSearch.Click += (s, e) => SearchSections();
            txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SearchSections();
                }
            };
            btnOpenLog.Click += (s, e) => OpenFolder(LogHelper2.LogDirectory);
            btnOpenDb.Click += (s, e) => OpenFolder(AppContext.BaseDirectory);
            btnCopyEnv.Click += (s, e) => CopyEnvInfo();
            btnRefreshEnv.Click += (s, e) => RefreshEnvInfo();
        }

        #region 生命周期

        private void HelperPage_Load(object sender, EventArgs e)
        {
            InitializePage();
        }

        public void InitializePage()
        {
            BuildTree();
            RefreshEnvInfo();

            if (treeView1.Nodes.Count > 0)
            {
                var root = treeView1.Nodes[0];
                treeView1.SelectedNode = root.Nodes.Count > 0 ? root.Nodes[0] : root;
            }
            else
                RenderPlain("帮助内容加载失败。", Color.Crimson);

            LogHelper2.Info("帮助页面加载完成");
        }

        #endregion

        #region 目录树

        private void BuildTree()
        {
            treeView1.BeginUpdate();
            treeView1.Nodes.Clear();

            var root = new TreeNode("使用帮助");
            root.NodeFont = new Font("宋体", 10F, FontStyle.Bold);

            var groups = new[]
            {
                new { Key = "start", Text = "快速开始", Children = new[] { "start-login", "start-pages" } },
                new { Key = "pages", Text = "页面说明", Children = new string[0] },
                new { Key = "comm", Text = "通讯调试", Children = new[] { "comm-tcp", "comm-serial", "comm-http", "comm-plc", "comm-modbus" } },
                new { Key = "config", Text = "配置项说明", Children = new string[0] },
                new { Key = "faq", Text = "常见问题", Children = new string[0] },
                new { Key = "about", Text = "版本信息", Children = new string[0] }
            };

            foreach (var g in groups)
            {
                var node = new TreeNode(g.Text) { Name = g.Key, Tag = g.Key };
                foreach (var childKey in g.Children)
                {
                    var child = new TreeNode(TitleOf(childKey)) { Name = childKey, Tag = childKey };
                    node.Nodes.Add(child);
                }
                root.Nodes.Add(node);
            }

            treeView1.Nodes.Add(root);
            root.Expand();
            treeView1.EndUpdate();
        }

        private string TitleOf(string key)
        {
            switch (key)
            {
                case "start-login": return "登录与账号";
                case "start-pages": return "页面导航";
                case "comm-tcp": return "TCP 服务端 / 客户端";
                case "comm-serial": return "串口通讯";
                case "comm-http": return "HTTP 请求";
                case "comm-plc": return "PLC（S7）通讯";
                case "comm-modbus": return "Modbus TCP 通讯";
                default: return key;
            }
        }

        private void RenderNode(TreeNode node)
        {
            if (node == null || node.Tag == null) return;

            RenderSection(node.Tag.ToString());
        }

        private void SearchSections()
        {
            var keyword = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(keyword))
            {
                lblTip.Text = "请输入关键词后再搜索";
                lblTip.ForeColor = Color.DarkOrange;
                return;
            }

            var hits = new List<TreeNode>();
            CollectHits(treeView1.Nodes, keyword, hits);

            if (hits.Count == 0)
            {
                lblTip.Text = "未找到包含“" + keyword + "”的章节";
                lblTip.ForeColor = Color.Crimson;
                MessageBox.Show("没有找到包含“" + keyword + "”的帮助内容。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            lblTip.Text = "共匹配 " + hits.Count + " 个章节，已定位到第一个";
            lblTip.ForeColor = Color.DimGray;
            treeView1.SelectedNode = hits[0];
            treeView1.Focus();
        }

        private void CollectHits(TreeNodeCollection nodes, string keyword, List<TreeNode> hits)
        {
            foreach (TreeNode node in nodes)
            {
                if (node.Tag != null)
                {
                    var content = _sections.ContainsKey(node.Tag.ToString()) ? _sections[node.Tag.ToString()] : string.Empty;
                    if (content.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                        hits.Add(node);
                }
                if (node.Nodes.Count > 0)
                    CollectHits(node.Nodes, keyword, hits);
            }
        }

        #endregion

        #region 内容渲染

        private void RenderSection(string key)
        {
            var content = _sections.ContainsKey(key) ? _sections[key] : null;
            if (content == null)
            {
                RenderPlain("该章节暂无内容。", Color.DimGray);
                return;
            }

            richContent.Clear();
            richContent.SelectionStart = 0;

            foreach (var rawLine in content.Split('\n'))
            {
                var line = rawLine.TrimEnd('\r');
                if (line.Length == 0)
                {
                    AppendLine(string.Empty, new Font("宋体", 9F), Color.Black, 0);
                    continue;
                }

                if (line.StartsWith(HeadingMark))
                {
                    AppendLine(line.Substring(HeadingMark.Length), new Font("宋体", 13F, FontStyle.Bold), Color.FromArgb(0, 70, 140), 0);
                    AppendLine(string.Empty, new Font("宋体", 9F), Color.Black, 0);
                }
                else if (line.StartsWith(SubHeadingMark))
                {
                    AppendLine(line.Substring(SubHeadingMark.Length), new Font("宋体", 11F, FontStyle.Bold), Color.FromArgb(0, 100, 160), 0);
                }
                else if (line.StartsWith(BulletMark))
                {
                    AppendLine("• " + line.Substring(BulletMark.Length), new Font("宋体", 10F), Color.FromArgb(50, 50, 50), 18);
                }
                else
                {
                    AppendLine(line, new Font("宋体", 10F), Color.FromArgb(40, 40, 40), 0);
                }
            }

            richContent.SelectionStart = 0;
            richContent.ScrollToCaret();
        }

        private void AppendLine(string text, Font font, Color color, int indent)
        {
            richContent.SelectionStart = richContent.TextLength;
            richContent.SelectionFont = font;
            richContent.SelectionColor = color;
            richContent.SelectionIndent = indent;
            richContent.AppendText(text + Environment.NewLine);
        }

        private void RenderPlain(string text, Color color)
        {
            richContent.Clear();
            richContent.SelectionStart = 0;
            richContent.SelectionFont = new Font("宋体", 10F);
            richContent.SelectionColor = color;
            richContent.AppendText(text);
        }

        #endregion

        #region 环境信息

        private void RefreshEnvInfo()
        {
            var sb = new StringBuilder();
            sb.AppendLine("程序目录：" + AppContext.BaseDirectory);
            sb.AppendLine("数据库：" + SqlSugarHelper.DatabasePath);
            sb.AppendLine("日志目录：" + LogHelper2.LogDirectory);
            sb.AppendLine("当前日志：" + Path.GetFileName(LogHelper2.CurrentLogFile));
            sb.AppendLine("日志级别：" + LogHelper2.MinLevel + "（LogMinLevel）");
            sb.AppendLine("OS：" + Environment.OSVersion.VersionString);
            sb.AppendLine("运行时：" + RuntimeVersion());
            sb.AppendLine("进程架构：" + (Environment.Is64BitProcess ? "64 位" : "32 位"));
            sb.AppendLine("监控数据源：" + AppConfigHelper.Get("MonitorSource", "PLC"));
            sb.AppendLine("当前时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            SqlSugarHelper.TestConnection(out string dbMessage);
            sb.AppendLine("数据库连通性：" + dbMessage);

            var login = LoginSession.IsLoggedIn
                ? (string.IsNullOrEmpty(LoginSession.UserName) ? "未命名用户" : LoginSession.UserName)
                  + "（" + (string.IsNullOrEmpty(LoginSession.Permission) ? "未知权限" : LoginSession.Permission) + "）"
                : "未登录（界面默认演示账号）";

            sb.AppendLine("当前登录：" + login);

            richEnv.Text = sb.ToString();
            richEnv.SelectionStart = 0;
        }

        private string RuntimeVersion()
        {
            try
            {
                var target = AppDomain.CurrentDomain.SetupInformation.TargetFrameworkName;
                var clr = ".NET CLR " + Environment.Version;
                return string.IsNullOrEmpty(target) ? clr : target + "（" + clr + "）";
            }
            catch
            {
                return "未知";
            }
        }

        private void CopyEnvInfo()
        {
            try
            {
                Clipboard.SetText(richEnv.Text);
                lblTip.Text = "环境信息已复制到剪贴板";
                lblTip.ForeColor = Color.SeaGreen;
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenFolder(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path)) path = AppContext.BaseDirectory;
                if (!Directory.Exists(path))
                {
                    MessageBox.Show("目录不存在：" + path, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开目录失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region 文本内容

        private void BuildSections()
        {
            _sections["start"] = @"## 快速开始
本软件是员工 / 部门 / 产线 / 薪资管理 + 工业通讯调试的一体化上位机程序。

- 第 1 步：点击顶部【登录页面】，使用工号 + 密码登录；管理员账号为 admin / admin123。
- 第 2 步：点击【员工页面】查看员工台账，可按工号、姓名、角色、产线、岗位多条件组合查询。
- 第 3 步：点击【数据页面】查看部门占比、产线人数、岗位人数、工资区间四张统计图。
- 第 4 步：点击【通讯页面】建立 TCP / 串口 / HTTP / PLC 连接，进行收发调试。
- 第 5 步：点击【监控页面】启动采集，观察趋势曲线、点位值与报警。
- 顶部【启动 / 暂停 / 终止】按钮可直接控制监控页面的采集，无需先切换页面。

提示：所有页面使用缓存方式切换，首次打开后再次切换不会重建，数据会保留。";

            _sections["start-login"] = @"## 登录与账号
- 工号 + 密码登录，账号数据来自数据库视图 v_emp_user。
- 超级管理员固定账号：admin / admin123，权限显示为“超级管理员”。
- 普通用户登录成功后自动回填姓名、岗位、产线信息。
- 登录状态记录在 LoginSession，可用于后续权限判断。
- 员工列表来源视图：v_emp_user2（工号、姓名、部门、岗位、产线）。";

            _sections["start-pages"] = @"## 页面导航
顶部 7 个导航按钮一一对应下列页面，页面只创建一次，切换仅做显隐，不会重复查库或重建图表。

- 【员工页面】：员工台账表格 + 实时运行日志（日志按 Debug / Info / Warn / Error 分色显示）。
- 【数据页面】：4 张统计图，均从视图 v_emp_full 聚合得出，可在代码中调用 RefreshAllChart() 统一刷新。
- 【通讯页面】：6 个页签——TCP 服务端、串口、HTTP、PLC、TCP 客户端、Modbus。
- 【登录页面】：账号登录与用户列表；登录成功后顶部用户名、角色自动刷新。
- 【监控页面】：PLC / Modbus 实时采集、趋势曲线、点位表、报警与事件、CSV 导出。
- 【帮助页面】：当前页面，提供目录、说明、配置与常见问题。
- 【上位机程序】：程序简介与更新日志页，用于放置项目介绍与版本记录。

采集控制：【启动】切到监控页面并开始采集，【暂停】保留数据停止采集，【终止】停止并清空曲线与点位值；三个按钮只有超级管理员可用，未登录或普通用户会提示权限不足。
关闭主窗口时会依次释放所有已创建的页面，自动断开 TCP / 串口 / PLC / Modbus 连接并停止采集定时器。

补充说明：部门表（Page2）、岗位表（Page3）是早期基础数据页面，当前未挂导航按钮，后续可并入数据页面或单独放入口。";

            _sections["pages"] = @"## 页面说明

### 员工页面（PageEmp）
- 支持工号、姓名、角色、产线、岗位五个条件任意组合查询，空条件表示不过滤。
- 查询结果绑定到 DataGridView，日志区显示查询记录数等运行信息。
- 日志采用增量读取：只追加新增行，避免长时间运行后卡顿。

### 数据页面（DataPage）
- 图表 1：各部门员工占比（饼图）。
- 图表 2：各产线员工数量（柱状图）。
- 图表 3：各岗位员工数量（柱状图）。
- 图表 4：员工工资区间分布（横向条形图，区间 3000 / 3000~5000 / 5000~8000 / 8000~12000 / 12000 以上）。

### 监控页面（MonitorPage）
- 采集间隔可调（200 ~ 10000 ms），默认 1000 ms；
- 未连接 PLC 时可勾选“PLC未连接时使用模拟数据”预览界面效果，状态栏会标注“模拟”；
- 浮点超限阈值可设置，超过阈值触发一次报警（同一路不会重复刷屏）；
- 通道状态（TCP 服务端 / TCP 客户端 / 串口 / PLC）每采集周期刷新，断开或恢复都会记事件；
- 趋势最多保留最近 120 个采样点，可导出 CSV。";

            _sections["comm"] = @"## 通讯调试

### TCP 服务端（TcpServerHelper）
- 支持多客户端并发接入，在线列表实时回调；
- 支持群发（SendAsync(msg)）与定向发送（SendAsync(peerKey, msg)）；
- 停止服务时会断开全部客户端并清理资源。

### TCP 客户端（TcpClientHelper）
- 连接带超时控制，后台接收循环持续收数据；
- 被动断开（对端关闭）会回调通知界面；主动 Close 不会重复回调；
- 发送前需确认 IsConnected 为 true。

### 串口（SerialHelper）
- 打开串口时注册 DataReceived 回调，文本按 UTF-8 编码收发；
- 打开 / 关闭状态实时显示在按钮文字上；
- 端口被其它程序占用时会提示“拒绝访问”，请先在设备管理器确认端口号。

### HTTP（HttpCommHelper）
- 支持 GET / POST / PUT / DELETE / PATCH，返回 HttpResult（状态码、原因短语、响应头、正文、耗时）；
- 默认超时 15 秒，可通过 TimeoutSeconds 调整；
- 返回内容为 JSON 时可直接用 Newtonsoft.Json 解析。

### Modbus TCP（ModbusTcpMaster）
- 支持 FC01 / FC02 / FC03 / FC04 / FC05 / FC06 / FC16，地址从 0 开始计；
- 同步方法内部带超时，界面请用 Async 版本（内部 Task.Run，不阻塞 UI）；
- 提供 ToFloat32 / ToUInt32 组合寄存器的方法，适配常见“高字在前”存储；
- 异常响应会翻译成中文原因（非法地址、非法数据值、从站忙等）。";

            _sections["comm-tcp"] = @"## TCP 服务端 / 客户端
- 服务端监听地址来自配置：TcpServerIp / TcpServerPort（0.0.0.0 表示监听全部网卡）。
- 客户端目标地址来自配置：TcpClientIp / TcpClientPort。
- 常见问题：端口被占用会提示“通常每个套接字地址只允许使用一次”，换端口或结束占用进程即可。
- 收发编码统一为 UTF-8，如需十六进制报文请在发送框内自行转换。";

            _sections["comm-serial"] = @"## 串口通讯
- 参数来自配置：SerialPortName / SerialBaud / SerialDataBits / SerialStopBits / SerialParity。
- 波特率、数据位、停止位、校验位需与从站设备完全一致，否则收到乱码或超时。
- 打开前建议先刷新端口列表（串口页签的【启动】按钮即刷新端口）。";

            _sections["comm-http"] = @"## HTTP 请求
- 地址来自配置 HttpAddress，可在界面直接修改后发送。
- 支持 JSON 请求体，服务端返回的状态码与响应内容会显示在结果区。
- 失败时区分“网络异常（超时 / DNS）”与“HTTP 状态码非 2xx”，便于排查。";

            _sections["comm-plc"] = @"## PLC（S7）通讯
基于 S7netplus（S7.Net）实现，DB 块必须为标准访问（非优化访问）。

- 连接参数：PlcIp / PlcPort / PlcCpuType / PlcRack / PlcSlot / PlcDbNumber。
- 数据布局（在 PlcHelper 常量中定义，可按自己的 DB 调整）：
- 浮点 Real：DBD0 / DBD4 / DBD8 / DBD12 / DBD16，共 5 个；
- 整型 Word：DBW20 ~ DBW28，共 5 个；
- 布尔 Bool：DBX30.0 ~ DBX30.4，共 5 个；
- 读取采用“一次读整块 + 大端解析”，比逐点读取快一个数量级；
- 写入时空单元格不覆盖（float? / int? / bool? 为 null 表示跳过该点）。
- 常见错误：连接被拒多为 IP / 机架槽号不对；读取长度不足多为 DB 长度小于 31 字节。
- 通讯统计：PlcHelper.StatisticsText() 返回读 / 写 / 失败次数与最近读取耗时，通讯页面状态栏会显示。";

            _sections["comm-modbus"] = @"## Modbus TCP 通讯
基于原始 TCP 报文实现（无第三方依赖），可作为主站读取仪表、变频器、远程 IO。

- 从站参数：ModbusIp / ModbusPort / ModbusUnitId / ModbusTimeoutMs；
- 监控页面选择“Modbus TCP”后使用的起始寄存器地址：ModbusStartAddress；
- 通讯页面“Modbus通讯”页签：建立/断开连接 → 读保持寄存器(03)/输入寄存器(04)/线圈(01) → 写单个寄存器(06)/多个寄存器(16)/线圈(05)，结果表格显示 4xxxx / 3xxxx / 0xxxx 地址、十进制与十六进制值；
- 地址规则：界面显示的 4xxxx 为保持寄存器，3xxxx 为输入寄存器，0xxxx 为线圈，均对应协议里从 0 开始的偏移；输入框填的是协议偏移（0 ~ 65535），不是 4xxxx 编号；
- 一次读取上限 125 个寄存器，线圈读取上限 64 个（受 Modbus 报文长度限制）；
- 写操作支持单个寄存器（FC06）、多个寄存器（FC16，值用英文逗号分隔）、单个线圈（FC05）；
- 常见错误：异常码 02 表示地址不存在，03 表示值超范围，06 表示从站忙（稍后重试）。";

            _sections["config"] = @"## 配置项说明（App.config）
所有配置都通过 AppConfigHelper.Get / Set 读写，修改后重启程序生效。

- TcpServerIp / TcpServerPort：TCP 服务端监听地址与端口；
- TcpClientIp / TcpClientPort：TCP 客户端目标地址与端口；
- SerialPortName / SerialBaud / SerialDataBits / SerialStopBits / SerialParity：串口参数；
- HttpAddress：HTTP 调试目标地址；
- PlcIp / PlcPort：PLC 地址与端口（S7 默认 102）；
- PlcCpuType / PlcRack / PlcSlot / PlcDbNumber：PLC 型号、机架、槽号、DB 块号；
- ModbusIp / ModbusPort / ModbusUnitId / ModbusTimeoutMs / ModbusStartAddress / ModbusCount：Modbus 从站参数、监控起始地址与通讯页面默认读取数量；
- SqliteConnection：SQLite 连接串，例如 Data Source=D:\data\1.db；
- LogDirectory：日志目录，相对路径以程序目录为基准；
- LogMinLevel：日志最低级别（Debug / Info / Warn / Error），默认 Debug；
- LogKeepDays：日志保留天数，默认 30 天，启动时自动清理更早的文件；
- MonitorIntervalMs / MonitorThreshold / MonitorSource：监控页面默认采集间隔、浮点报警阈值、数据源（PLC 或 Modbus）。";

            _sections["faq"] = @"## 常见问题
- 界面表格为空：先确认数据库文件存在且视图 v_emp_full 有数据，可在本页“运行环境信息”里查看连通性。
- 日志不刷新：日志写入 logs\log_yyyyMMdd.txt，跨天会新建文件；点击【打开日志目录】确认文件是否在增长。
- PLC 读不到数据：确认 DB 块为“非优化访问”、DB 号与配置一致、块长度 ≥ 31 字节。
- 串口打不开：端口被占用或已被其它程序打开，换端口或关闭占用程序。
- TCP 客户端连不上：先启动服务端，再确认防火墙是否放行端口。
- 修改配置后没生效：App.config 修改需重启程序；运行期间可用界面上的输入框临时改参数。
- 页面切换后数据丢失：页面是缓存实例，数据应保留；若为空请检查对应页面的 Load 逻辑是否被重复执行。";

            _sections["about"] = @"## 版本信息
- 程序名称：员工信息管理系统（上位机）
- 版本：1.0
- 作者：zjl
- 技术栈：.NET Framework 4.7.2 + WinForms + SqlSugar + SQLite + S7netplus + Newtonsoft.Json
- 日志组件：LogHelper2（按天分文件，支持 Debug / Info / Warn / Error 四级）
- 说明：本页内容由 HelperPage 内置，修改 BuildSections() 即可更新帮助文档。";
        }

        #endregion
    }
}
