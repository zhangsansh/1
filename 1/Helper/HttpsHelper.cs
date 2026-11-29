using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace _1.Helper
{
    /// <summary>一次 HTTP 调用的结果</summary>
    public class HttpResult
    {
        public bool Success { get; set; }
        public string Method { get; set; }
        public string Url { get; set; }
        public int StatusCode { get; set; }
        public string ReasonPhrase { get; set; }
        /// <summary>响应正文</summary>
        public string Body { get; set; }
        /// <summary>响应头（每行 KEY: VALUE）</summary>
        public string Headers { get; set; }
        public string Error { get; set; }
        public long ElapsedMs { get; set; }

        /// <summary>正文长度（字符数）</summary>
        public int BodyLength
        {
            get { return Body == null ? 0 : Body.Length; }
        }

        public string ToSummary()
        {
            if (!Success)
            {
                return string.Format("{0} {1} 失败：{2}（{3} ms）", Method, Url, Error, ElapsedMs);
            }
            return string.Format("{0} {1} 成功，状态码 {2}，正文 {3} 字符，耗时 {4} ms",
                Method, Url, StatusCode, BodyLength, ElapsedMs);
        }
    }

    /// <summary>
    /// HTTP / HTTPS 通讯助手：支持 GET / POST / PUT / DELETE / PATCH，统一超时、日志与结果封装。
    /// 内部复用同一个 HttpClient（保持连接池），实例用完后 Dispose 即可。
    /// </summary>
    public class HttpCommHelper : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly Action<string> _log;
        private readonly Action<string> _onResponse;

        /// <param name="log">日志回调</param>
        /// <param name="onResponse">响应正文回调</param>
        /// <param name="timeoutSeconds">请求超时（秒），小于等于 0 时取 15 秒</param>
        public HttpCommHelper(Action<string> log, Action<string> onResponse, int timeoutSeconds = 15)
        {
            _log = log;
            _onResponse = onResponse;

            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds <= 0 ? 15 : timeoutSeconds);
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "WinForms-CommTool/1.0");
        }

        /// <summary>请求超时（秒），实例创建后仍可调整；对已发出请求不生效</summary>
        public int TimeoutSeconds
        {
            get { return (int)_httpClient.Timeout.TotalSeconds; }
            set { _httpClient.Timeout = TimeSpan.FromSeconds(value <= 0 ? 15 : value); }
        }

        /// <summary>测试连通性（GET，不解析业务结果）</summary>
        public Task<HttpResult> TestConnectAsync(string url)
        {
            return SendAsync("GET", url, null, null);
        }

        /// <summary>GET</summary>
        public Task<HttpResult> GetAsync(string url)
        {
            return SendAsync("GET", url, null, null);
        }

        /// <summary>POST JSON</summary>
        public Task<HttpResult> PostAsync(string url, string body)
        {
            return SendAsync("POST", url, body, "application/json");
        }

        /// <summary>
        /// 发起一次请求。method 支持 GET/POST/PUT/DELETE/PATCH，body 为空时按无正文处理。
        /// </summary>
        public async Task<HttpResult> SendAsync(string method, string url, string body, string contentType = null)
        {
            var result = new HttpResult
            {
                Method = (method ?? "GET").Trim().ToUpperInvariant(),
                Url = url
            };

            if (string.IsNullOrWhiteSpace(url))
            {
                result.Error = "地址不能为空";
                _log?.Invoke("Http 请求失败：" + result.Error);
                return result;
            }

            var watch = Stopwatch.StartNew();
            try
            {
                using (var request = new HttpRequestMessage(new HttpMethod(result.Method), url))
                {
                    if (!string.IsNullOrEmpty(body))
                    {
                        var mediaType = string.IsNullOrWhiteSpace(contentType) ? "application/json" : contentType;
                        request.Content = new StringContent(body, Encoding.UTF8, mediaType);
                    }

                    using (var response = await _httpClient.SendAsync(request))
                    {
                        string text = await response.Content.ReadAsStringAsync();

                        result.StatusCode = (int)response.StatusCode;
                        result.ReasonPhrase = response.ReasonPhrase;
                        result.Success = response.IsSuccessStatusCode;
                        result.Body = text;
                        result.Headers = BuildHeaderText(response);
                        result.ElapsedMs = watch.ElapsedMilliseconds;

                        if (!result.Success)
                        {
                            result.Error = string.Format("HTTP {0} {1}", result.StatusCode, response.ReasonPhrase);
                        }

                        _log?.Invoke(result.ToSummary());
                        if (_onResponse != null && !string.IsNullOrEmpty(text)) _onResponse(text);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                result.ElapsedMs = watch.ElapsedMilliseconds;
                result.Error = string.Format("请求超时（{0} ms）", result.ElapsedMs);
                _log?.Invoke("Http 请求超时：" + url);
            }
            catch (Exception ex)
            {
                result.ElapsedMs = watch.ElapsedMilliseconds;
                result.Error = ex.Message;
                _log?.Invoke("Http 请求异常：" + ex.Message);
            }

            return result;
        }

        private static string BuildHeaderText(HttpResponseMessage response)
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var header in response.Headers)
                {
                    sb.Append(header.Key).Append(": ").Append(string.Join(", ", header.Value)).AppendLine();
                }
                foreach (var header in response.Content.Headers)
                {
                    sb.Append(header.Key).Append(": ").Append(string.Join(", ", header.Value)).AppendLine();
                }
                return sb.ToString();
            }
            catch
            {
                return string.Empty;
            }
        }

        public void Dispose()
        {
            try { _httpClient.Dispose(); }
            catch { /* 忽略 */ }
        }
    }
}
