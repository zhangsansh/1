using _1.Pages;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace _1
{
    public partial class Form1 : Form
    {
        private UserControl _currentPage;
        // 页面缓存：保存已经实例化的用户控件
        private readonly Dictionary<Type, UserControl> _pageCache = new Dictionary<Type, UserControl>();

        public Form1()
        {
            InitializeComponent();
            this.Load += Form1_Load;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // ========== 预加载页面：创建实例但不显示 ==========
            PreLoadPage<PageEmp>();
            PreLoadPage<DataPage>();
            PreLoadPage<CommunicationPage>();
            PreLoadPage<IntroductionPage>();
            PreLoadPage<UserPage2>();
            PreLoadPage<MonitorPage>();
            PreLoadPage<HelperPage>();

            InitializePageData();
            Load_Label();

            SwitchPageCached<PageEmp>();
        }

        /// <summary>顶部工具栏显示当前用户与权限</summary>
        private void Load_Label()
        {
            var userName = LoginSession.IsLoggedIn ? LoginSession.UserName : "未登录";
            var permission = LoginSession.IsLoggedIn ? LoginSession.Permission : "未登录";
            NametoolStripLabel.Text = userName;
            RoletoolStripLabel4.Text = permission;

            if (LoginSession.IsSuperAdmin)
            {
                RoletoolStripLabel4.ForeColor = Color.Green;
            }
            else
            {
                RoletoolStripLabel4.ForeColor = Color.Red;
            }

            var canControlDevice = LoginSession.IsLoggedIn && LoginSession.IsSuperAdmin;
            button8.Enabled = canControlDevice;
            button9.Enabled = canControlDevice;
            button10.Enabled = canControlDevice;
        }

        private void InitializePageData()
        {
            GetPage<PageEmp>().InitData();
            GetPage<DataPage>().InitializeData();
            GetPage<CommunicationPage>().InitializePage();
            GetPage<HelperPage>().InitializePage();
            GetPage<MonitorPage>().InitializePage();
        }

        public void RefreshUserHeader()
        {
            Load_Label();
        }

        /// <summary>
        /// 获取页面实例，不存在则新建并缓存（不显示）
        /// </summary>
        /// <typeparam name="T">用户控件类型，必须有无参构造</typeparam>
        /// <returns>页面实例</returns>
        public T GetPage<T>() where T : UserControl, new()
        {
            var type = typeof(T);
            if (!_pageCache.TryGetValue(type, out var page))
            {
                page = new T();
                page.Dock = DockStyle.Fill;
                panel1.Controls.Add(page);
                // 默认隐藏
                page.Visible = false;
                _pageCache.Add(type, page);
            }
            return page as T;
        }

        /// <summary>
        /// 预加载页面，创建实例加入缓存，不切换显示
        /// </summary>
        private void PreLoadPage<T>() where T : UserControl, new()
        {
            GetPage<T>();
        }

        /// <summary>
        /// 切换页面：显示指定页面，其他缓存页面隐藏
        /// </summary>
        public void SwitchPageCached<T>() where T : UserControl, new()
        {
            // 获取页面（已有就拿缓存，没有自动新建）
            var targetPage = GetPage<T>();

            if (_currentPage != null)
            {
                _currentPage.Visible = false;
            }

            _currentPage = targetPage;
            _currentPage.Visible = true;
        }

        private void button1_Click(object sender, EventArgs e) => SwitchPageCached<PageEmp>();
        private void button2_Click(object sender, EventArgs e) => SwitchPageCached<DataPage>();
        private void button3_Click(object sender, EventArgs e) => SwitchPageCached<CommunicationPage>();
        private void button7_Click(object sender, EventArgs e) => SwitchPageCached<IntroductionPage>();
        private void button4_Click(object sender, EventArgs e) => SwitchPageCached<UserPage2>();
        private void button5_Click(object sender, EventArgs e) => SwitchPageCached<MonitorPage>();
        private void button6_Click(object sender, EventArgs e) => SwitchPageCached<HelperPage>();

        /// <summary>启动：切到监控页面并开始采集</summary>
        private void button8_Click(object sender, EventArgs e)
        {
            if (!CanControlDevice()) return;
            SwitchPageCached<MonitorPage>();
            GetPage<MonitorPage>().StartAcquire();
        }

        /// <summary>暂停：暂停监控页面的采集（保留已采集数据）</summary>
        private void button9_Click(object sender, EventArgs e)
        {
            if (!CanControlDevice()) return;
            GetPage<MonitorPage>().PauseAcquire();
        }

        /// <summary>终止：停止采集并清空监控数据</summary>
        private void button10_Click(object sender, EventArgs e)
        {
            if (!CanControlDevice()) return;
            GetPage<MonitorPage>().StopAcquire();
        }

        private bool CanControlDevice()
        {
            if (LoginSession.IsLoggedIn && LoginSession.IsSuperAdmin)
            {
                return true;
            }

            MessageBox.Show("只有超级管理员可以控制产线或设备。", "权限不足",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }
}
