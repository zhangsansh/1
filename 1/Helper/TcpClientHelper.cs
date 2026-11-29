using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace _1.Helper
{
    /// <summary>
    /// TCP 客户端：带超时的连接、后台接收、被动断开回调、二进制发送。
    /// </summary>
    public static class TcpClientHelper
    {
        private static TcpClient _client;
        private static NetworkStream _stream;
        private static CancellationTokenSource _cts;
        private static volatile bool _manualClose;
        private static readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

        /// <summary>收发字符编码，默认 UTF-8</summary>
        public static Encoding TextEncoding { get; set; } = Encoding.UTF8;

        /// <summary>当前服务端地址描述</summary>
        public static string ServerEndPoint { get; private set; }

        /// <summary>最近一次连接 / 接收错误</summary>
        public static string LastError { get; private set; }

        /// <summary>累计接收字节数</summary>
        public static long ReceivedBytes { get; private set; }

        /// <summary>累计发送字节数</summary>
        public static long SentBytes { get; private set; }

        public static bool IsConnected
        {
            get
            {
                var client = _client;
                if (client == null || _stream == null) return false;
                try { return client.Client != null && client.Client.Connected; }
                catch { return false; }
            }
        }

        /// <summary>
        /// 连接服务端。超时抛出 TimeoutException，连接失败抛出原始异常。
        /// </summary>
        /// <param name="onReceive">收到数据回调（后台线程）</param>
        /// <param name="onDisconnected">被动断开回调，参数为断开原因（后台线程）</param>
        public static async Task ConnectAsync(string host, int port, int timeoutMs,
            Action<string> onReceive, Action<string> onDisconnected)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("服务端地址不能为空");
            }
            if (port <= 0 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(port), "端口号必须在 1 ~ 65535 之间：" + port);
            }

            // 先释放旧连接，避免句柄泄漏（旧接收循环靠 token 取消判定为主动断开）
            Release();

            var client = new TcpClient();
            client.NoDelay = true;

            var connectTask = client.ConnectAsync(host.Trim(), port);
            var timeoutTask = Task.Delay(timeoutMs <= 0 ? 5000 : timeoutMs);

            if (await Task.WhenAny(connectTask, timeoutTask) != connectTask)
            {
                try { client.Close(); }
                catch { /* 忽略 */ }

                // 迟到的失败结果不要再抛到线程池
                _ = connectTask.ContinueWith(t => { var ignored = t.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted);

                LastError = string.Format("连接 {0}:{1} 超时（{2} ms）", host, port, timeoutMs);
                LogHelper2.Warn("TcpClient " + LastError);
                throw new TimeoutException(LastError);
            }

            await connectTask; // 连接失败时在这里抛出真实异常

            _client = client;
            _stream = client.GetStream();
            ServerEndPoint = string.Format("{0}:{1}", host, port);
            LastError = null;
            _manualClose = false;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            LogHelper2.Info("TcpClient 已连接 " + ServerEndPoint);

            _ = Task.Run(() => ReceiveLoopAsync(token, onReceive, onDisconnected));
        }

        private static async Task ReceiveLoopAsync(CancellationToken token,
            Action<string> onReceive, Action<string> onDisconnected)
        {
            var buffer = new byte[4096];
            string reason = "对端关闭连接";

            try
            {
                var stream = _stream;
                while (!token.IsCancellationRequested && stream != null)
                {
                    int len = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                    if (len <= 0) break;

                    ReceivedBytes += len;
                    string text = TextEncoding.GetString(buffer, 0, len);
                    LogHelper2.Debug("TcpClient 接收：" + text);

                    try
                    {
                        if (onReceive != null) onReceive(text);
                    }
                    catch (Exception ex)
                    {
                        LogHelper2.Warn("TcpClient 接收回调异常：" + ex.Message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                reason = "主动断开";
            }
            catch (ObjectDisposedException)
            {
                reason = "主动断开";
            }
            catch (Exception ex)
            {
                reason = ex.Message;
                LastError = reason;
                LogHelper2.Warn("TcpClient 接收异常：" + ex.Message);
            }
            finally
            {
                // token 已取消 = 主动断开（关闭 / 重连 / 停止），不回调；否则是被动断开
                bool manual = _manualClose || token.IsCancellationRequested;
                Release();

                if (!manual)
                {
                    LogHelper2.Warn("TcpClient 连接断开：" + reason);
                    try
                    {
                        if (onDisconnected != null) onDisconnected(reason);
                    }
                    catch (Exception ex)
                    {
                        LogHelper2.Warn("TcpClient 断开回调异常：" + ex.Message);
                    }
                }
            }
        }

        /// <summary>发送文本；未连接时抛出 InvalidOperationException</summary>
        public static Task SendAsync(string msg)
        {
            return SendBytesAsync(TextEncoding.GetBytes(msg ?? string.Empty), msg);
        }

        /// <summary>发送原始字节（十六进制报文调试用）</summary>
        public static async Task SendBytesAsync(byte[] data, string logText = null)
        {
            var stream = _stream;
            if (stream == null || _client == null)
            {
                throw new InvalidOperationException("TcpClient 未连接，无法发送");
            }
            if (data == null || data.Length == 0) return;

            await _sendLock.WaitAsync();
            try
            {
                await stream.WriteAsync(data, 0, data.Length);
                await stream.FlushAsync();

                SentBytes += data.Length;
                LogHelper2.Debug("TcpClient 发送：" + (logText ?? BitConverter.ToString(data)));
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>主动断开（不会再触发被动断开回调）</summary>
        public static void Close()
        {
            _manualClose = true;
            Release();
            ServerEndPoint = null;
            LogHelper2.Info("TcpClient 已断开");
        }

        private static void Release()
        {
            try { if (_cts != null) _cts.Cancel(); }
            catch { /* 忽略 */ }
            try { if (_cts != null) _cts.Dispose(); }
            catch { /* 忽略 */ }
            _cts = null;

            try { if (_stream != null) _stream.Dispose(); }
            catch { /* 忽略 */ }
            try { if (_client != null) _client.Close(); }
            catch { /* 忽略 */ }

            _stream = null;
            _client = null;
        }
    }
}
