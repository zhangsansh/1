using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace _1.Helper
{
    /// <summary>
    /// Modbus TCP 主站（客户端）：FC01/02/03/04/05/06/16。
    /// 同步方法内部带超时，界面层请优先调用 Async 版本，避免阻塞 UI 线程。
    /// </summary>
    public class ModbusTcpMaster : IDisposable
    {
        private readonly string _ip;
        private readonly int _port;
        private readonly byte _unitId;
        private readonly int _timeoutMs;

        private TcpClient _client;
        private NetworkStream _stream;
        private ushort _transactionId;
        private readonly object _ioLock = new object();

        public ModbusTcpMaster(string ip, int port = 502, byte unitId = 1, int timeoutMs = 3000)
        {
            if (string.IsNullOrWhiteSpace(ip)) throw new ArgumentException("Modbus 从站 IP 不能为空");
            _ip = ip.Trim();
            _port = port <= 0 ? 502 : port;
            _unitId = unitId;
            _timeoutMs = timeoutMs <= 0 ? 3000 : timeoutMs;
        }

        public string EndPoint
        {
            get { return string.Format("{0}:{1} / 从站 {2}", _ip, _port, _unitId); }
        }

        public bool IsConnected
        {
            get
            {
                try { return _client != null && _client.Connected; }
                catch { return false; }
            }
        }

        /// <summary>建立连接（失败抛出异常，由调用方转成提示）</summary>
        public void Connect()
        {
            Close();

            var client = new TcpClient();
            client.NoDelay = true;

            var task = client.ConnectAsync(_ip, _port);
            if (!task.Wait(_timeoutMs))
            {
                try { client.Close(); } catch { /* 忽略 */ }
                throw new TimeoutException(string.Format("连接 Modbus 从站 {0}:{1} 超时（{2} ms）", _ip, _port, _timeoutMs));
            }

            // ConnectAsync 失败时这里抛出真实异常
            task.GetAwaiter().GetResult();

            client.ReceiveTimeout = _timeoutMs;
            client.SendTimeout = _timeoutMs;

            _client = client;
            _stream = client.GetStream();
            _transactionId = 0;

            LogHelper2.Info("Modbus 已连接：" + EndPoint);
        }

        public void Close()
        {
            try { if (_stream != null) _stream.Dispose(); }
            catch { /* 忽略 */ }
            try { if (_client != null) _client.Close(); }
            catch { /* 忽略 */ }
            _stream = null;
            _client = null;
        }

        #region 读

        /// <summary>读保持寄存器（FC03），地址从 0 开始计</summary>
        public ushort[] ReadHoldingRegisters(int startAddress, int count)
        {
            return ReadRegisters(0x03, startAddress, count);
        }

        /// <summary>读输入寄存器（FC04）</summary>
        public ushort[] ReadInputRegisters(int startAddress, int count)
        {
            return ReadRegisters(0x04, startAddress, count);
        }

        /// <summary>读线圈（FC01）</summary>
        public bool[] ReadCoils(int startAddress, int count)
        {
            return ReadBits(0x01, startAddress, count);
        }

        /// <summary>读离散输入（FC02）</summary>
        public bool[] ReadDiscreteInputs(int startAddress, int count)
        {
            return ReadBits(0x02, startAddress, count);
        }

        public Task<ushort[]> ReadHoldingRegistersAsync(int startAddress, int count)
        {
            return Task.Run(() => ReadHoldingRegisters(startAddress, count));
        }

        public Task<ushort[]> ReadInputRegistersAsync(int startAddress, int count)
        {
            return Task.Run(() => ReadInputRegisters(startAddress, count));
        }

        /// <summary>把两个寄存器按“高字在前”组合成 32 位无符号数</summary>
        public static uint ToUInt32(ushort highWord, ushort lowWord)
        {
            return ((uint)highWord << 16) | lowWord;
        }

        /// <summary>把两个寄存器按“高字在前”组合成 float（常见 PLC 存储顺序）</summary>
        public static float ToFloat32(ushort highWord, ushort lowWord)
        {
            var bytes = new byte[4];
            bytes[0] = (byte)(lowWord & 0xFF);
            bytes[1] = (byte)((lowWord >> 8) & 0xFF);
            bytes[2] = (byte)(highWord & 0xFF);
            bytes[3] = (byte)((highWord >> 8) & 0xFF);
            return BitConverter.ToSingle(bytes, 0);
        }

        #endregion

        #region 写

        /// <summary>写单个寄存器（FC06）</summary>
        public void WriteSingleRegister(int address, ushort value)
        {
            var pdu = new byte[] { 0x06, Hi(address), Lo(address), (byte)(value >> 8), (byte)(value & 0xFF) };
            Transact(pdu);
            LogHelper2.Debug(string.Format("Modbus 写寄存器 {0} = {1}", address, value));
        }

        /// <summary>写多个寄存器（FC16）</summary>
        public void WriteMultipleRegisters(int startAddress, ushort[] values)
        {
            if (values == null || values.Length == 0) throw new ArgumentException("写入值不能为空");

            var pdu = new byte[6 + values.Length * 2];
            pdu[0] = 0x10;
            pdu[1] = Hi(startAddress);
            pdu[2] = Lo(startAddress);
            pdu[3] = (byte)(values.Length >> 8);
            pdu[4] = (byte)(values.Length & 0xFF);
            pdu[5] = (byte)(values.Length * 2);

            for (int i = 0; i < values.Length; i++)
            {
                pdu[6 + i * 2] = (byte)(values[i] >> 8);
                pdu[7 + i * 2] = (byte)(values[i] & 0xFF);
            }

            Transact(pdu);
            LogHelper2.Debug(string.Format("Modbus 写 {0} 个寄存器，起始 {1}", values.Length, startAddress));
        }

        /// <summary>写单个线圈（FC05）</summary>
        public void WriteSingleCoil(int address, bool value)
        {
            var pdu = new byte[] { 0x05, Hi(address), Lo(address), (byte)(value ? 0xFF : 0x00), (byte)(value ? 0x00 : 0x00) };
            Transact(pdu);
            LogHelper2.Debug(string.Format("Modbus 写线圈 {0} = {1}", address, value));
        }

        #endregion

        #region 协议实现

        private ushort[] ReadRegisters(byte function, int startAddress, int count)
        {
            if (count <= 0 || count > 125) throw new ArgumentOutOfRangeException(nameof(count), "寄存器数量必须在 1 ~ 125 之间");

            var pdu = new byte[] { function, Hi(startAddress), Lo(startAddress), (byte)(count >> 8), (byte)(count & 0xFF) };
            var response = Transact(pdu);

            if (response.Length < 2 || response[1] == 0)
                throw new InvalidOperationException("Modbus 响应数据为空");

            int byteCount = response[1];
            if (response.Length < 2 + byteCount)
                throw new InvalidOperationException("Modbus 响应数据长度不足");

            var data = new byte[byteCount];
            Array.Copy(response, 2, data, 0, byteCount);
            return ToUshorts(data);
        }

        private bool[] ReadBits(byte function, int startAddress, int count)
        {
            if (count <= 0 || count > 2000) throw new ArgumentOutOfRangeException(nameof(count), "位数量必须在 1 ~ 2000 之间");

            var pdu = new byte[] { function, Hi(startAddress), Lo(startAddress), (byte)(count >> 8), (byte)(count & 0xFF) };
            var response = Transact(pdu);

            if (response.Length < 2) throw new InvalidOperationException("Modbus 响应数据为空");

            int byteCount = response[1];
            if (response.Length < 2 + byteCount)
                throw new InvalidOperationException("Modbus 响应数据长度不足");

            var bits = new bool[count];
            for (int i = 0; i < count; i++)
            {
                int byteIndex = 2 + i / 8;
                int bitIndex = i % 8;
                bits[i] = (response[byteIndex] & (1 << bitIndex)) != 0;
            }
            return bits;
        }

        /// <summary>发送请求并校验响应，返回 PDU（不含 MBAP 头）</summary>
        private byte[] Transact(byte[] pdu)
        {
            var stream = _stream;
            if (stream == null || _client == null)
                throw new InvalidOperationException("Modbus 未连接，请先 Connect()");

            var lockObj = _ioLock;
            lock (lockObj)
            {
                _transactionId++;
                ushort tid = _transactionId;

                int length = pdu.Length + 1; // unitId + PDU

                var frame = new byte[7 + pdu.Length];
                frame[0] = (byte)(tid >> 8);
                frame[1] = (byte)(tid & 0xFF);
                frame[2] = 0;
                frame[3] = 0;
                frame[4] = (byte)(length >> 8);
                frame[5] = (byte)(length & 0xFF);
                frame[6] = _unitId;
                Array.Copy(pdu, 0, frame, 7, pdu.Length);

                stream.Write(frame, 0, frame.Length);

                // 读 MBAP 头
                var header = ReadExactly(stream, 7);
                ushort respTid = (ushort)((header[0] << 8) | header[1]);
                int respLength = (header[4] << 8) | header[5];

                if (respTid != tid)
                    throw new InvalidOperationException("Modbus 事务号不匹配，可能收到过期响应");

                if (respLength <= 1)
                    throw new InvalidOperationException("Modbus 响应长度异常：" + respLength);

                var body = ReadExactly(stream, respLength - 1);

                // 异常响应：功能码最高位置 1，后跟异常码
                if ((body[0] & 0x80) != 0)
                {
                    byte code = body.Length > 1 ? body[1] : (byte)0;
                    throw new InvalidOperationException(string.Format("Modbus 异常响应：功能码 0x{0:X2}，异常码 {1}（{2}）",
                        body[0], code, ExceptionText(code)));
                }

                return body;
            }
        }

        private static byte[] ReadExactly(NetworkStream stream, int length)
        {
            var buffer = new byte[length];
            int offset = 0;

            while (offset < length)
            {
                int read = stream.Read(buffer, offset, length - offset);
                if (read <= 0) throw new System.IO.IOException("Modbus 连接已关闭");
                offset += read;
            }
            return buffer;
        }

        private static string ExceptionText(byte code)
        {
            switch (code)
            {
                case 1: return "非法功能码";
                case 2: return "非法数据地址";
                case 3: return "非法数据值";
                case 4: return "从站设备故障";
                case 5: return "确认（处理中）";
                case 6: return "从站设备忙";
                case 8: return "存储奇偶校验错";
                case 10: return "网关路径不可用";
                case 11: return "网关目标设备无响应";
                default: return "未知异常";
            }
        }

        private static byte Hi(int value) { return (byte)((value >> 8) & 0xFF); }
        private static byte Lo(int value) { return (byte)(value & 0xFF); }

        private static ushort[] ToUshorts(byte[] data)
        {
            var result = new ushort[data.Length / 2];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = (ushort)((data[i * 2] << 8) | data[i * 2 + 1]);
            }
            return result;
        }

        #endregion

        public void Dispose()
        {
            Close();
        }
    }

    /// <summary>
    /// Modbus 工具入口：按 App.config 里的 ModbusIp / ModbusPort / ModbusUnitId / ModbusTimeoutMs 创建主站。
    /// </summary>
    public static class ModbusHelper
    {
        /// <summary>默认从站地址</summary>
        public const int DefaultPort = 502;

        /// <summary>从配置创建 Modbus TCP 主站（不自动连接）</summary>
        public static ModbusTcpMaster CreateFromConfig()
        {
            return new ModbusTcpMaster(
                AppConfigHelper.Get("ModbusIp", "192.168.0.2"),
                AppConfigHelper.GetInt("ModbusPort", DefaultPort),
                (byte)AppConfigHelper.GetInt("ModbusUnitId", 1),
                AppConfigHelper.GetInt("ModbusTimeoutMs", 3000));
        }

        /// <summary>配置里的起始寄存器地址（监控页面用）</summary>
        public static int ConfiguredStartAddress
        {
            get { return AppConfigHelper.GetInt("ModbusStartAddress", 0); }
        }
    }
}
