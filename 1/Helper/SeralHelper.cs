using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;

namespace _1.Helper
{
    /// <summary>
    /// 串口通讯助手：打开 / 关闭 / 文本与字节发送 / 接收回调。
    /// </summary>
    public static class SerialHelper
    {
        private static SerialPort _port;
        private static Action<string> _onReceive;
        private static Action<string> _onError;

        /// <summary>收发字符编码，默认 UTF-8；与 GBK 设备通讯时可改为 Encoding.GetEncoding("GBK")</summary>
        public static Encoding TextEncoding { get; set; } = Encoding.UTF8;

        /// <summary>累计接收字节数</summary>
        public static long ReceivedBytes { get; private set; }

        /// <summary>累计发送字节数</summary>
        public static long SentBytes { get; private set; }

        public static bool IsOpen
        {
            get { return _port != null && _port.IsOpen; }
        }

        public static string PortName
        {
            get { return _port != null ? _port.PortName : null; }
        }

        /// <summary>当前串口参数描述，未打开返回 null</summary>
        public static string PortSettings
        {
            get
            {
                var port = _port;
                if (port == null) return null;
                return string.Format("{0} {1},{2},{3},{4}",
                    port.PortName, port.BaudRate, port.DataBits, port.StopBits, port.Parity);
            }
        }

        /// <summary>获取本机串口列表，按端口号自然排序（COM1、COM2 ... COM10）</summary>
        public static List<string> GetPortNames()
        {
            try
            {
                return SerialPort.GetPortNames()
                    .Distinct()
                    .OrderBy(n => n.Length)
                    .ThenBy(n => n)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogHelper2.Warn("枚举串口失败：" + ex.Message);
                return new List<string>();
            }
        }

        /// <summary>
        /// 打开串口，成功返回 true；已打开时返回 false。
        /// </summary>
        /// <param name="onReceive">收到数据回调（后台线程）</param>
        /// <param name="onError">运行期异常回调（后台线程）</param>
        public static bool Open(string portName, int baud, int dataBits, StopBits stopBits, Parity parity,
            Action<string> onReceive, Action<string> onError)
        {
            if (string.IsNullOrWhiteSpace(portName))
            {
                throw new ArgumentException("串口号不能为空");
            }
            if (IsOpen)
            {
                LogHelper2.Warn("串口已打开，忽略重复打开：" + _port.PortName);
                return false;
            }

            _onReceive = onReceive;
            _onError = onError;

            var port = new SerialPort(portName.Trim(), baud, parity, dataBits, stopBits);
            port.ReadTimeout = 2000;
            port.WriteTimeout = 2000;
            port.Encoding = TextEncoding;
            port.DataReceived += Port_DataReceived;

            try
            {
                port.Open();
            }
            catch
            {
                // 打开失败必须释放句柄，否则下一次打开同一端口会一直提示“拒绝访问”
                try { port.DataReceived -= Port_DataReceived; } catch { /* 忽略 */ }
                try { port.Dispose(); } catch { /* 忽略 */ }
                throw;
            }

            _port = port;

            LogHelper2.Info(string.Format("串口已打开：{0}（{1},{2},{3},{4}）",
                portName, baud, dataBits, stopBits, parity));
            return true;
        }

        private static void Port_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                var sp = (SerialPort)sender;
                int count = sp.BytesToRead;
                if (count <= 0) return;

                var buffer = new byte[count];
                int read = sp.Read(buffer, 0, count);
                if (read <= 0) return;

                ReceivedBytes += read;
                string text = TextEncoding.GetString(buffer, 0, read);
                LogHelper2.Debug(string.Format("串口 {0} 接收：{1}", sp.PortName, text));

                try
                {
                    if (_onReceive != null) _onReceive(text);
                }
                catch (Exception ex)
                {
                    LogHelper2.Warn("串口接收回调异常：" + ex.Message);
                }
            }
            catch (Exception ex)
            {
                LogHelper2.Warn("串口接收异常：" + ex.Message);
                try
                {
                    if (_onError != null) _onError(ex.Message);
                }
                catch { /* 忽略 */ }
            }
        }

        /// <summary>发送文本</summary>
        public static void Send(string text)
        {
            if (!IsOpen)
            {
                throw new InvalidOperationException("串口未打开，无法发送");
            }
            if (text == null) text = string.Empty;

            _port.Write(text);
            SentBytes += TextEncoding.GetByteCount(text);
            LogHelper2.Debug("串口发送：" + text);
        }

        /// <summary>发送原始字节（十六进制报文调试用）</summary>
        public static void SendBytes(byte[] data)
        {
            if (!IsOpen)
            {
                throw new InvalidOperationException("串口未打开，无法发送");
            }
            if (data == null || data.Length == 0) return;

            _port.Write(data, 0, data.Length);
            SentBytes += data.Length;
            LogHelper2.Debug("串口发送字节数：" + data.Length);
        }

        /// <summary>清空接收缓冲区</summary>
        public static void DiscardBuffers()
        {
            var port = _port;
            if (port == null || !port.IsOpen) return;
            try
            {
                port.DiscardInBuffer();
                port.DiscardOutBuffer();
            }
            catch (Exception ex)
            {
                LogHelper2.Warn("清空串口缓冲失败：" + ex.Message);
            }
        }

        /// <summary>关闭串口</summary>
        public static void Close()
        {
            if (_port == null) return;

            try
            {
                try { _port.DataReceived -= Port_DataReceived; } catch { /* 忽略 */ }
                if (_port.IsOpen) _port.Close();
            }
            catch (Exception ex)
            {
                LogHelper2.Warn("串口关闭异常：" + ex.Message);
            }
            finally
            {
                try { _port.Dispose(); }
                catch { /* 忽略 */ }
                _port = null;
                _onReceive = null;
                _onError = null;
            }
            LogHelper2.Info("串口已关闭");
        }
    }
}
