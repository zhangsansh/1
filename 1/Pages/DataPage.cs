using _1.SqlHepler;
using SqlSugar;
using System;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace _1.Pages
{
    /// <summary>
    /// 数据页面：四张统计图，数据全部来自视图 v_emp_full。
    /// </summary>
    public partial class DataPage : UserControl
    {
        private bool _initialized;

        public DataPage()
        {
            InitializeComponent();
            this.Load += DataPage_Load;
        }

        private void DataPage_Load(object sender, EventArgs e)
        {
            InitializeData();
        }

        public void InitializeData()
        {
            if (_initialized) return;
            _initialized = true;
            InitAllChartStyle();
            LoadChart_DeptPie();
            LoadChart_LineBar();
            LoadChart_EntryLine();
            LoadChart_RegionBar();
        }

        private void InitAllChartStyle()
        {
            var charts = new[] { chart1, chart2, chart3, chart4 };
            foreach (var c in charts)
            {
                c.ChartAreas[0].AxisX.LabelStyle.Angle = -30;
                c.ChartAreas[0].AxisX.MajorGrid.Enabled = false;
                c.ChartAreas[0].AxisY.MajorGrid.LineColor = System.Drawing.Color.LightGray;

                c.Legends.Clear();
                c.Legends.Add(new Legend("Legend1"));
            }

            chart4.ChartAreas[0].AxisY.LabelStyle.Angle = 0;
            chart4.ChartAreas[0].AxisX.Title = "人数";
        }

        /// <summary>
        /// chart1 饼图：部门员工占比
        /// </summary>
        private void LoadChart_DeptPie()
        {
            try
            {
                chart1.Series.Clear();
                var series = new Series("部门员工分布")
                {
                    ChartType = SeriesChartType.Pie,
                    IsValueShownAsLabel = true,
                    Label = "#VALX\n#VAL 人"
                };

                var empList = SqlSugarHelper.Db.Queryable<VEmpFull>()
                    .Where(it => !string.IsNullOrEmpty(it.DeptName))
                    .ToList();

                var group = empList
                    .GroupBy(x => x.DeptName)
                    .Select(g => new { DeptName = g.Key, Count = g.Count() })
                    .ToList();

                foreach (var item in group)
                {
                    series.Points.AddXY(item.DeptName, item.Count);
                }

                chart1.Series.Add(series);
                chart1.Titles.Clear();
                chart1.Titles.Add("各部门员工占比");
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载部门饼图异常：" + ex.Message);
            }
        }

        /// <summary>
        /// chart2 柱状图：各产线员工数量
        /// </summary>
        private void LoadChart_LineBar()
        {
            try
            {
                chart2.Series.Clear();
                var series = new Series("产线人数")
                {
                    ChartType = SeriesChartType.Column,
                    IsValueShownAsLabel = true,
                    Label = "#VAL 人"
                };

                var empList = SqlSugarHelper.Db.Queryable<VEmpFull>()
                    .Where(it => !string.IsNullOrEmpty(it.LineName))
                    .ToList();

                var group = empList
                    .GroupBy(x => x.LineName)
                    .Select(g => new { LineName = g.Key, Count = g.Count() })
                    .ToList();

                foreach (var item in group)
                {
                    series.Points.AddXY(item.LineName, item.Count);
                }

                chart2.Series.Add(series);
                chart2.Titles.Clear();
                chart2.Titles.Add("各产线员工数量");
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载产线柱状图异常：" + ex.Message);
            }
        }

        /// <summary>
        /// chart3 柱状图：各岗位员工数量
        /// </summary>
        private void LoadChart_EntryLine()
        {
            try
            {
                chart3.Series.Clear();
                var series = new Series("岗位人数")
                {
                    ChartType = SeriesChartType.Column,
                    IsValueShownAsLabel = true,
                    Label = "#VAL 人"
                };

                var empList = SqlSugarHelper.Db.Queryable<VEmpFull>()
                      .Where(it => !string.IsNullOrEmpty(it.PostName))
                      .ToList();

                var group = empList
                    .GroupBy(x => x.PostName)
                    .Select(g => new { PostName = g.Key, Count = g.Count() })
                    .ToList();

                foreach (var item in group)
                {
                    series.Points.AddXY(item.PostName, item.Count);
                }

                chart3.Series.Add(series);
                chart3.Titles.Clear();
                chart3.Titles.Add("各岗位员工数量");
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载岗位统计异常：" + ex.Message);
            }
        }

        /// <summary>
        /// chart4 横向条形图：工资区间分布
        /// </summary>
        private void LoadChart_RegionBar()
        {
            try
            {
                chart4.Series.Clear();
                var series = new Series("工资区间人数")
                {
                    ChartType = SeriesChartType.Bar,
                    IsValueShownAsLabel = true,
                    Label = "#VAL 人"
                };

                var empList = SqlSugarHelper.Db.Queryable<VEmpFull>().ToList();

                var rangeList = new[]
                {
                    new { RangeName = "3000以下", Min = 0, Max = 3000 },
                    new { RangeName = "3000~5000", Min = 3000, Max = 5000 },
                    new { RangeName = "5000~8000", Min = 5000, Max = 8000 },
                    new { RangeName = "8000~12000", Min = 8000, Max = 12000 },
                    new { RangeName = "12000以上", Min = 12000, Max = int.MaxValue }
                };

                foreach (var r in rangeList)
                {
                    int cnt = empList.Count(e => e.BaseSalary >= r.Min && e.BaseSalary < r.Max);
                    series.Points.AddXY(r.RangeName, cnt);
                }

                chart4.Series.Add(series);
                chart4.Titles.Clear();
                chart4.Titles.Add("员工工资区间分布");
            }
            catch (Exception ex)
            {
                MessageBox.Show("加载工资区间分布条形图异常：" + ex.Message);
            }
        }

        /// <summary>
        /// 对外统一刷新全部图表，按钮/定时器调用
        /// </summary>
        public void RefreshAllChart()
        {
            LoadChart_DeptPie();
            LoadChart_LineBar();
            LoadChart_EntryLine();
            LoadChart_RegionBar();
        }
    }
}
