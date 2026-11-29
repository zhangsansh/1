using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using _1.Helper;

namespace _1.SqlHepler
{
    internal class SqlSugarHelper
    {
        private static readonly SqlSugarScope _db;

        /// <summary>数据库连接串：优先读 App.config 的 SqliteConnection，缺省时使用程序目录下的 1.db</summary>
        public static string ConnectionString { get; } = BuildConnectionString();

        static SqlSugarHelper()
        {
            var config = new ConnectionConfig
            {
                // 改成 SqliteCore
                DbType = DbType.Sqlite,
                ConnectionString = ConnectionString,
                IsAutoCloseConnection = true,
                InitKeyType = InitKeyType.Attribute,

            };

            _db = new SqlSugarScope(config);
        }

        private static string BuildConnectionString()
        {
            var cfg = AppConfigHelper.Get("SqliteConnection", string.Empty);
            if (!string.IsNullOrWhiteSpace(cfg)) return cfg.Trim();

            return "Data Source=" + Path.Combine(AppContext.BaseDirectory, "1.db");
        }

        /// <summary>数据库文件物理路径（从连接串解析，仅用于界面展示）</summary>
        public static string DatabasePath
        {
            get
            {
                var cs = ConnectionString;
                var index = cs.IndexOf("Data Source=", StringComparison.OrdinalIgnoreCase);
                if (index < 0) return cs;

                var path = cs.Substring(index + "Data Source=".Length).Trim();
                var end = path.IndexOf(';');
                if (end >= 0) path = path.Substring(0, end).Trim();
                return path;
            }
        }

        /// <summary>
        /// 测试数据库连通性，返回可直接显示的结论文本（供帮助页面 / 启动自检使用）。
        /// 除“能否连上”外还会检查 employee 表是否存在：连接串指向错路径时 SQLite 会自动建一个空库，
        /// 只看 sqlite_version() 会把空库误判为正常，这里单独给出“未初始化”的结论。
        /// </summary>
        public static bool TestConnection(out string message)
        {
            try
            {
                var path = DatabasePath;
                if (!string.IsNullOrEmpty(path) && !File.Exists(path))
                {
                    message = "数据库文件不存在：" + path;
                    return false;
                }

                var version = _db.Ado.GetString("select sqlite_version()");

                var hasEmployeeTable = _db.Ado.GetInt(
                    "select count(1) from sqlite_master where type = 'table' and name = 'employee'");
                if (hasEmployeeTable == 0)
                {
                    message = string.Format("连接成功（SQLite {0}），但库中没有 employee 表，数据库可能未初始化：{1}",
                        version, path);
                    return false;
                }

                var count = _db.Ado.GetInt("select count(1) from employee");
                message = string.Format("连接正常（SQLite {0}，employee 表 {1} 条记录，文件 {2}）",
                    version, count, path);
                return true;
            }
            catch (Exception ex)
            {
                message = "连接异常：" + ex.Message;
                LogHelper2.Error("数据库连通性检测失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 获取数据库实例
        /// </summary>
        public static SqlSugarScope Db => _db;

        #region 同步
        /// <summary>
        /// 新增单条
        /// </summary>
        public static bool Insert<T>(T entity) where T : class, new()
        {
            return _db.Insertable(entity).ExecuteCommand() > 0;
        }

        /// <summary>
        /// 批量新增
        /// </summary>
        public static bool InsertList<T>(List<T> list) where T : class, new()
        {
            return _db.Insertable(list).ExecuteCommand() > 0;
        }

        /// <summary>
        /// 根据主键更新
        /// </summary>
        public static bool Update<T>(T entity) where T : class, new()
        {
            return _db.Updateable(entity).ExecuteCommand() > 0;
        }

        /// <summary>
        /// 根据主键删除
        /// </summary>
        public static bool Delete<T>(object id) where T : class, new()
        {
            return _db.Deleteable<T>(id).ExecuteCommand() > 0;
        }

        /// <summary>
        /// 根据主键查询单条
        /// </summary>
        public static T GetById<T>(object id) where T : class, new()
        {
            return _db.Queryable<T>().InSingle(id);
        }

        /// <summary>
        /// 查询全部
        /// </summary>
        public static List<T> GetAll<T>() where T : class, new()
        {
            return _db.Queryable<T>().ToList();
        }

        /// <summary>
        /// 自定义条件查询
        /// </summary>
        public static async Task<List<T>> GetListAsync<T>(Expression<Func<T, bool>> whereExp) where T : class, new()
        {
            return await _db.Queryable<T>().Where(whereExp).ToListAsync();
        }

        /// <summary>
        /// 执行原生 SQL（查询）
        /// </summary>
        public static List<T> SqlQuery<T>(string sql, params SugarParameter[] pars)
        {
            return _db.Ado.SqlQuery<T>(sql, pars);
        }

        /// <summary>
        /// 执行原生增删改 SQL
        /// </summary>
        public static int ExecuteSql(string sql, params SugarParameter[] pars)
        {
            return _db.Ado.ExecuteCommand(sql, pars);
        }
        #endregion

        #region 异步
        public static async Task<bool> InsertAsync<T>(T entity) where T : class, new()
        {
            return await _db.Insertable(entity).ExecuteCommandAsync() > 0;
        }

        public static async Task<bool> InsertListAsync<T>(List<T> list) where T : class, new()
        {
            return await _db.Insertable(list).ExecuteCommandAsync() > 0;
        }

        public static async Task<bool> UpdateAsync<T>(T entity) where T : class, new()
        {
            return await _db.Updateable(entity).ExecuteCommandAsync() > 0;
        }

        public static async Task<bool> DeleteAsync<T>(object id) where T : class, new()
        {
            return await _db.Deleteable<T>(id).ExecuteCommandAsync() > 0;
        }

        public static async Task<T> GetByIdAsync<T>(object id) where T : class, new()
        {
            return await _db.Queryable<T>().InSingleAsync(id);
        }

        public static async Task<List<T>> GetAllAsync<T>() where T : class, new()
        {
            return await _db.Queryable<T>().ToListAsync();
        }

        public static async Task<List<T>> SqlQueryAsync<T>(string sql, params SugarParameter[] pars)
        {
            return await _db.Ado.SqlQueryAsync<T>(sql, pars);
        }

        public static async Task<int> ExecuteSqlAsync(string sql, params SugarParameter[] pars)
        {
            return await _db.Ado.ExecuteCommandAsync(sql, pars);
        }
        #endregion

        #region 事务
        public static void BeginTran(Action action)
        {
            try
            {
                _db.Ado.BeginTran();
                action.Invoke();
                _db.Ado.CommitTran();
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }

        public static async Task BeginTranAsync(Func<Task> action)
        {
            try
            {
                _db.Ado.BeginTran();
                await action.Invoke();
                _db.Ado.CommitTran();
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        #endregion
    }
}
