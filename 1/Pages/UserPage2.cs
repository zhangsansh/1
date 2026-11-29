using _1.Helper;
using _1.SqlHepler;
using System;
using System.Linq;
using System.Windows.Forms;

namespace _1.Pages
{
    /// <summary>
    /// 备用登录页面：带默认示例账号填充；登录成功后写入 LoginSession 并通知宿主刷新头部。
    /// </summary>
    public partial class UserPage2 : UserControl
    {
        /// <summary>登录 / 注销后触发，宿主窗体据此刷新用户信息与按钮权限</summary>
        public event EventHandler LoginStateChanged;

        public string SomeInfo { get; private set; }
        public string UserName { get; private set; }
        public string UserRole { get; private set; }

        private bool _isLoggedIn;
        private bool _registerMode;

        public UserPage2()
        {
            InitializeComponent();
            this.Load += UserPage2_Load;
        }

        private void UserPage2_Load(object sender, EventArgs e)
        {
            // Load 会因页面显隐被多次触发，这里只初始化一次
            this.Load -= UserPage2_Load;

            PassWordtxt.PasswordChar = '●';

            if (LoginSession.IsLoggedIn)
            {
                // 全局已有登录会话（例如刚从正式登录页登录），本页直接跟随，避免两套状态打架
                ApplyLoggedInFromSession();
            }
            else
            {
                FillDemoAccount();
                RefreshGrid();
                // 初始为登录态：可填工号密码，不可注册
                EnterLoginMode();
            }

            AppendLog("用户页面加载完成");
        }

        /// <summary>把全局会话回显到本页并锁定表单</summary>
        private void ApplyLoggedInFromSession()
        {
            _isLoggedIn = true;
            EmpNumbertxt.Text = LoginSession.EmpNo;
            Nametxt.Text = LoginSession.UserName;
            Postxt.Text = LoginSession.Permission;
            comboBox1.Text = LoginSession.IsSuperAdmin ? "管理员" : LoginSession.Permission;
            if (LoginSession.IsSuperAdmin) Linetxt.Text = "全部";
            LockAfterLogin();
            RefreshGrid();
        }

        public void InitData()
        {
            SomeInfo = "员工页面预加载信息";
            UserName = Nametxt.Text;
            UserRole = comboBox1.SelectedItem?.ToString();
        }

        #region 表单与状态
        /// <summary>默认演示账号的姓名，库里有多条账号时优先用它</summary>
        private const string DefaultEmployeeName = "张三";

        private void FillDemoAccount()
        {
            // 默认登录用户固定为“张三”：先按姓名取库里的账号，取不到再退回列表第一条。
            // 这样即使以后新增/调整账号顺序，打开页面填的仍是张三那组工号密码。
            try
            {
                var all = SqlSugarHelper.Db.Queryable<VEmpUser>().ToList();
                var account = all.Where(u => u.EmpName == DefaultEmployeeName).FirstOrDefault()
                    ?? all.FirstOrDefault();

                if (account != null)
                {
                    EmpNumbertxt.Text = account.EmpNo;
                    PassWordtxt.Text = account.Password;
                    Nametxt.Text = account.EmpName;
                    Postxt.Text = account.PostName;
                    Linetxt.Text = account.LineName;
                    if (comboBox1.Items.Count > 0) comboBox1.SelectedIndex = 0;
                    return;
                }
            }
            catch (Exception ex)
            {
                LogHelper2.Warn("读取默认登录账号失败：" + ex.Message);
            }

            // 兜底：数据库不可读时仍给张三的静态示例，方便查看界面
            EmpNumbertxt.Text = "E001";
            PassWordtxt.Text = "123456";
            if (comboBox1.Items.Count > 0) comboBox1.SelectedIndex = 0;
            Nametxt.Text = DefaultEmployeeName;
            Postxt.Text = "生产";
            Linetxt.Text = "生产线1";
        }

        private void ClearForm()
        {
            EmpNumbertxt.Text = string.Empty;
            PassWordtxt.Text = string.Empty;
            comboBox1.SelectedIndex = -1;
            comboBox1.Text = string.Empty;
            Nametxt.Text = string.Empty;
            Postxt.Text = string.Empty;
            Linetxt.Text = string.Empty;
        }

        /// <summary>登录态：只能输入工号密码，姓名岗位产线只读</summary>
        private void EnterLoginMode()
        {
            _registerMode = false;
            SetReadOnly(false);
            Nametxt.ReadOnly = true;
            Postxt.ReadOnly = true;
            Linetxt.ReadOnly = true;
            comboBox1.Enabled = false;

            LoginButton.Enabled = !_isLoggedIn;
            LogonButton.Enabled = false;
            PublishButton.Text = "清空";
        }

        /// <summary>注册态：全部字段可录</summary>
        private void EnterRegisterMode()
        {
            _registerMode = true;
            SetReadOnly(false);
            comboBox1.Enabled = true;

            LoginButton.Enabled = !_isLoggedIn;
            LogonButton.Enabled = true;
            PublishButton.Text = "清空";
        }

        /// <summary>登录成功后锁死表单，防止改动他人信息</summary>
        private void LockAfterLogin()
        {
            SetReadOnly(true);
            comboBox1.Enabled = false;
            LoginButton.Enabled = false;
            LogonButton.Enabled = false;
            PublishButton.Text = "登出";
        }

        private void SetReadOnly(bool readOnly)
        {
            EmpNumbertxt.ReadOnly = readOnly;
            PassWordtxt.ReadOnly = readOnly;
            Nametxt.ReadOnly = readOnly;
            Postxt.ReadOnly = readOnly;
            Linetxt.ReadOnly = readOnly;
        }

        private void RefreshGrid()
        {
            try
            {
                if (_isLoggedIn && LoginSession.IsSuperAdmin)
                {
                    dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<VEmpUser>().ToList();
                }
                else
                {
                    dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<VEmpUser2>().ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载用户列表失败：" + ex.Message);
                LogHelper2.Error("加载用户列表失败", ex);
            }
        }


        private void AppendLog(string msg)
        {
            richTextBox1.AppendText(msg + Environment.NewLine);
            LogHelper2.Info(msg);
        }
        #endregion

        /// <summary>
        /// 【登出 / 清空】：已登录时注销会话；未登录时清空表单并进入注册态。
        /// 原先按钮写“登出”却只清空表单，登出语义与行为不一致。
        /// </summary>
        private void PublishButton_Click(object sender, EventArgs e)
        {
            if (_isLoggedIn)
            {
                SignOut();
                return;
            }

            ClearForm();
            dataGridView1.DataSource = null;
            EnterRegisterMode();
            AppendLog("表单已清空，可录入新账号");
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            if (_isLoggedIn)
            {
                MessageBox.Show("当前已登录，请先注销再切换账号。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string empNo = EmpNumbertxt.Text.Trim();
            string pwd = PassWordtxt.Text.Trim();

            if (string.IsNullOrEmpty(empNo) || string.IsNullOrEmpty(pwd))
            {
                MessageBox.Show("请输入工号和密码！");
                return;
            }

            try
            {
                if (empNo == "admin" && pwd == "admin123")
                {
                    EmpNumbertxt.Text = "000";
                    Nametxt.Text = "超级管理员";
                    Postxt.Text = "开发";
                    Linetxt.Text = "全部";
                    comboBox1.Text = "管理员";

                    LoginSession.SignInSuperAdmin("000", "超级管理员", "管理员");
                    _isLoggedIn = true;
                    LockAfterLogin();

                    AppendLog("超级管理员登录成功！");
                }
                else
                {
                    var userInfo = SqlSugarHelper.Db.Queryable<VEmpUser>()
                        .Where(u => u.EmpNo == empNo && u.Password == pwd)
                        .ToList()
                        .FirstOrDefault();

                    if (userInfo == null)
                    {
                        MessageBox.Show("工号或密码错误！");
                        return;
                    }

                    EmpNumbertxt.Text = userInfo.EmpNo;
                    Nametxt.Text = userInfo.EmpName;
                    Postxt.Text = userInfo.PostName;
                    Linetxt.Text = userInfo.LineName;
                    comboBox1.Text = userInfo.PostName;

                    LoginSession.SignInEmployee(userInfo.EmpNo, userInfo.EmpName, userInfo.PostName);
                    _isLoggedIn = true;
                    LockAfterLogin();

                    AppendLog($"用户 {empNo} 登录成功！");
                }

                PassWordtxt.Text = string.Empty;
                RefreshGrid();
                LoginStateChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show("登录异常：" + ex.Message);
                LogHelper2.Error("用户登录异常", ex);
            }
        }

        private void LogonButton_Click(object sender, EventArgs e)
        {
            if (!_registerMode)
            {
                MessageBox.Show("请先点击【清空】进入注册状态。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string empNo = EmpNumbertxt.Text.Trim();
            string pwd = PassWordtxt.Text.Trim();
            string name = Nametxt.Text.Trim();
            string post = Postxt.Text.Trim();
            string line = Linetxt.Text.Trim();
            string role = comboBox1.Text.Trim();

            if (string.IsNullOrEmpty(empNo) || string.IsNullOrEmpty(pwd)
                || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(role))
            {
                MessageBox.Show("工号、密码、姓名、角色不能为空！");
                return;
            }

            try
            {
                // v_emp_user 是只读视图，不能作为写入目标；注册必须落到 employee + sys_user 实体表
                var employee = SqlSugarHelper.Db.Queryable<Employee>()
                    .Where(x => x.EmpNo == empNo && x.Status == 1)
                    .First();
                if (employee == null)
                {
                    MessageBox.Show("未找到该工号对应的在职员工档案，请先在员工页面建档。", "注册失败",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var existingUser = SqlSugarHelper.Db.Queryable<SysUser>()
                    .Where(x => x.EmployeeId == employee.Id || x.Username == employee.EmpName)
                    .First();
                if (existingUser != null)
                {
                    MessageBox.Show("该员工已经注册账号，不能重复注册！", "注册失败",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 登录账号只写 sys_user；姓名、岗位、产线由员工档案决定，表单上的值仅作核对
                var newUser = new SysUser
                {
                    EmployeeId = employee.Id,
                    Username = string.IsNullOrWhiteSpace(name) ? employee.EmpName : name,
                    Password = pwd,
                    Avatar = string.Empty,
                    Status = 1,
                    LastLoginTime = string.Empty,
                    CreateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
                if (!SqlSugarHelper.Insert(newUser))
                {
                    throw new InvalidOperationException("数据库没有写入用户记录，请检查 sys_user 表结构。");
                }

                AppendLog($"注册成功：工号 {empNo}，姓名 {name}，角色 {role}，岗位 {post}，产线 {line}");
                MessageBox.Show("注册成功！");

                ClearForm();
                EnterLoginMode();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("注册失败：" + ex.Message);
                LogHelper2.Error("用户注册异常", ex);
            }
        }

        /// <summary>供主窗体注销时调用（如顶部右键菜单或多账号切换）</summary>
        public void SignOut()
        {
            _isLoggedIn = false;
            LoginSession.SignOut();
            ClearForm();
            EnterLoginMode();
            // 注销后回填默认账号，下次进入可直接点登录
            FillDemoAccount();
            RefreshGrid();
            AppendLog("已注销");
            LoginStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
