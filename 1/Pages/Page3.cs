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
    /// 岗位表页面：早期基础数据页，当前未挂导航。
    /// </summary>
    public partial class Page3 : UserControl
    {
        public Page3()
        {
            InitializeComponent();
            LoadPosts();
        }

        /// <summary>加载岗位列表：查询失败只提示，不让构造函数抛出导致整页打不开</summary>
        private void LoadPosts()
        {
            try
            {
                dataGridView1.DataSource = SqlSugarHelper.Db.Queryable<Post>().ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("岗位数据加载失败：" + ex.Message, "数据加载",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LogHelper2.Error("岗位表加载失败", ex);
            }
        }
    }
}
