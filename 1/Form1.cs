using _1.Helper;
using _1.Pages;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace _1
{
    /// <summary>
    /// 主窗体：顶部导航按钮 + 页面实例复用 + 采集控制 + 用户头部信息。
    /// </summary>
    public partial class Form1 : Form
    {
        private UserControl _currentPage;

        // 各页面实例：首次进入时创建，之后一直复用；切页只做显隐，不重复查库 / 重建图表
        private PageEmp _pageEmp;
        private DataPage _pageData;
        private CommunicationPage _pageComm;
        private UserPage2 _pageLogin;
        private MonitorPage _pageMonitor;
        private HelperPage _pageHelper;
        private IntroductionPage _pageIntro;

        public Form1()
        {
            InitializeComponent();
            RefreshUserHeader();
            // 启动即停在登录页，未登录前不展示员工台账等业务页面
            ShowLoginPage();
            LogHelper2.Info("主窗口初始化完成");
        }

        #region 页面实例
        /// <summary>员工页面实例（首次使用时创建）</summary>
        private PageEmp PageEmpInstance
        {
            get
            {
                if (_pageEmp == null || _pageEmp.IsDisposed) _pageEmp = new PageEmp();
                return _pageEmp;
            }
        }

        /// <summary>数据页面实例（首次使用时创建）</summary>
        private DataPage DataPageInstance
        {
            get
            {
                if (_pageData == null || _pageData.IsDisposed) _pageData = new DataPage();
                return _pageData;
            }
        }

        /// <summary>通讯页面实例（首次使用时创建）</summary>
        private CommunicationPage CommunicationPageInstance
        {
            get
            {
                if (_pageComm == null || _pageComm.IsDisposed) _pageComm = new CommunicationPage();
                return _pageComm;
            }
        }

        /// <summary>登录页面实例（首次使用时创建）</summary>
        private UserPage2 LoginPageInstance
        {
            get
            {
                if (_pageLogin == null || _pageLogin.IsDisposed) _pageLogin = new UserPage2();
                return _pageLogin;
            }
        }

        /// <summary>监控页面实例（首次使用时创建）</summary>
        private MonitorPage MonitorPageInstance
        {
            get
            {
                if (_pageMonitor == null || _pageMonitor.IsDisposed) _pageMonitor = new MonitorPage();
                return _pageMonitor;
            }
        }

        /// <summary>帮助页面实例（首次使用时创建）</summary>
        private HelperPage HelperPageInstance
        {
            get
            {
                if (_pageHelper == null || _pageHelper.IsDisposed) _pageHelper = new HelperPage();
                return _pageHelper;
            }
        }

        /// <summary>上位机程序页面实例（首次使用时创建）</summary>
        private IntroductionPage IntroductionPageInstance
        {
            get
            {
                if (_pageIntro == null || _pageIntro.IsDisposed) _pageIntro = new IntroductionPage();
                return _pageIntro;
            }
        }
        #endregion

        #region 页面导航
        /// <summary>显示页面：隐藏旧页、Dock 填充、加入容器（首次加入会触发页面 Load）</summary>
        private void ShowPage(UserControl page)
        {
            if (page == null || page.IsDisposed) return;
            if (ReferenceEquals(_currentPage, page))
            {
                page.Visible = true;
                page.BringToFront();
                return;
            }

            if (_currentPage != null && !_currentPage.IsDisposed)
            {
                _currentPage.Visible = false;
            }

            if (!panel1.Controls.Contains(page))
            {
                page.Dock = DockStyle.Fill;
                panel1.Controls.Add(page);
            }

            _currentPage = page;
            page.Visible = true;
            page.BringToFront();
        }

        /// <summary>
        /// 切到登录页并挂上登录状态事件；启动默认页和「登录页面」按钮共用这一条路径。
        /// </summary>
        private void ShowLoginPage()
        {
            var page = LoginPageInstance;
            page.LoginStateChanged -= UserPage2_LoginStateChanged;
            page.LoginStateChanged += UserPage2_LoginStateChanged;

            ShowPage(page);
            RefreshUserHeader();
        }

        /// <summary>关闭前释放全部页面实例，确保停止采集 / 断开通讯</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SafeDispose(_pageEmp);
            SafeDispose(_pageData);
            SafeDispose(_pageComm);
            SafeDispose(_pageLogin);
            SafeDispose(_pageMonitor);
            SafeDispose(_pageHelper);
            SafeDispose(_pageIntro);

            _pageEmp = null;
            _pageData = null;
            _pageComm = null;
            _pageLogin = null;
            _pageMonitor = null;
            _pageHelper = null;
            _pageIntro = null;
            _currentPage = null;

            base.OnFormClosing(e);
        }

        private static void SafeDispose(UserControl page)
        {
            if (page == null || page.IsDisposed) return;
            try { page.Dispose(); }
            catch (Exception ex) { LogHelper2.Warn("释放页面失败：" + ex.Message); }
        }
        #endregion

        #region 顶部用户信息
        public void RefreshUserHeader()
        {
            NametoolStripLabel.Text = LoginSession.IsLoggedIn
                ? LoginSession.UserName
                : "未登录";
            RoletoolStripLabel4.Text = LoginSession.IsLoggedIn
                ? LoginSession.Permission
                : "无权限";

            RoletoolStripLabel4.ForeColor = LoginSession.IsSuperAdmin
                ? Color.Green
                : (LoginSession.IsLoggedIn ? Color.OrangeRed : Color.Gray);

            RefreshControlButtons();
        }

        /// <summary>
        /// 按“权限 + 采集状态”刷新启动 / 暂停 / 终止三个按钮：
        /// 未登录或非管理员全部置灰；采集中只能暂停 / 终止；空闲时只能启动。
        /// </summary>
        private void RefreshControlButtons()
        {
            var canControl = LoginSession.IsLoggedIn && LoginSession.IsSuperAdmin;
            var monitor = GetMonitorPageIfExists();
            var acquiring = monitor != null && monitor.IsAcquiring;

            button8.Enabled = canControl && !acquiring;
            button9.Enabled = canControl && acquiring;
            button10.Enabled = canControl && acquiring;
        }

        /// <summary>取出已创建的监控页；页面还没创建时返回 null，避免为了刷新按钮而提前创建页面</summary>
        private MonitorPage GetMonitorPageIfExists()
        {
            return (_pageMonitor != null && !_pageMonitor.IsDisposed) ? _pageMonitor : null;
        }

        private bool CanControlDevice()
        {
            if (LoginSession.IsLoggedIn && LoginSession.IsSuperAdmin) return true;

            MessageBox.Show("只有超级管理员可以启停采集或控制设备，请先在【用户管理】以管理员身份登录。",
                "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        /// <summary>用户页登录 / 注销后回推刷新顶部信息与采集按钮</summary>
        private void UserPage2_LoginStateChanged(object sender, EventArgs e)
        {
            RefreshUserHeader();
        }
        #endregion

        #region 导航按钮
        private void button1_Click(object sender, EventArgs e) { ShowPage(PageEmpInstance); }
        private void button2_Click(object sender, EventArgs e) { ShowPage(DataPageInstance); }
        private void button3_Click(object sender, EventArgs e) { ShowPage(CommunicationPageInstance); }

        private void button4_Click(object sender, EventArgs e)
        {
            // 登录页使用 UserPage2：默认账号填充 + 登录日志，登录 / 注销通过事件回推刷新顶栏
            ShowLoginPage();
        }

        private void button5_Click(object sender, EventArgs e) { ShowPage(MonitorPageInstance); }
        private void button6_Click(object sender, EventArgs e) { ShowPage(HelperPageInstance); }
        private void button7_Click(object sender, EventArgs e) { ShowPage(IntroductionPageInstance); }
        #endregion

        #region 采集控制
        private void button8_Click(object sender, EventArgs e)
        {
            if (!CanControlDevice()) return;

            // 先切页确保监控页已进控件树、Load 完成（相机 / 通讯初始化）
            var monitor = MonitorPageInstance;
            ShowPage(monitor);
            monitor.StartAcquire();
            RefreshControlButtons();
            LogHelper2.Info("用户点击【启动】采集");
        }

        private void button9_Click(object sender, EventArgs e)
        {
            if (!CanControlDevice()) return;

            var monitor = MonitorPageInstance;
            ShowPage(monitor);
            monitor.PauseAcquire();
            RefreshControlButtons();
            LogHelper2.Info("用户点击【暂停】采集");
        }

        private void button10_Click(object sender, EventArgs e)
        {
            if (!CanControlDevice()) return;

            var monitor = MonitorPageInstance;
            ShowPage(monitor);
            monitor.StopAcquire();
            RefreshControlButtons();
            LogHelper2.Info("用户点击【终止】采集");
        }
        #endregion
    }
}
