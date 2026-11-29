using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace _1.Helper
{
    /// <summary>TCP 服务端在线客户端信息</summary>
    public class TcpServerPeer
    {
        /// <summary>唯一标识（远端 IP:Port）</summary>
        public string Key { get; internal set; }
        public string Address { get; internal set; }
        public int Port { get; internal set; }
        public DateTime ConnectedAt { get; internal set; }
        /// <summary>该连接累计收到的字节数</summary>
        public long ReceivedBytes { get; internal set; }
        /// <summary>该连接累计发送的字节数</summary>
        public long SentBytes { get; internal set; }

        internal TcpClient Client { get; set; }
        internal NetworkStream Stream { get; set; }
        internal SemaphoreSlim SendLock { get; private set; }

        public TcpServerPeer()
        {
            SendLock = new SemaphoreSlim(1, 1);
        }

        /// <summary>在线时长</summary>
        public TimeSpan OnlineTime
        {
            get { return DateTime.Now - ConnectedAt; }
        }

        public override string ToString()
        {
            return string.Format("{0}:{1}", Address, Port);
        }
    }

    /// <summary>
    /// TCP 服务端：监听、多客户端接入、在线列表维护、群发 / 定向发送（文本与二进制）。
    /// 启动后立即返回，监听与收数据在后台线程执行，回调发生在非 UI 线程。
    /// </summary>
    public static class TcpServerHelper
    {
        private static readonly ConcurrentDictionary<string, TcpServerPeer> _peers =
            new ConcurrentDictionary<string, TcpServerPeer>();

        private static TcpListener _listener;
        private static CancellationTokenSource _cts;

        /// <summary>收发字符编码，默认 UTF-8；与 GBK 设备通讯时可改为 Encoding.GetEncoding("GBK")</summary>
        public static Encoding TextEncoding { get; set; } = Encoding.UTF8;

        /// <summary>累计接收字节数（含已断开连接）</summary>
        public static long ReceivedBytes { get; private set; }

        /// <summary>累计发送字节数</summary>
        public static long SentBytes { get; private set; }

        public static bool IsRunning
        {
            get { return _listener != null; }
        }

        /// <summary>实际监听地址，未启动时返回 null</summary>
        public static string LocalEndPoint
        {
            get
            {
                var listener = _listener;
                if (listener == null) return null;
                try { return listener.LocalEndpoint.ToString(); }
                catch { return null; }
            }
        }

        public static int PeerCount
        {
            get { return _peers.Count; }
        }

        /// <summary>当前在线客户端快照（按接入时间排序）</summary>
        public static IReadOnlyList<TcpServerPeer> Peers
        {
            get { return _peers.Values.OrderBy(p => p.ConnectedAt).ToList(); }
        }

        /// <summary>
        /// 启动监听。ipStr 传 "0.0.0.0" 或空字符串表示监听本机所有网卡。
        /// </summary>
        /// <param name="onReceive">收到文本回调 (peerKey, text)</param>
        /// <param name="onPeerChanged">在线列表变化回调</param>
        public static Task<bool> StartAsync(string ipStr, int port,
            Action<string, string> onReceive,
            Action<IReadOnlyList<TcpServerPeer>> onPeerChanged)
        {
            if (IsRunning)
            {
                LogHelper2.Warn("TcpServer 已经在运行，忽略重复启动");
                return Task.FromResult(false);
            }

            if (port <= 0 || port > 65535)
                throw new ArgumentOutOfRangeException(nameof(port), "端口号必须在 1 ~ 65535 之间：" + port);

            IPAddress ip;
            if (string.IsNullOrWhiteSpace(ipStr) || ipStr.Trim() == "0.0.0.0")
            {
                ip = IPAddress.Any;
            }
            else if (!IPAddress.TryParse(ipStr.Trim(), out ip))
            {
                throw new ArgumentException("服务端 IP 地址格式不正确：" + ipStr);
            }

            var listener = new TcpListener(ip, port);
            // 进程异常重启后端口能立即复用，避免“地址已被占用”
            try { listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); }
            catch { /* 个别平台不支持，忽略 */ }

            listener.Start();

            _listener = listener;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _ = Task.Run(() => AcceptLoopAsync(listener, token, onReceive, onPeerChanged));

            LogHelper2.Info(string.Format("TcpServer 启动成功，监听 {0}:{1}", ip, port));
            return Task.FromResult(true);
        }

        private static async Task AcceptLoopAsync(TcpListener listener, CancellationToken token,
            Action<string, string> onReceive,
            Action<IReadOnlyList<TcpServerPeer>> onPeerChanged)
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync();
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (SocketException ex)
                {
                    if (token.IsCancellationRequested) break;

                    // 单次 accept 失败（例如瞬时资源不足）不应终止整个监听，退避后重试
                    LogHelper2.Warn("TcpServer 接受连接失败，稍后重试：" + ex.SocketErrorCode);
                    try { await Task.Delay(200, token); }
                    catch (OperationCanceledException) { break; }
                    continue;
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested) break;
                    LogHelper2.Error("TcpServer 接受连接异常，稍后重试", ex);
                    try { await Task.Delay(500, token); }
                    catch (OperationCanceledException) { break; }
                    continue;
                }

                var localClient = client;
                _ = Task.Run(() => HandleClientAsync(localClient, token, onReceive, onPeerChanged));
            }

            LogHelper2.Info("TcpServer 接受连接循环已退出");
        }

        private static async Task HandleClientAsync(TcpClient client, CancellationToken token,
            Action<string, string> onReceive,
            Action<IReadOnlyList<TcpServerPeer>> onPeerChanged)
        {
            TcpServerPeer peer = null;
            try
            {
                client.NoDelay = true;
                var ep = client.Client.RemoteEndPoint as IPEndPoint;

                peer = new TcpServerPeer
                {
                    Key = ep != null ? ep.ToString() : Guid.NewGuid().ToString("N"),
                    Address = ep != null ? ep.Address.ToString() : "未知",
                    Port = ep != null ? ep.Port : 0,
                    ConnectedAt = DateTime.Now,
                    Client = client,
                    Stream = client.GetStream()
                };

                _peers[peer.Key] = peer;
                LogHelper2.Info("TcpServer 客户端接入：" + peer);
                NotifyPeerChanged(onPeerChanged);

                var buffer = new byte[4096];
                while (!token.IsCancellationRequested)
                {
                    int len = await peer.Stream.ReadAsync(buffer, 0, buffer.Length, token);
                    if (len <= 0) break;

                    ReceivedBytes += len;
                    peer.ReceivedBytes += len;
                    string text = TextEncoding.GetString(buffer, 0, len);
                    LogHelper2.Debug(string.Format("TcpServer 收到 {0}：{1}", peer, text));

                    // 回调异常不能把整条连接拖垮
                    try
                    {
                        if (onReceive != null) onReceive(peer.Key, text);
                    }
                    catch (Exception ex)
                    {
                        LogHelper2.Warn("TcpServer 接收回调异常：" + ex.Message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 主动停止，正常退出
            }
            catch (ObjectDisposedException)
            {
                // 主动停止，正常退出
            }
            catch (Exception ex)
            {
                LogHelper2.Warn(string.Format("TcpServer 客户端会话结束：{0}", ex.Message));
            }
            finally
            {
                TcpServerPeer removed;
                if (peer != null && _peers.TryRemove(peer.Key, out removed))
                {
                    SafeClose(removed);
                    LogHelper2.Info("TcpServer 客户端断开：" + removed);
                    NotifyPeerChanged(onPeerChanged);
                }
                else
                {
                    try { client.Close(); }
                    catch { /* 忽略 */ }
                }
            }
        }

        /// <summary>群发文本，返回成功发送的客户端数</summary>
        public static async Task<int> SendAsync(string msg)
        {
            if (!IsRunning)
            {
                throw new InvalidOperationException("TcpServer 未启动，无法发送");
            }

            int success = 0;
            foreach (var peer in _peers.Values.ToArray())
            {
                if (await SendAsync(peer.Key, msg)) success++;
            }
            return success;
        }

        /// <summary>向指定客户端发送文本</summary>
        public static Task<bool> SendAsync(string peerKey, string msg)
        {
            return SendBytesAsync(peerKey, TextEncoding.GetBytes(msg ?? string.Empty), msg);
        }

        /// <summary>向指定客户端发送原始字节（十六进制报文调试用）</summary>
        public static async Task<bool> SendBytesAsync(string peerKey, byte[] data, string logText = null)
        {
            TcpServerPeer peer;
            if (string.IsNullOrEmpty(peerKey) || data == null || data.Length == 0 ||
                !_peers.TryGetValue(peerKey, out peer) || peer.Stream == null)
            {
                return false;
            }

            await peer.SendLock.WaitAsync();
            try
            {
                await peer.Stream.WriteAsync(data, 0, data.Length);
                await peer.Stream.FlushAsync();

                peer.SentBytes += data.Length;
                SentBytes += data.Length;

                LogHelper2.Debug(string.Format("TcpServer 发送给 {0}：{1}",
                    peer, logText ?? BitConverter.ToString(data)));
                return true;
            }
            catch (Exception ex)
            {
                LogHelper2.Warn(string.Format("TcpServer 发送给 {0} 失败：{1}", peer, ex.Message));
                return false;
            }
            finally
            {
                peer.SendLock.Release();
            }
        }

        /// <summary>群发原始字节，返回成功发送的客户端数</summary>
        public static async Task<int> SendBytesAsync(byte[] data)
        {
            if (!IsRunning)
            {
                throw new InvalidOperationException("TcpServer 未启动，无法发送");
            }

            int success = 0;
            foreach (var peer in _peers.Values.ToArray())
            {
                if (await SendBytesAsync(peer.Key, data)) success++;
            }
            return success;
        }

        /// <summary>停止监听并断开全部客户端</summary>
        public static void Stop(Action<IReadOnlyList<TcpServerPeer>> onPeerChanged = null)
        {
            try { if (_cts != null) _cts.Cancel(); }
            catch { /* 忽略 */ }

            try { if (_listener != null) _listener.Stop(); }
            catch { /* 忽略 */ }
            _listener = null;

            foreach (var peer in _peers.Values)
            {
                SafeClose(peer);
            }
            _peers.Clear();

            try { if (_cts != null) _cts.Dispose(); }
            catch { /* 忽略 */ }
            _cts = null;

            LogHelper2.Info("TcpServer 已停止");
            NotifyPeerChanged(onPeerChanged);
        }

        private static void SafeClose(TcpServerPeer peer)
        {
            if (peer == null) return;
            try { if (peer.Stream != null) peer.Stream.Dispose(); }
            catch { /* 忽略 */ }
            try { if (peer.Client != null) peer.Client.Close(); }
            catch { /* 忽略 */ }
        }

        private static void NotifyPeerChanged(Action<IReadOnlyList<TcpServerPeer>> callback)
        {
            if (callback == null) return;
            try
            {
                callback(Peers);
            }
            catch (Exception ex)
            {
                LogHelper2.Warn("TcpServer 在线列表回调异常：" + ex.Message);
            }
        }
    }
}
