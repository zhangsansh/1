using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using S7.Net;

namespace _1.Helper
{
    /// <summary>PLC 连接参数</summary>
    public class PlcOptions
    {
        public string Ip { get; set; }
        public int Port { get; set; }
        public CpuType Cpu { get; set; }
        public short Rack { get; set; }
        public short Slot { get; set; }
        /// <summary>目标 DB 块号</summary>
        public int DbNumber { get; set; }

        public override string ToString()
        {
            return string.Format("{0}:{1} / {2} rack{3} slot{4} / DB{5}", Ip, Port, Cpu, Rack, Slot, DbNumber);
        }
    }

    /// <summary>一次 DB 读取的结果：5 浮点 + 5 整型 + 5 布尔</summary>
    public class PlcDbSnapshot
    {
        public float[] Floats { get; set; }
        public int[] Ints { get; set; }
        public bool[] Bools { get; set; }
    }

    /// <summary>
    /// 西门子 S7 通讯（基于 S7netplus / S7.Net）。
    /// 只使用标准访问（非优化）的 DB 块，地址布局见下方常量，改动这里即可适配自己的 DB。
    /// </summary>
    public static class PlcHelper
    {
        #region DB 数据布局（单位：字节）
        /// <summary>浮点个数</summary>
        public const int FloatCount = 5;
        /// <summary>整型（Word，16 位）个数</summary>
        public const int IntCount = 5;
        /// <summary>布尔个数（连续 bit）</summary>
        public const int BoolCount = 5;

        /// <summary>浮点起始偏移：DBD0 / DBD4 / DBD8 / DBD12 / DBD16</summary>
        public const int FloatBase = 0;
        /// <summary>整型起始偏移：DBW20 / DBW22 / DBW24 / DBW26 / DBW28</summary>
        public const int IntBase = 20;
        /// <summary>布尔起始字节：DBX30.0 ~ DBX30.4</summary>
        public const int BoolBase = 30;

        /// <summary>读取块长度（覆盖全部数据所需的最小字节数）</summary>
        public static int BlockLength
        {
            get
            {
                int a = FloatBase + FloatCount * 4;
                int b = IntBase + IntCount * 2;
                int c = BoolBase + 1;
                return Math.Max(a, Math.Max(b, c));
            }
        }
        #endregion

        private static Plc _plc;
        private static readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

        /// <summary>当前连接参数</summary>
        public static PlcOptions Options { get; private set; }

        /// <summary>最近一次失败原因，便于界面展示</summary>
        public static string LastError { get; private set; }

        /// <summary>累计成功读取次数</summary>
        public static int ReadCount { get; private set; }

        /// <summary>累计成功写入次数</summary>
        public static int WriteCount { get; private set; }

        /// <summary>累计失败次数（连接 / 读取 / 写入）</summary>
        public static int ErrorCount { get; private set; }

        /// <summary>最近一次读取耗时（毫秒）</summary>
        public static long LastReadElapsedMs { get; private set; }

        /// <summary>最近一次成功通讯时间</summary>
        public static DateTime? LastSuccessAt { get; private set; }

        public static bool IsConnected
        {
            get { return _plc != null && _plc.IsConnected; }
        }

        /// <summary>通讯统计摘要，供界面状态栏展示</summary>
        public static string StatisticsText()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendFormat("读 {0} 次 / 写 {1} 次 / 失败 {2} 次", ReadCount, WriteCount, ErrorCount);
            if (LastReadElapsedMs > 0) sb.AppendFormat("，最近读取 {0} ms", LastReadElapsedMs);
            return sb.ToString();
        }

        /// <summary>按界面 IP / 端口连接，CPU 型号、机架、槽号、DB 号从 App.config 读取</summary>
        public static async Task<bool> ConnectAsync(string ip, int port)
        {
            await _gate.WaitAsync();
            try
            {
                CloseCore();
                LastError = null;

                if (string.IsNullOrWhiteSpace(ip))
                {
                    LastError = "PLC IP 不能为空";
                    return false;
                }

                var options = LoadOptions(ip, port);
                Options = options;

                var plc = new Plc(options.Cpu, options.Ip, options.Port, options.Rack, options.Slot);
                await plc.OpenAsync(CancellationToken.None);

                _plc = plc;
                LogHelper2.Info("PLC 连接成功：" + options);
                return true;
            }
            catch (Exception ex)
            {
                ErrorCount++;
                LastError = ex.Message;
                LogHelper2.Error("PLC 连接失败：" + ex.Message, ex);
                CloseCore();
                return false;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>读取一段 DB 数据并解析为浮点 / 整型 / 布尔</summary>
        public static async Task<PlcDbSnapshot> ReadDbAsync()
        {
            await _gate.WaitAsync();
            try
            {
                var plc = _plc;
                if (plc == null || !plc.IsConnected)
                {
                    throw new InvalidOperationException("PLC 未连接，不能读取 DB");
                }

                int db = Options != null ? Options.DbNumber : 1;

                var watch = Stopwatch.StartNew();
                // 一次读整块，比逐点读快很多；S7 数据为大端（高位在前）
                byte[] raw = plc.ReadBytes(DataType.DataBlock, db, 0, BlockLength);
                if (raw == null || raw.Length < BlockLength)
                {
                    throw new InvalidOperationException("PLC 返回的数据长度不足，请检查 DB 块长度");
                }

                var snapshot = new PlcDbSnapshot
                {
                    Floats = new float[FloatCount],
                    Ints = new int[IntCount],
                    Bools = new bool[BoolCount]
                };

                for (int i = 0; i < FloatCount; i++)
                {
                    snapshot.Floats[i] = ReadReal(raw, FloatBase + i * 4);
                }
                for (int i = 0; i < IntCount; i++)
                {
                    snapshot.Ints[i] = ReadInt16(raw, IntBase + i * 2);
                }
                for (int i = 0; i < BoolCount; i++)
                {
                    snapshot.Bools[i] = ReadBit(raw, BoolBase, i);
                }

                LogHelper2.Debug(string.Format("PLC 读取 DB{0} 完成，{1} ms", db, watch.ElapsedMilliseconds));

                LastReadElapsedMs = watch.ElapsedMilliseconds;
                LastSuccessAt = DateTime.Now;
                ReadCount++;
                return snapshot;
            }
            catch (Exception ex)
            {
                ErrorCount++;
                LastError = ex.Message;
                LogHelper2.Error("PLC 读取 DB 失败：" + ex.Message, ex);
                throw;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        /// 写入 DB。数组元素为 null 表示该点位不写（避免误覆盖）。
        /// </summary>
        public static async Task<int> WriteDbAsync(float?[] floats, int?[] ints, bool?[] bools)
        {
            await _gate.WaitAsync();
            try
            {
                var plc = _plc;
                if (plc == null || !plc.IsConnected)
                {
                    throw new InvalidOperationException("PLC 未连接，不能写入 DB");
                }

                int db = Options != null ? Options.DbNumber : 1;
                int written = 0;

                if (floats != null)
                {
                    for (int i = 0; i < floats.Length && i < FloatCount; i++)
                    {
                        if (!floats[i].HasValue) continue;
                        plc.Write(DataType.DataBlock, db, FloatBase + i * 4, floats[i].Value, -1);
                        written++;
                    }
                }

                if (ints != null)
                {
                    for (int i = 0; i < ints.Length && i < IntCount; i++)
                    {
                        if (!ints[i].HasValue) continue;

                        int v = ints[i].Value;
                        if (v < short.MinValue || v > ushort.MaxValue)
                        {
                            throw new ArgumentOutOfRangeException(
                                string.Format("整型第 {0} 项超出 WORD 范围（-32768 ~ 65535）：{1}", i + 1, v));
                        }

                        object value = v < 0 ? (object)(short)v : (object)(ushort)v;
                        plc.Write(DataType.DataBlock, db, IntBase + i * 2, value, -1);
                        written++;
                    }
                }

                if (bools != null)
                {
                    for (int i = 0; i < bools.Length && i < BoolCount; i++)
                    {
                        if (!bools[i].HasValue) continue;
                        plc.Write(DataType.DataBlock, db, BoolBase, bools[i].Value, i);
                        written++;
                    }
                }

                LogHelper2.Debug(string.Format("PLC 写入 DB{0} 完成，共 {1} 个点", db, written));

                WriteCount++;
                LastSuccessAt = DateTime.Now;
                return written;
            }
            catch (Exception ex)
            {
                ErrorCount++;
                LastError = ex.Message;
                LogHelper2.Error("PLC 写入 DB 失败：" + ex.Message, ex);
                throw;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>断开连接（同步版本，供界面释放时调用）</summary>
        public static void Disconnect()
        {
            CloseCore();
            LogHelper2.Info("PLC 已断开");
        }

        public static Task DisconnectAsync()
        {
            Disconnect();
            return Task.CompletedTask;
        }

        private static void CloseCore()
        {
            if (_plc != null)
            {
                try { _plc.Close(); }
                catch { /* 忽略 */ }
                _plc = null;
            }
        }

        private static PlcOptions LoadOptions(string ip, int port)
        {
            var options = new PlcOptions();
            options.Ip = ip.Trim();
            options.Port = port <= 0 ? 102 : port;
            options.Cpu = ParseCpuType(AppConfigHelper.Get("PlcCpuType", "S71200"));
            options.Rack = ParseShort(AppConfigHelper.Get("PlcRack", "0"), (short)0);
            options.Slot = ParseShort(AppConfigHelper.Get("PlcSlot", "1"), (short)1);
            options.DbNumber = ParseInt(AppConfigHelper.Get("PlcDbNumber", "1"), 1);
            return options;
        }

        private static CpuType ParseCpuType(string text)
        {
            try
            {
                return (CpuType)Enum.Parse(typeof(CpuType), (text ?? string.Empty).Trim(), true);
            }
            catch
            {
                return CpuType.S71200;
            }
        }

        private static short ParseShort(string text, short fallback)
        {
            if (short.TryParse((text ?? string.Empty).Trim(), out short v)) return v;
            return fallback;
        }

        private static int ParseInt(string text, int fallback)
        {
            if (int.TryParse((text ?? string.Empty).Trim(), out int v)) return v;
            return fallback;
        }

        #region 大端字节解析
        private static float ReadReal(byte[] buffer, int offset)
        {
            var bytes = new byte[]
            {
                buffer[offset + 3], buffer[offset + 2], buffer[offset + 1], buffer[offset]
            };
            return BitConverter.ToSingle(bytes, 0);
        }

        private static int ReadInt16(byte[] buffer, int offset)
        {
            // WORD 按无符号解释更符合 PLC 侧习惯，超过 32767 也能正确显示
            return (buffer[offset] << 8) | buffer[offset + 1];
        }

        private static bool ReadBit(byte[] buffer, int byteOffset, int bitIndex)
        {
            return (buffer[byteOffset] & (1 << bitIndex)) != 0;
        }
        #endregion
    }
}
