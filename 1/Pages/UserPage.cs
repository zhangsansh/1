using System;
using _1;
using _1.SqlHepler;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace _1.Pages
{
    /// <summary>
    /// 登录页面：管理员与普通用户登录、会话写入 LoginSession、用户列表维护。
    /// </summary>
    public partial class UserPage : UserControl
    {
        private const string SuperAdminName = "admin";
        private const string SuperAdminPassword = "admin123";

        private const string CommonName = "001";
        private const string CommonPassword = "001";

        private SysUser _currentUser;
        private bool _isSuperAdmin;
        private Button ModifyButton;

        public UserPage()
        {
            InitializeComponent();
            comboBox1.SelectedIndex = 0;
            LoginButton.Click += LoginButton_Click;
            PublishButton.Click += PublishButton_Click;
            LogonButton.Click += LogonButton_Click;
            LogonButton.Visible = true;
            ModifyButton = new Button
            {
                Text = "修改用户",
                Font = LoginButton.Font,
                Location = new Point(834, 278),
                Size = new Size(255, 101),
                Enabled = false
            };
            ModifyButton.Click += ModifyButton_Click;
            Controls.Add(ModifyButton);
            LoadDefaultEmployee();
            SetLoggedOutState();
            this.Load += UserPage_Load;
        }

        private void UserPage_Load(object sender, EventArgs e)
        {
            // 页面被缓存复用，重复进入登录页时按当前会话恢复界面状态
            ApplyCurrentSession();
        }

        /// <summary>
        /// 已登录则锁定表单并显示当前身份，未登录则回到可登录状态。
        /// 避免上一次登录留下的只读 / 按钮置灰状态带到下一次进入。
        /// </summary>
        private void ApplyCurrentSession()
        {
            if (!LoginSession.IsLoggedIn)
            {
                SetLoggedOutState();
                // 重新进入未登录页时把默认员工账号（001）填回去，避免每次都要手输
                LoadDefaultEmployee();
                return;
            }

            _isSuperAdmin = LoginSession.IsSuperAdmin;
            NameBox.Text = LoginSession.UserName;
            NumberBox.Text = LoginSession.EmpNo;
            PostBox.Text = _isSuperAdmin ? "全部岗位" : LoginSession.Permission;
            if (_isSuperAdmin) ProductionBox.Text = "全部产线";
            comboBox1.SelectedIndex = _isSuperAdmin ? 1 : 0;
            comboBox1.Enabled = false;
            NameBox.ReadOnly = true;
            NumberBox.ReadOnly = true;
            LoginButton.Enabled = false;
            LogonButton.Enabled = _isSuperAdmin;
            ModifyButton.Enabled = _isSuperAdmin;
            richTextBox1.Text = "当前用户：" + LoginSession.UserName
                + "\r\n身份：" + (_isSuperAdmin ? "超级管理员" : "普通员工")
                + "\r\n权限：" + LoginSession.Permission;
        }

        private void LoadDefaultEmployee()
        {
            try
            {
                NumberBox.Text = CommonName;
                PassWordBox.Text = CommonPassword;
                var employee = SqlSugarHelper.Db.Queryable<Employee>()
                    .Where(x => x.EmpNo == CommonName)
                    .First();
                NameBox.Text = employee == null || string.IsNullOrWhiteSpace(employee.EmpName)
                    ? CommonName
                    : employee.EmpName;
            }
            catch (Exception ex)
            {
                richTextBox1.Text = "无法读取默认员工账户：" + ex.Message;
            }
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            var username = NumberBox.Text.Trim();
            var password = PassWordBox.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("请输入用户名和密码。", "登录提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (username == SuperAdminName && password == SuperAdminPassword)
                {
                    _currentUser = null;
                    _isSuperAdmin = true;
                    LoadUserData();
                    LogHelper.WriteLog("超级管理员登录成功：" + SuperAdminName);
                RefreshMainFormHeader();
                    return;
                }

                var employee = SqlSugarHelper.Db.Queryable<Employee>()
                    .Where(x => x.EmpNo == username && x.Status == 1)
                    .First();
                var user = employee == null
                    ? SqlSugarHelper.Db.Queryable<SysUser>()
                        .Where(x => x.Username == username && x.Password == password && x.Status == 1)
                        .First()
                    : SqlSugarHelper.Db.Queryable<SysUser>()
                        .Where(x => x.EmployeeId == employee.Id && x.Password == password && x.Status == 1)
                        .First();

                if (user == null || user.EmployeeId == null)
                {
                    MessageBox.Show("员工账号或密码错误，或账号已停用。", "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                _currentUser = user;
                _isSuperAdmin = false;
                user.LastLoginTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                SqlSugarHelper.Update(user);
                LoadUserData();
                LogHelper.WriteLog("普通用户登录成功：" + user.Username);
                RefreshMainFormHeader();
            }
            catch (Exception ex)
            {
                MessageBox.Show("登录或读取数据库失败：" + ex.Message, "系统错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadUserData()
        {
            var rows = _isSuperAdmin
                ? SqlSugarHelper.Db.Queryable<VEmpFull>().ToList()
                : SqlSugarHelper.Db.Queryable<VEmpFull>().Where(x => x.UserId == _currentUser.Id).ToList();

            if (_isSuperAdmin)
            {
                LoginSession.SignInSuperAdmin("000", "超级管理员", "超级管理员");
            }
            else
            {
                // 视图可能查不到行（例如账号已停用），此时用 sys_user 的账号信息兜底，避免空引用
                var first = rows.Count > 0 ? rows[0] : null;
                var permission = first != null && !string.IsNullOrWhiteSpace(first.RoleNames)
                    ? first.RoleNames
                    : "普通用户";
                var empNo = first != null && !string.IsNullOrWhiteSpace(first.EmpNo)
                    ? first.EmpNo
                    : _currentUser.Username;
                var empName = first != null && !string.IsNullOrWhiteSpace(first.EmpName)
                    ? first.EmpName
                    : _currentUser.Username;
                LoginSession.SignInEmployee(empNo, empName, permission);
            }

            dataGridView1.DataSource = rows;
            richTextBox1.Text = _isSuperAdmin
                ? "当前用户：" + LoginSession.UserName + "\r\n身份：超级管理员\r\n权限：" + LoginSession.Permission
                : "当前用户：" + LoginSession.UserName + "\r\n身份：普通员工\r\n权限：" + LoginSession.Permission + "\r\n登录时间：" + _currentUser.LastLoginTime;
            LoginButton.Enabled = false;
            LogonButton.Enabled = _isSuperAdmin;
            ModifyButton.Enabled = _isSuperAdmin;
            NameBox.ReadOnly = true;
            NumberBox.ReadOnly = true;
            comboBox1.SelectedIndex = _isSuperAdmin ? 1 : 0;
            comboBox1.Enabled = false;

            if (!_isSuperAdmin && rows.Count > 0)
            {
                var employee = rows[0];
                NameBox.Text = employee.Username;
                NumberBox.Text = employee.EmpNo;
                PostBox.Text = employee.PostName;
                ProductionBox.Text = employee.LineName;
            }
            else if (_isSuperAdmin)
            {
                PostBox.Text = "全部岗位";
                ProductionBox.Text = "全部产线";
            }
        }

        private void PublishButton_Click(object sender, EventArgs e)
        {
            _currentUser = null;
            _isSuperAdmin = false;
            if (LoginSession.IsLoggedIn)
            {
                LogHelper.WriteLog("用户登出：" + LoginSession.UserName);
            }
            LoginSession.SignOut();
            SetLoggedOutState();
            LoadDefaultEmployee();
            RefreshMainFormHeader();
        }

        public void RefreshMainFormHeader()
        {
            var form = FindForm() as Form1;
            if (form != null)
            {
                form.RefreshUserHeader();
            }
        }

        private void ModifyButton_Click(object sender, EventArgs e)
        {
            if (!LoginSession.IsSuperAdmin)
            {
                MessageBox.Show("只有超级管理员可以修改用户。", "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selected = dataGridView1.CurrentRow == null
                ? null
                : dataGridView1.CurrentRow.DataBoundItem as VEmpFull;
            if (selected == null || !selected.UserId.HasValue)
            {
                MessageBox.Show("请先在列表中选择一个已注册用户。", "修改用户", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var modifyForm = new Form())
            using (var passwordBox = new TextBox())
            using (var saveButton = new Button())
            using (var cancelButton = new Button())
            {
                modifyForm.Text = "修改用户密码 - " + selected.EmpName;
                modifyForm.StartPosition = FormStartPosition.CenterParent;
                modifyForm.ClientSize = new Size(360, 140);
                modifyForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                modifyForm.MaximizeBox = false;
                modifyForm.MinimizeBox = false;
                AddRegisterField(modifyForm, "新密码：", passwordBox, 20);
                passwordBox.PasswordChar = '*';

                saveButton.Text = "保存";
                saveButton.Location = new Point(90, 75);
                saveButton.Size = new Size(90, 30);
                saveButton.DialogResult = DialogResult.OK;
                modifyForm.Controls.Add(saveButton);
                cancelButton.Text = "取消";
                cancelButton.Location = new Point(200, 75);
                cancelButton.Size = new Size(90, 30);
                cancelButton.DialogResult = DialogResult.Cancel;
                modifyForm.Controls.Add(cancelButton);
                modifyForm.AcceptButton = saveButton;
                modifyForm.CancelButton = cancelButton;

                if (modifyForm.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(passwordBox.Text))
                {
                    return;
                }

                var user = SqlSugarHelper.Db.Queryable<SysUser>().InSingle(selected.UserId.Value);
                if (user == null)
                {
                    MessageBox.Show("用户不存在，可能已被删除。", "修改失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                user.Password = passwordBox.Text;
                SqlSugarHelper.Update(user);
                LogHelper.WriteLog("管理员修改用户密码：" + selected.EmpNo + "，姓名：" + selected.EmpName);
                MessageBox.Show("用户密码修改成功。", "修改成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void LogonButton_Click(object sender, EventArgs e)
        {
            if (!LoginSession.IsSuperAdmin)
            {
                MessageBox.Show("只有超级管理员可以注册用户。", "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var registerForm = new Form())
            using (var employeeNoBox = new TextBox())
            using (var passwordBox = new TextBox())
            using (var confirmPasswordBox = new TextBox())
            using (var registerButton = new Button())
            using (var cancelButton = new Button())
            {
                registerForm.Text = "员工注册";
                registerForm.StartPosition = FormStartPosition.CenterParent;
                registerForm.ClientSize = new Size(360, 220);
                registerForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                registerForm.MaximizeBox = false;
                registerForm.MinimizeBox = false;

                AddRegisterField(registerForm, "员工工号：", employeeNoBox, 20);
                AddRegisterField(registerForm, "登录密码：", passwordBox, 65);
                AddRegisterField(registerForm, "确认密码：", confirmPasswordBox, 110);
                passwordBox.PasswordChar = '*';
                confirmPasswordBox.PasswordChar = '*';

                registerButton.Text = "注册";
                registerButton.Location = new Point(90, 160);
                registerButton.Size = new Size(90, 30);
                registerButton.DialogResult = DialogResult.OK;
                registerForm.Controls.Add(registerButton);

                cancelButton.Text = "取消";
                cancelButton.Location = new Point(200, 160);
                cancelButton.Size = new Size(90, 30);
                cancelButton.DialogResult = DialogResult.Cancel;
                registerForm.Controls.Add(cancelButton);
                registerForm.AcceptButton = registerButton;
                registerForm.CancelButton = cancelButton;

                if (registerForm.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                RegisterEmployee(employeeNoBox.Text.Trim(), passwordBox.Text, confirmPasswordBox.Text);
            }
        }

        private static void AddRegisterField(Form form, string labelText, TextBox textBox, int top)
        {
            var label = new Label
            {
                Text = labelText,
                AutoSize = true,
                Location = new Point(25, top + 5)
            };
            textBox.Location = new Point(115, top);
            textBox.Size = new Size(210, 25);
            form.Controls.Add(label);
            form.Controls.Add(textBox);
        }

        private void RegisterEmployee(string employeeNo, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(employeeNo) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("请输入员工工号和密码。", "注册提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show("两次输入的密码不一致。", "注册提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var employee = SqlSugarHelper.Db.Queryable<Employee>()
                    .Where(x => x.EmpNo == employeeNo && x.Status == 1)
                    .First();
                if (employee == null)
                {
                    MessageBox.Show("未找到有效员工工号，请联系管理员。", "注册失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var existingUser = SqlSugarHelper.Db.Queryable<SysUser>()
                    .Where(x => x.EmployeeId == employee.Id || x.Username == employee.EmpName)
                    .First();
                if (existingUser != null)
                {
                    MessageBox.Show("该员工已经注册，不能重复注册。", "注册失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var user = new SysUser
                {
                    EmployeeId = employee.Id,
                    Username = employee.EmpName,
                    Password = password,
                    Avatar = string.Empty,
                    Status = 1,
                    LastLoginTime = string.Empty,
                    CreateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
                if (!SqlSugarHelper.Insert(user))
                {
                    throw new InvalidOperationException("数据库没有插入用户记录，请检查 sys_user 表结构和约束。");
                }
                LogHelper.WriteLog("员工注册成功：" + employeeNo + "，姓名：" + employee.EmpName);
                NameBox.Text = employeeNo;
                NumberBox.Text = password;
                MessageBox.Show("注册成功，请使用员工工号和密码登录。", "注册成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("员工注册失败：" + employeeNo + "，原因：" + ex.Message);
                MessageBox.Show("注册失败：" + ex.Message, "系统错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetLoggedOutState()
        {
            LoginButton.Enabled = true;
            LogonButton.Enabled = false;
            ModifyButton.Enabled = false;
            NameBox.ReadOnly = false;
            NumberBox.ReadOnly = false;
            NumberBox.Clear();
            comboBox1.Enabled = true;
            comboBox1.SelectedIndex = 0;
            PostBox.Clear();
            ProductionBox.Clear();
            dataGridView1.DataSource = null;
            richTextBox1.Text = "尚未登录，请使用普通员工账号登录。";
        }

        private void ProductionBox_TextChanged(object sender, EventArgs e)
        {

        }

    }
}



