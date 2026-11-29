using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace _1.Helper
{
    public enum LogLevel
    {
        Debug,
        Info,
        Warn,
        Error
    }

    /// <summary>
    /// 单条日志实体（包含堆栈续行）
    /// </summary>
    public class LogEntry
    {
        public DateTime Time { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; }
        public string RawContent { get; set; }
    }

    public static class LogHelper2
    {
        private static readonly string _logDir;
        public static LogLevel MinLevel { get; set; } = LogLevel.Debug;
        public static bool WriteToConsole { get; set; } = false;

        /// <summary>当前日志目录（供帮助页面展示 / 打开）</summary>
        public static string LogDirectory
        {
            get { return _logDir; }
        }

        /// <summary>今天的日志文件完整路径</summary>
        public static string CurrentLogFile
        {
            get { return GetLogFilePath(); }
        }

        private static readonly object _lock = new object();
        private static readonly Regex _logLineRegex = new Regex(
            @"^\[(?<time>.+?)\]\s*\[(?<level>Debug|Info|Warn|Error)\]\s*(?<msg>.*)$",
            RegexOptions.Compiled);

        static LogHelper2()
        {
            try
            {
                var cfg = ConfigurationManager.AppSettings["LogDirectory"] ?? "logs";
                _logDir = Path.IsPathRooted(cfg)
                    ? cfg
                    : Path.Combine(AppContext.BaseDirectory, cfg);

                if (!Directory.Exists(_logDir))
                    Directory.CreateDirectory(_logDir);
            }
            catch
            {
                _logDir = Path.Combine(AppContext.BaseDirectory, "logs");
                if (!Directory.Exists(_logDir))
                    Directory.CreateDirectory(_logDir);
            }

            MinLevel = ParseLevel(ConfigurationManager.AppSettings["LogMinLevel"], LogLevel.Debug);

            var keepDays = 30;
            int.TryParse(ConfigurationManager.AppSettings["LogKeepDays"], out keepDays);
            CleanupOldLogs(keepDays);
        }

        private static LogLevel ParseLevel(string text, LogLevel fallback)
        {
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            return Enum.TryParse(text.Trim(), true, out LogLevel level) ? level : fallback;
        }

        /// <summary>
        /// 清理超过保留天数的日志文件，避免长期运行后日志目录无限膨胀。
        /// keepDays 小于等于 0 表示不清理。
        /// </summary>
        public static int CleanupOldLogs(int keepDays)
        {
            if (keepDays <= 0) return 0;

            int removed = 0;
            try
            {
                var limit = DateTime.Now.Date.AddDays(-keepDays);
                foreach (var file in Directory.GetFiles(_logDir, "log_*.txt"))
                {
                    try
                    {
                        if (File.GetLastWriteTime(file) < limit)
                        {
                            File.Delete(file);
                            removed++;
                        }
                    }
                    catch
                    {
                        // 单个文件删不掉不影响其它文件
                    }
                }
            }
            catch
            {
                // 目录不可读时忽略
            }
            return removed;
        }

        private static string GetLogFilePath(DateTime? date = null)
        {
            var dt = date ?? DateTime.Now;
            return Path.Combine(_logDir, $"log_{dt:yyyyMMdd}.txt");
        }

        #region 写入
        public static void Log(LogLevel level, string message, Exception ex = null)
        {
            if (level < MinLevel) return;

            var timeStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var sb = new StringBuilder();
            sb.Append($"[{timeStr}] [{level}] {message}");

            if (ex != null)
            {
                sb.AppendLine();
                sb.Append($"Exception: {ex.Message}");
                sb.AppendLine();
                sb.Append($"StackTrace: {ex.StackTrace}");
            }

            var text = sb.ToString();

            lock (_lock)
            {
                File.AppendAllText(GetLogFilePath(), text + Environment.NewLine, Encoding.UTF8);
            }

            if (WriteToConsole)
                Console.WriteLine(text);
        }

        public static void Debug(string msg) => Log(LogLevel.Debug, msg);
        public static void Info(string msg) => Log(LogLevel.Info, msg);
        public static void Warn(string msg) => Log(LogLevel.Warn, msg);
        public static void Error(string msg, Exception ex = null) => Log(LogLevel.Error, msg, ex);
        #endregion

        #region 读取 & 解析
        /// <summary>
        /// 读取原始行（用于增量刷新）
        /// </summary>
        public static string[] ReadRawLines(DateTime? date = null)
        {
            var path = GetLogFilePath(date);
            if (!File.Exists(path))
                return Array.Empty<string>();

            lock (_lock)
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
        }

        /// <summary>
        /// 把原始行数组解析成结构化日志列表，堆栈续行合并到上一条
        /// </summary>
        public static List<LogEntry> ParseLogLines(string[] lines)
        {
            var list = new List<LogEntry>();
            LogEntry last = null;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var match = _logLineRegex.Match(line);
                if (match.Success)
                {
                    Enum.TryParse<LogLevel>(match.Groups["level"].Value, out var lv);
                    DateTime.TryParseExact(
                        match.Groups["time"].Value,
                        "yyyy-MM-dd HH:mm:ss.fff",
                        null,
                        System.Globalization.DateTimeStyles.None,
                        out var t);

                    last = new LogEntry
                    {
                        Time = t,
                        Level = lv,
                        Message = match.Groups["msg"].Value,
                        RawContent = line
                    };
                    list.Add(last);
                }
                else if (last != null)
                {
                    // 非新日志头，作为堆栈续行追加
                    last.RawContent += Environment.NewLine + line;
                }
            }
            return list;
        }

        /// <summary>
        /// 一次性读取并解析某天全部日志
        /// </summary>
        public static List<LogEntry> ReadParsedLogs(DateTime? date = null)
        {
            var lines = ReadRawLines(date);
            return ParseLogLines(lines);
        }

        public static List<string> GetAllLogFilePaths()
        {
            if (!Directory.Exists(_logDir))
                return new List<string>();
            return Directory.GetFiles(_logDir, "log_*.txt").ToList();
        }
        #endregion
    }
}
