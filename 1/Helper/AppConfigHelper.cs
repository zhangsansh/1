using System;
using System.Configuration;

namespace _1.Helper
{
    /// <summary>
    /// App.config 读写封装。
    /// 读取时做空值兜底，写入时统一捕获异常（配置被只读 / 无写权限时不至于让程序崩溃）。
    /// </summary>
    public static class AppConfigHelper
    {
        /// <summary>读取字符串，key 不存在或为空时返回默认值</summary>
        public static string Get(string key, string def = "")
        {
            try
            {
                var v = ConfigurationManager.AppSettings[key];
                return string.IsNullOrWhiteSpace(v) ? def : v.Trim();
            }
            catch
            {
                return def;
            }
        }

        /// <summary>读取整数，解析失败返回默认值</summary>
        public static int GetInt(string key, int def = 0)
        {
            var v = Get(key, string.Empty);
            return int.TryParse(v, out int result) ? result : def;
        }

        /// <summary>读取浮点数，解析失败返回默认值</summary>
        public static double GetDouble(string key, double def = 0)
        {
            var v = Get(key, string.Empty);
            return double.TryParse(v, out double result) ? result : def;
        }

        /// <summary>读取布尔（true/1/yes/on 均视为真），解析失败返回默认值</summary>
        public static bool GetBool(string key, bool def = false)
        {
            var v = Get(key, string.Empty).ToLowerInvariant();
            if (v == "true" || v == "1" || v == "yes" || v == "on") return true;
            if (v == "false" || v == "0" || v == "no" || v == "off") return false;
            return def;
        }

        /// <summary>key 是否存在于 App.config</summary>
        public static bool Exists(string key)
        {
            try
            {
                return ConfigurationManager.AppSettings[key] != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>写入配置并立即刷新生效；写入失败返回 false</summary>
        public static bool Set(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;

            try
            {
                var cfg = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var item = cfg.AppSettings.Settings[key];

                if (item == null)
                    cfg.AppSettings.Settings.Add(key, value ?? string.Empty);
                else
                    item.Value = value ?? string.Empty;

                cfg.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
                return true;
            }
            catch (Exception ex)
            {
                // 配置目录只读（例如程序装在 Program Files）时属于预期内失败
                LogHelper2.Warn(string.Format("写入配置 {0} 失败：{1}", key, ex.Message));
                return false;
            }
        }

        /// <summary>仅当 key 不存在时写入（用于首次运行补默认值）</summary>
        public static bool SetDefault(string key, string value)
        {
            return !Exists(key) && Set(key, value);
        }
    }
}
