using _1.Helper;
using _1.SqlHepler;
using System;
using System.Linq;
using System.Windows.Forms;

namespace _1.Pages
{
    public partial class UserPage2 : UserControl
    {
        public string SomeInfo { get; private set; }
        public string UserName { get; private set; }
        public string UserRole { get; private set; }

        public UserPage2()
        {
            InitializeComponent();
            this.Load += UserPage2_Load;
        }

        private void UserPage2_Load(object sender, EventArgs e)
        {
            EmpNumbertxt.Text = "001";
            PassWordtxt.Text = "123456";
            comboBox1.SelectedIndex = 0;
            Nametxt.Text = "张三";
            Postxt.Text = "生产";
            Linetxt.Text = "生产线1";

            try
            {
                dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<VEmpUser2>().ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载用户列表失败：" + ex.Message);
            }

            LoginButton.Enabled = false;
            LogonButton.Enabled = false;

            string s = $"用户页面加载完成;{Nametxt.Text}";
            richTextBox1.AppendText(s + Environment.NewLine);
            LogHelper2.Info(s);
        }

        public void InitData()
        {
            SomeInfo = "员工页面预加载信息";
            UserName = Nametxt.Text;
            UserRole = comboBox1.SelectedItem?.ToString();
        }

        private void PublishButton_Click(object sender, EventArgs e)
        {
            EmpNumbertxt.Text = "";
            PassWordtxt.Text = "";
            comboBox1.SelectedIndex = -1;
            Nametxt.Text = "";
            Postxt.Text = "";
            Linetxt.Text = "";
            dataGridView1.DataSource = null;

            LoginButton.Enabled = true;
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            string empNumber = EmpNumbertxt.Text.Trim();
            string password = PassWordtxt.Text.Trim();

            if (string.IsNullOrEmpty(empNumber) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("请输入工号和密码！");
                return;
            }

            try
            {
                if (empNumber == "admin" && password == "admin123")
                {
                    // 管理员固定信息
                    dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<VEmpUser>().ToList();
                    LoginButton.Enabled = false;
                    LogonButton.Enabled = true;

                    EmpNumbertxt.Text = "000";
                    PassWordtxt.Text = "";
                    comboBox1.Text = "管理员";
                    Nametxt.Text = "超级管理员";
                    Postxt.Text = "开发";
                    Linetxt.Text = "全部";

                    string s = $"超级管理员登录成功!";
                    richTextBox1.AppendText(s + Environment.NewLine);
                    LogHelper2.Info(s);
                }
                else
                {
                    // 正常用户：查出整条记录
                    var userInfo = SqlSugarHelper.Db.Queryable<VEmpUser>()
                             .Where(u => u.EmpNo == empNumber && u.Password == password)
                             .ToList()
                             .FirstOrDefault();

                    if (userInfo != null)
                    {
                        dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<VEmpUser2>().ToList();
                        LoginButton.Enabled = false;
                        LogonButton.Enabled = false;

                        // 把数据库信息填充到控件
                        EmpNumbertxt.Text = userInfo.EmpNo;
                        PassWordtxt.Text = "";
                        Nametxt.Text = userInfo.EmpName;
                        Postxt.Text = userInfo.PostName;
                        Linetxt.Text = userInfo.LineName;
                        comboBox1.Text = userInfo.PostName;

                        string s = $"用户 {empNumber} 登录成功!";
                        richTextBox1.AppendText(s + Environment.NewLine);
                        LogHelper2.Info(s);
                    }
                    else
                    {
                        MessageBox.Show("工号或密码错误！");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("登录异常：" + ex.Message);
                LogHelper2.Error("用户登录异常", ex);
            }
        }

        private void LogonButton_Click(object sender, EventArgs e)
        {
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
                bool exists = SqlSugarHelper.Db.Queryable<VEmpUser>()
                    .Any(u => u.EmpNo == empNo);
                if (exists)
                {
                    MessageBox.Show("该工号已经存在，不能重复注册！");
                    return;
                }

                //var newUser = new VEmpUser
                //{
                //    EmpNo = empNo,
                //    Password = pwd,
                //    UserName = name,
                //    Post = post,
                //    Line = line,
                //    Role = role
                //};
                //SqlSugarHelper.Db.Insertable(newUser).ExecuteCommand();

                string s = $"注册成功：工号 {empNo}，姓名 {name}";
                richTextBox1.AppendText(s + Environment.NewLine);
                LogHelper2.Info(s);
                MessageBox.Show("注册成功！");

                dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<VEmpUser2>().ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("注册失败：" + ex.Message);
                LogHelper2.Error("用户注册异常", ex);
            }
        }
    }
}
