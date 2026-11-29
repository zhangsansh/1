using _1.Helper;
using _1.SqlHepler;
using System;
using System.Threading;
using System.Windows.Forms;

namespace _1
{
    internal static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            // 兜底异常处理：任何未捕获异常都落日志并提示，避免程序直接闪退
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            LogHelper2.Info("程序启动：" + Application.ProductName + " v" + Application.ProductVersion);

            string dbError;
            if (!SqlSugarHelper.TestConnection(out dbError))
            {
                LogHelper2.Error("数据库连接失败：" + dbError);
                MessageBox.Show("数据库连接失败：" + Environment.NewLine + dbError +
                    Environment.NewLine + Environment.NewLine + "请检查 App.config 中的 SqliteConnection 配置。",
                    "启动提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            Application.Run(new Form1());

            LogHelper2.Info("程序退出");
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportException(e.Exception, "界面线程");
        }

        private static void OnDomainException(object sender, UnhandledExceptionEventArgs e)
        {
            ReportException(e.ExceptionObject as Exception, "后台线程");
        }

        private static void ReportException(Exception ex, string source)
        {
            if (ex == null) return;

            try { LogHelper2.Error("未处理异常（" + source + "）：" + ex); }
            catch { /* 日志组件本身异常时不能再抛 */ }

            MessageBox.Show("程序遇到错误：" + Environment.NewLine + ex.Message +
                Environment.NewLine + Environment.NewLine + "详情已写入日志，可联系维护人员查看。",
                "运行异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
