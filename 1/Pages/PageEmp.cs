using _1.Helper;
using _1.SqlHepler;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace _1.Pages
{
    /// <summary>
    /// 员工页面：按工号 / 姓名 / 角色 / 产线 / 岗位组合查询员工台账。
    /// </summary>
    public partial class PageEmp : UserControl
    {
        private int _lastLineIndex;
        private static readonly Color ColorDebug = Color.Gray;
        private static readonly Color ColorInfo = Color.Black;
        private static readonly Color ColorWarn = Color.DarkOrange;
        private static readonly Color ColorError = Color.Crimson;

        public PageEmp()
        {
            InitializeComponent();
            this.Load += PageEmp_Load;
        }

        private void PageEmp_Load(object sender, EventArgs e)
        {
            LoadEmpTable();
            LogHelper2.Info("员工页面加载完成");
            LoadLogView(isFirst: true);
        }

        public void InitData()
        {
            LoadEmpTable();
            RefreshLogView();
        }

        /// <summary>
        /// 加载员工，不带条件 = 加载全部
        /// </summary>
        private void LoadEmpTable()
        {
            LoadEmpByCondition(null, null, null, null, null);
        }

        /// <summary>
        /// 多条件查询核心
        /// </summary>
        private void LoadEmpByCondition(string empNo, string name, string role, string line, string post)
        {
            try
            {
                var query = SqlSugarHelper.Db.Queryable<VEmpFull>();

                if (!string.IsNullOrWhiteSpace(empNo))
                    query = query.Where(it => it.EmpNo.Contains(empNo));

                if (!string.IsNullOrWhiteSpace(name))
                    query = query.Where(it => it.EmpName.Contains(name));

                if (!string.IsNullOrWhiteSpace(role))
                    query = query.Where(it => it.RoleNames.Contains(role));

                if (!string.IsNullOrWhiteSpace(line))
                    query = query.Where(it => it.LineName.Contains(line));

                if (!string.IsNullOrWhiteSpace(post))
                    query = query.Where(it => it.PostName.Contains(post));

                //if (selectDate.HasValue)
                //{
                //    // 如果 EntryDate 是 DateTime 类型（推荐）
                //    query = query.Where(it => it.EntryDate.Date == selectDate.Value.Date);

                //    // 如果你的数据库里 EntryDate 确实存成字符串，改用下面这一行，注释上面一句
                //    // string dateStr = selectDate.Value.Date.ToString("yyyy-MM-dd");
                //    // query = query.Where(it => it.EntryDate == dateStr);
                //}

                var list = query.ToList();
                dataGridView1.DataSource = list;

                LogHelper2.Info($"员工查询完成，返回记录数：{list.Count}");
                LoadLogView(isFirst: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载员工列表失败：" + ex.Message);
                LogHelper2.Error("员工列表加载异常", ex);
            }
        }

        /// <summary>
        /// 查询按钮点击事件
        /// </summary>
        private void Sreachbutton1_Click(object sender, EventArgs e)
        {
            var empNo = NumbertextBox1.Text.Trim();
            var name = NametextBox2.Text.Trim();
            var role = PRoletextBox3.Text.Trim();
            var line = LinetextBox4.Text.Trim();
            var post = PostextBox5.Text.Trim();
           // var selDate = dateTimePicker1.Checked ? (DateTime?)dateTimePicker1.Value : null;

            LoadEmpByCondition(empNo, name, role, line, post);
        }

        /// <summary>
        /// 对外刷新日志（定时器、按钮调用这个）
        /// </summary>
        public void RefreshLogView()
        {
            LoadLogView(isFirst: false);
        }

        private void LoadLogView(bool isFirst)
        {
            if (richTextBox1.InvokeRequired)
            {
                richTextBox1.Invoke(new Action(() => LoadLogView(isFirst)));
                return;
            }

            try
            {
                var allLines = LogHelper2.ReadRawLines();

                if (isFirst)
                {
                    richTextBox1.Clear();
                    _lastLineIndex = 0;
                }

                var newLines = allLines.Skip(_lastLineIndex).ToArray();
                if (newLines.Length == 0) return;

                var entries = LogHelper2.ParseLogLines(newLines);

                foreach (var entry in entries)
                {
                    Color c;
                    switch (entry.Level)
                    {
                        case LogLevel.Debug:
                            c = ColorDebug;
                            break;
                        case LogLevel.Info:
                            c = ColorInfo;
                            break;
                        case LogLevel.Warn:
                            c = ColorWarn;
                            break;
                        case LogLevel.Error:
                            c = ColorError;
                            break;
                        default:
                            c = Color.Black;
                            break;
                    }
                    AppendColorText(entry.RawContent, c);
                }

                _lastLineIndex = allLines.Length;

                richTextBox1.SelectionStart = richTextBox1.TextLength;
                richTextBox1.ScrollToCaret();
            }
            catch (Exception ex)
            {
                LogHelper2.Error("页面渲染日志异常", ex);
            }
        }

        private void AppendColorText(string text, Color color)
        {
            richTextBox1.SelectionStart = richTextBox1.TextLength;
            richTextBox1.SelectionColor = color;
            richTextBox1.AppendText(text + Environment.NewLine);
        }
       
    }
}
