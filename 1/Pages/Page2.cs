using _1.Helper;
using _1.SqlHepler;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace _1.Pages
{
    /// <summary>
    /// 部门表页面：早期基础数据页，当前未挂导航。
    /// </summary>
    public partial class Page2 : UserControl
    {
        public Page2()
        {
            InitializeComponent();
            LoadDepartment();
        }

        /// <summary>加载部门列表：查询失败只提示，不让构造函数抛出导致整页打不开</summary>
        private void LoadDepartment()
        {
            try
            {
                dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<Department>().ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("部门数据加载失败：" + ex.Message, "数据加载",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LogHelper2.Error("部门表加载失败", ex);
            }
        }
    }
}
