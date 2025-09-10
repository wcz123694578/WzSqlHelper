using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WzSqlHelper
{
    public interface IWzSqlHelper
    {
        #region 同步方法
        int Execute(string sql, object parameters = null, IDbTransaction transaction = null);
        T ExecuteScalar<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        IEnumerable<T> Query<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        T QueryFirst<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        T QueryFirstOrDefault<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        DataTable QueryTable(string sql, object parameters = null, IDbTransaction transaction = null);
        #endregion

        #region 异步方法
        Task<int> ExecuteAsync(string sql, object parameters = null, IDbTransaction transaction = null);
        Task<T> ExecuteScalarAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        Task<IEnumerable<T>> QueryAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        Task<T> QueryFirstAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        Task<T> QueryFirstOrDefaultAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null);
        #endregion

        #region 事务支持
        IDbTransaction BeginTransaction();
        void Commit();
        void Rollback();
        bool IsInTransaction { get; }
        #endregion

        #region 批量操作
        int ExecuteMultiple(string sql, IEnumerable<object> parametersList, IDbTransaction transaction = null);
        Task<int> ExecuteMultipleAsync(string sql, IEnumerable<object> parametersList, IDbTransaction transaction = null);
        #endregion

        #region 连接状态
        void Open();
        void Close();
        bool IsConnected { get; }
        #endregion

        void UpdateConnectionString(string connectionString);
    }
}
