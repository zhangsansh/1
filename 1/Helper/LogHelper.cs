using System;
using System.IO;
using System.Text;

namespace _1
{
    /// <summary>
    /// 旧版日志入口，保留以兼容既有调用（如 UserPage）。
    /// 实际写入统一转到 LogHelper2：按天分文件、带级别、可按级别过滤，避免两套日志并存。
    /// </summary>
    public static class LogHelper
    {
        /// <summary>当前日志文件路径（即 LogHelper2 当天的日志文件）</summary>
        public static string LogPath
        {
            get { return _1.Helper.LogHelper2.CurrentLogFile; }
        }

        /// <summary>写一条 Info 日志</summary>
        public static void WriteLog(string message)
        {
            _1.Helper.LogHelper2.Info(message ?? string.Empty);
        }

        /// <summary>读取当天日志文本</summary>
        public static string ReadLog()
        {
            var path = LogPath;
            try
            {
                return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : string.Empty;
            }
            catch (Exception ex)
            {
                _1.Helper.LogHelper2.Warn("读取日志失败：" + ex.Message);
                return string.Empty;
            }
        }
    }
}
