using _1;
using _1.Helper;
using _1.Pages;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SmokeTest
{
    /// <summary>
    /// 功能测试工具：直接引用主程序集，逐个按钮 / 逐个 Helper 跑真实业务路径，
    /// 结果写到 _smoke\测试报告.md。仅用于开发期回归，不参与发布。
    /// </summary>
    internal static class Program
    {
        private static readonly string MainBin = @"C:\Users\zjl15\Desktop\1\1\bin\Debug";
        private static readonly string ReportPath = @"C:\Users\zjl15\Desktop\1\_smoke\测试报告.md";

        private static readonly List<string> Lines = new List<string>();
        private static readonly List<string> Failures = new List<string>();
        private static int _pass;
        private static int _fail;

        [STAThread]
        private static void Main()
        {
            // 主程序集在另一个目录，运行时按文件名去主输出目录加载依赖（SQLite / Newtonsoft / S7netplus 等）
            AppDomain.CurrentDomain.AssemblyResolve += ResolveDependency;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 测试期间自动关闭弹窗，保证无人值守也能跑完
            StartDialogCloser();

            var form = new Form1();
            // 最小化 + 不占任务栏，测试运行时尽量不打扰桌面
            form.ShowInTaskbar = false;
            form.WindowState = FormWindowState.Minimized;
            form.Shown += async (s, e) =>
            {
                try
                {
                    await RunAll(form);
                }
                catch (Exception ex)
                {
                    Record(false, "测试框架", "未捕获异常：" + ex.Message);
                }

                WriteReport();
                form.Close();
                Application.Exit();
            };

            Application.Run(form);
        }

        private static Assembly ResolveDependency(object sender, ResolveEventArgs args)
        {
            var name = new AssemblyName(args.Name).Name;
            var path = Path.Combine(MainBin, name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        }

        #region 测试主流程

        private static async Task RunAll(Form1 form)
        {
            Lines.Add("# 功能测试报告");
            Lines.Add("");
            Lines.Add("执行时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Lines.Add("");
            Lines.Add("| 结果 | 用例 | 说明 |");
            Lines.Add("|---|---|---|");

            await Case("配置读写 AppConfigHelper", TestConfig);
            await Case("数据库连接与查询", TestDatabase);
            await Case("TCP 服务端 + 客户端 本地闭环收发", TestTcpLoop);
            await Case("Modbus 主站 读寄存器 / 读线圈 / 写寄存器（本地模拟从站）", TestModbus);
            await Case("串口端口枚举", TestSerialPorts);
            await Case("HTTP 请求失败路径（地址不可达）", TestHttpFailure);

            await Case("按钮1 员工页面", () => ClickButton(form, "button1"));
            await Case("按钮2 数据页面", () => ClickButton(form, "button2"));
            await Case("按钮3 通讯页面", () => ClickButton(form, "button3"));
            await Case("按钮4 登录页面", () => ClickButton(form, "button4"));
            await Case("按钮5 监控页面", () => ClickButton(form, "button5"));
            await Case("按钮6 帮助页面", () => ClickButton(form, "button6"));
            await Case("按钮7 上位机程序", () => ClickButton(form, "button7"));

            await Case("权限：未登录时启停按钮应禁用", () => TestPermissionGate(form));
            await Case("权限：管理员空闲时仅【启动】可用", () => TestPermissionGranted(form));
            await Case("采集：启动 / 暂停 / 终止 全流程", () => TestAcquireFlow(form));
            await Case("导航一致性：按钮文案 ↔ 实际页面类型", () => TestNavigationMapping(form));
            await Case("关窗释放：页面实例全部 Dispose", () => TestDispose(form));
        }

        private static async Task Case(string name, Func<Task> body)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                await body();
                sw.Stop();
                Record(true, name, "耗时 " + sw.ElapsedMilliseconds + " ms");
                LogHelper2.Info("[SmokeTest] 通过：" + name);
            }
            catch (Exception ex)
            {
                sw.Stop();
                Record(false, name, ex.Message);
                Failures.Add(name + " -> " + ex.Message);
                LogHelper2.Error("[SmokeTest] 失败：" + name + " -> " + ex);
            }
        }

        private static void Record(bool ok, string name, string detail)
        {
            if (ok) _pass++; else _fail++;
            Lines.Add(string.Format("| {0} | {1} | {2} |", ok ? "✅ 通过" : "❌ 失败", name, detail.Replace("|", "/")));
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        #endregion

        #region 后端功能用例

        /// <summary>配置读写：写临时键 → 读回比对</summary>
        private static Task TestConfig()
        {
            var key = "SmokeTestKey";
            var value = "ok_" + DateTime.Now.Ticks;

            var written = AppConfigHelper.Set(key, value);
            Assert(written, "写入配置失败（App.config 可能无写权限）");
            Assert(AppConfigHelper.Get(key, "") == value, "读回的值与写入不一致");
            Assert(AppConfigHelper.GetInt(key, 7) == 7, "非数字键转 int 应回退默认值");
            return Task.CompletedTask;
        }

        /// <summary>数据库：连接自检（SqlSugarHelper 是 internal，只能反射调用）</summary>
        private static Task TestDatabase()
        {
            var type = typeof(Form1).Assembly.GetType("_1.SqlHepler.SqlSugarHelper");
            Assert(type != null, "找不到 SqlSugarHelper 类型");

            var testMethod = type.GetMethod("TestConnection", BindingFlags.Public | BindingFlags.Static);
            Assert(testMethod != null, "TestConnection 方法不存在");

            object[] args = { null };
            var ok = (bool)testMethod.Invoke(null, args);
            var message = args[0] == null ? "(无消息)" : args[0].ToString();
            Assert(ok, "数据库连接失败：" + message);
            Assert(message.Contains("employee"), "自检结果里应包含 employee 表信息：" + message);

            LogHelper2.Info("[SmokeTest] 数据库自检：" + message);
            return Task.CompletedTask;
        }

        /// <summary>TCP：本地起服务端，客户端连上并发消息，双向都要收到，最后校验停止状态</summary>
        private static async Task TestTcpLoop()
        {
            const int port = 18777;
            var serverReceived = new List<string>();

            var started = await TcpServerHelper.StartAsync("127.0.0.1", port,
                (peer, text) => { lock (serverReceived) serverReceived.Add(peer + "|" + text); },
                peers => { });
            Assert(started, "TCP 服务端启动失败");

            try
            {
                var clientReceived = new List<string>();
                await TcpClientHelper.ConnectAsync("127.0.0.1", port, 5000,
                    text => { lock (clientReceived) clientReceived.Add(text); },
                    reason => { });
                Assert(TcpClientHelper.IsConnected, "客户端未连接");

                await TcpClientHelper.SendAsync("PING-SMOKE");
                await Task.Delay(600);
                lock (serverReceived)
                {
                    Assert(serverReceived.Any(m => m.Contains("PING-SMOKE")), "服务端未收到 PING-SMOKE");
                }

                Assert(TcpServerHelper.PeerCount == 1, "在线客户端数应为 1，实际 " + TcpServerHelper.PeerCount);

                await TcpServerHelper.SendAsync("PONG-SMOKE");
                await Task.Delay(600);
                lock (clientReceived)
                {
                    Assert(clientReceived.Any(m => m.Contains("PONG-SMOKE")), "客户端未收到 PONG-SMOKE");
                }

                Assert(TcpServerHelper.ReceivedBytes > 0 && TcpServerHelper.SentBytes > 0, "字节统计未累加");
            }
            finally
            {
                TcpClientHelper.Close();
                TcpServerHelper.Stop();
                await Task.Delay(200);
                Assert(!TcpServerHelper.IsRunning, "停止后服务端状态仍为运行中");
            }
        }

        /// <summary>Modbus：本地最小从站验证 FC03 / FC04 / FC01 / FC06 / FC05 与异常码</summary>
        private static async Task TestModbus()
        {
            const int port = 15020;
            var regs = new ushort[] { 111, 222, 333, 444, 555 };

            using (var slave = new FakeModbusSlave(port, regs))
            {
                slave.Start();
                await Task.Delay(300);

                var master = new ModbusTcpMaster("127.0.0.1", port, 1, 3000);
                master.Connect();
                try
                {
                    var holding = master.ReadHoldingRegisters(0, 3);
                    Assert(holding.Length == 3 && holding[0] == 111 && holding[2] == 333,
                        "FC03 结果不正确：" + string.Join(",", holding));

                    var input = master.ReadInputRegisters(0, 2);
                    Assert(input[0] == 111 && input[1] == 222, "FC04 结果不正确");

                    var coils = master.ReadCoils(0, 4);
                    Assert(coils.Length == 4 && coils[0] && !coils[1], "FC01 结果不正确");

                    master.WriteSingleRegister(2, 999);
                    await Task.Delay(200);
                    Assert(slave.LastWriteAddress == 2 && slave.LastWriteValue == 999,
                        "FC06 未到达从站（收到 " + slave.LastWriteAddress + "=" + slave.LastWriteValue + "）");

                    var afterWrite = master.ReadHoldingRegisters(2, 1);
                    Assert(afterWrite[0] == 999, "写入后回读不是 999");

                    master.WriteSingleCoil(1, true);
                    await Task.Delay(200);
                    Assert(slave.LastCoilAddress == 1 && slave.LastCoilValue, "FC05 未到达从站");

                    // 地址超出从站范围 → 从站返回异常码 02，主站应转成可读提示
                    try
                    {
                        master.ReadHoldingRegisters(10, 2);
                        throw new Exception("异常响应未抛出");
                    }
                    catch (Exception ex)
                    {
                        Assert(ex.Message.Contains("异常") || ex.Message.Contains("02"),
                            "异常码提示不明确：" + ex.Message);
                    }
                }
                finally
                {
                    master.Dispose();
                }
            }
        }

        private static Task TestSerialPorts()
        {
            var ports = SerialHelper.GetPortNames();
            Assert(ports != null, "端口枚举返回 null");
            LogHelper2.Info("[SmokeTest] 可用串口：" + (ports.Count == 0 ? "无" : string.Join(",", ports)));
            return Task.CompletedTask;
        }

        /// <summary>HTTP：请求未监听端口，应返回失败结果而不是异常</summary>
        private static async Task TestHttpFailure()
        {
            var helper = new HttpCommHelper(text => { }, text => { }, 3);
            var result = await helper.GetAsync("http://127.0.0.1:15021/");
            Assert(result != null, "HTTP 未返回结果对象");
            Assert(!result.Success, "不可达地址应返回失败");
            Assert(!string.IsNullOrEmpty(result.Error), "失败时 Error 不应为空");
        }

        #endregion

        #region 界面 / 导航用例

        private static Button GetButton(Form1 form, string name)
        {
            var field = typeof(Form1).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert(field != null, "窗体上找不到控件字段 " + name);
            return (Button)field.GetValue(form);
        }

        /// <summary>点击导航按钮，等待页面加载完成</summary>
        private static async Task ClickButton(Form1 form, string name)
        {
            var button = GetButton(form, name);
            Assert(button != null, "找不到按钮 " + name);
            Assert(button.Enabled, "按钮被禁用：" + name);

            button.PerformClick();
            await Task.Delay(500);
        }

        private static UserControl CurrentPage(Form1 form)
        {
            var field = typeof(Form1).GetField("_currentPage", BindingFlags.Instance | BindingFlags.NonPublic);
            return (UserControl)field.GetValue(form);
        }

        private static Task TestPermissionGate(Form1 form)
        {
            LoginSession.SignOut();
            form.RefreshUserHeader();

            Assert(!GetButton(form, "button8").Enabled, "未登录时【启动】应禁用");
            Assert(!GetButton(form, "button9").Enabled, "未登录时【暂停】应禁用");
            Assert(!GetButton(form, "button10").Enabled, "未登录时【终止】应禁用");
            Assert(form.Text != null, "窗体标题读取失败");
            return Task.CompletedTask;
        }

        private static Task TestPermissionGranted(Form1 form)
        {
            LoginSession.SignInSuperAdmin("000", "超级管理员", "超级管理员");
            form.RefreshUserHeader();

            // 新契约：按钮按“权限 + 采集状态”联动，空闲时只能启动
            Assert(GetButton(form, "button8").Enabled, "管理员登录且空闲时【启动】应可用");
            Assert(!GetButton(form, "button9").Enabled, "空闲时【暂停】应禁用");
            Assert(!GetButton(form, "button10").Enabled, "空闲时【终止】应禁用");
            return Task.CompletedTask;
        }

        private static async Task TestAcquireFlow(Form1 form)
        {
            var monitor = GetCachedPage<MonitorPage>(form);
            Assert(monitor != null, "监控页面实例不存在");

            GetButton(form, "button8").PerformClick();
            await Task.Delay(1800);

            var acquiring = (bool)monitor.GetType()
                .GetField("_acquiring", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(monitor);
            Assert(acquiring, "点击【启动】后应处于采集状态");

            GetButton(form, "button9").PerformClick();
            await Task.Delay(300);
            var paused = (bool)monitor.GetType()
                .GetField("_acquiring", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(monitor);
            Assert(!paused, "点击【暂停】后应停止采集");

            GetButton(form, "button10").PerformClick();
            await Task.Delay(300);
            var table = (System.Data.DataTable)monitor.GetType()
                .GetField("_table", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(monitor);
            Assert(table == null || table.Rows.Count > 0, "终止后点位表不应被清空成 0 行");
        }

        /// <summary>逐页点击后比对 _currentPage 的实际类型</summary>
        private static async Task TestNavigationMapping(Form1 form)
        {
            var expectations = new[]
            {
                new { Button = "button1", Type = typeof(PageEmp) },
                new { Button = "button2", Type = typeof(DataPage) },
                new { Button = "button3", Type = typeof(CommunicationPage) },
                new { Button = "button4", Type = typeof(UserPage2) },
                new { Button = "button5", Type = typeof(MonitorPage) },
                new { Button = "button6", Type = typeof(HelperPage) },
                new { Button = "button7", Type = typeof(IntroductionPage) }
            };

            foreach (var item in expectations)
            {
                GetButton(form, item.Button).PerformClick();
                await Task.Delay(300);

                var page = CurrentPage(form);
                Assert(page != null, item.Button + " 点击后没有页面");
                Assert(page.GetType() == item.Type,
                    item.Button + " 打开的是 " + page.GetType().Name + "，期望 " + item.Type.Name);
            }
        }

        private static Task TestDispose(Form1 form)
        {
            // 主窗体改为“每个页面一个实例字段”，这里按字段类型找出所有已创建的页面实例
            var pageFields = typeof(Form1)
                .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .Where(f => typeof(UserControl).IsAssignableFrom(f.FieldType))
                .ToArray();

            var created = pageFields
                .Select(f => f.GetValue(form))
                .OfType<UserControl>()
                .Count(p => p != null && !p.IsDisposed);
            Assert(created > 0, "没有已创建的页面实例，无法验证释放");

            form.Close();
            Application.DoEvents();
            Thread.Sleep(200);

            var remaining = pageFields
                .Select(f => f.GetValue(form))
                .OfType<UserControl>()
                .Count(p => p != null && !p.IsDisposed);
            Assert(remaining == 0, "关闭后仍有 " + remaining + " 个页面实例未释放");
            return Task.CompletedTask;
        }

        private static T GetCachedPage<T>(Form1 form) where T : UserControl
        {
            foreach (var field in typeof(Form1).GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
            {
                if (field.FieldType != typeof(T)) continue;

                var page = field.GetValue(form) as T;
                if (page != null && !page.IsDisposed) return page;
            }
            return null;
        }

        #endregion

        #region 报告与弹窗处理

        private static void WriteReport()
        {
            Lines.Add("");
            Lines.Add("**汇总：通过 " + _pass + " 项，失败 " + _fail + " 项**");

            if (Failures.Count > 0)
            {
                Lines.Add("");
                Lines.Add("## 失败明细");
                foreach (var item in Failures) Lines.Add("- " + item);
            }

            File.WriteAllLines(ReportPath, Lines, new UTF8Encoding(false));
        }

        /// <summary>后台线程定时关闭 MessageBox（窗口类名 #32770），避免弹窗阻塞测试</summary>
        private static void StartDialogCloser()
        {
            var thread = new Thread(() =>
            {
                var self = (uint)Process.GetCurrentProcess().Id;
                while (true)
                {
                    EnumWindows((h, l) =>
                    {
                        uint pid;
                        GetWindowThreadProcessId(h, out pid);
                        if (pid != self) return true;

                        var cls = new StringBuilder(64);
                        GetClassName(h, cls, cls.Capacity);
                        if (cls.ToString() == "#32770")
                        {
                            PostMessage(h, WM_COMMAND, (IntPtr)IDOK, IntPtr.Zero);
                            PostMessage(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                        }
                        return true;
                    }, IntPtr.Zero);

                    Thread.Sleep(300);
                }
            });
            thread.IsBackground = true;
            thread.Start();
        }

        private const uint WM_CLOSE = 0x0010;
        private const uint WM_COMMAND = 0x0111;
        private const int IDOK = 1;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int maxCount);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        #endregion

        #region 最小 Modbus 从站（仅测试用）

        /// <summary>
        /// 只实现测试需要的功能码：FC01 读线圈、FC03/04 读寄存器、FC05 写线圈、FC06 写寄存器、FC16 写多寄存器。
        /// 地址越界返回异常码 02，用于验证主站的异常码翻译。
        /// </summary>
        private sealed class FakeModbusSlave : IDisposable
        {
            private readonly int _port;
            private readonly ushort[] _regs;
            private readonly bool[] _coils = new bool[64];
            private TcpListener _listener;
            private volatile bool _running;

            public int LastWriteAddress = -1;
            public ushort LastWriteValue;
            public int LastCoilAddress = -1;
            public bool LastCoilValue;

            public FakeModbusSlave(int port, ushort[] regs)
            {
                _port = port;
                _regs = regs;
                _coils[0] = true;   // 线圈 0 置 ON，用来验证 FC01 的位解析
                _coils[2] = true;
            }

            public void Start()
            {
                _listener = new TcpListener(IPAddress.Loopback, _port);
                _listener.Start();
                _running = true;
                Task.Run(AcceptLoop);
            }

            private async Task AcceptLoop()
            {
                while (_running)
                {
                    try
                    {
                        var client = await _listener.AcceptTcpClientAsync();
                        var ignored = Task.Run(() => HandleClient(client));
                    }
                    catch
                    {
                        if (!_running) return;
                        await Task.Delay(200);
                    }
                }
            }

            private void HandleClient(TcpClient client)
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    while (_running)
                    {
                        var request = ReadExactly(stream, 12);
                        if (request == null) return;

                        int tid = (request[0] << 8) | request[1];
                        byte unit = request[6];
                        byte fc = request[7];
                        int address = (request[8] << 8) | request[9];
                        int quantity = (request[10] << 8) | request[11];

                        byte[] pdu;
                        if (fc == 0x03 || fc == 0x04)
                        {
                            if (address + quantity > _regs.Length) { pdu = ExceptionPdu(fc, 0x02); }
                            else
                            {
                                var body = new byte[quantity * 2];
                                for (int i = 0; i < quantity; i++)
                                {
                                    body[i * 2] = (byte)(_regs[address + i] >> 8);
                                    body[i * 2 + 1] = (byte)(_regs[address + i] & 0xFF);
                                }
                                pdu = DataPdu(fc, body);
                            }
                        }
                        else if (fc == 0x01)
                        {
                            int byteCount = (quantity + 7) / 8;
                            var body = new byte[byteCount];
                            for (int i = 0; i < quantity && address + i < _coils.Length; i++)
                                if (_coils[address + i]) body[i / 8] |= (byte)(1 << (i % 8));
                            pdu = DataPdu(fc, body);
                        }
                        else if (fc == 0x06)
                        {
                            LastWriteAddress = address;
                            LastWriteValue = (ushort)quantity;
                            if (address < _regs.Length) _regs[address] = (ushort)quantity;
                            pdu = EchoPdu(fc, address, quantity);
                        }
                        else if (fc == 0x05)
                        {
                            LastCoilAddress = address;
                            LastCoilValue = quantity == 0xFF00;
                            if (address < _coils.Length) _coils[address] = LastCoilValue;
                            pdu = EchoPdu(fc, address, quantity);
                        }
                        else if (fc == 0x10)
                        {
                            // 写多寄存器：请求体不是 12 字节，这里简单丢弃后续数据，仅回显头部地址与数量
                            var rest = ReadExactly(stream, quantity * 2 + 1);
                            for (int i = 0; i < quantity && rest != null && address + i < _regs.Length; i++)
                            {
                                _regs[address + i] = (ushort)((rest[1 + i * 2] << 8) | rest[2 + i * 2]);
                            }
                            pdu = EchoPdu(fc, address, quantity);
                        }
                        else
                        {
                            pdu = ExceptionPdu(fc, 0x01);
                        }

                        var frame = new byte[7 + pdu.Length];
                        frame[0] = (byte)(tid >> 8);
                        frame[1] = (byte)(tid & 0xFF);
                        frame[2] = 0;
                        frame[3] = 0;
                        frame[4] = (byte)((pdu.Length + 1) >> 8);
                        frame[5] = (byte)((pdu.Length + 1) & 0xFF);
                        frame[6] = unit;
                        Array.Copy(pdu, 0, frame, 7, pdu.Length);

                        stream.Write(frame, 0, frame.Length);
                    }
                }
            }

            private static byte[] DataPdu(byte fc, byte[] body)
            {
                var pdu = new byte[2 + body.Length];
                pdu[0] = fc;
                pdu[1] = (byte)body.Length;
                Array.Copy(body, 0, pdu, 2, body.Length);
                return pdu;
            }

            private static byte[] EchoPdu(byte fc, int address, int value)
            {
                return new byte[] { fc, (byte)(address >> 8), (byte)(address & 0xFF), (byte)(value >> 8), (byte)(value & 0xFF) };
            }

            private static byte[] ExceptionPdu(byte fc, byte code)
            {
                return new byte[] { (byte)(fc | 0x80), code };
            }

            private static byte[] ReadExactly(Stream stream, int count)
            {
                var buffer = new byte[count];
                int offset = 0;
                while (offset < count)
                {
                    int read = stream.Read(buffer, offset, count - offset);
                    if (read <= 0) return null;
                    offset += read;
                }
                return buffer;
            }

            public void Dispose()
            {
                _running = false;
                try { if (_listener != null) _listener.Stop(); } catch { }
            }
        }

        #endregion
    }
}
