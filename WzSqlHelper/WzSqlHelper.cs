using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace WzSqlHelper
{
    /// <summary>
    /// 数据库配置
    /// </summary>
    public class DatabaseConfig
    {
        public string ConnectionString { get; set; }
        public int CommandTimeout { get; set; } = 30;
    }

    public class WzSqlHelper : IWzSqlHelper
    {
        private string _connectionString;
        private readonly int _commandTimeout;
        private SqlConnection _connection;
        private SqlTransaction _transaction;

        public WzSqlHelper(DatabaseConfig config)
        {
            _connectionString = config?.ConnectionString ?? throw new ArgumentNullException(nameof(config));
            _commandTimeout = config.CommandTimeout;
        }

        public WzSqlHelper(string connectionString, int commandTimeout = 30)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _commandTimeout = commandTimeout;
        }

        #region 连接管理
        public bool IsConnected => _connection?.State == ConnectionState.Open;

        public void Open()
        {
            if (_connection == null)
            {
                _connection = new SqlConnection(_connectionString);
            }

            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }
        }

        public void Close()
        {
            if (_connection?.State == ConnectionState.Open)
            {
                _connection.Close();
            }
        }
        #endregion

        #region 同步方法
        public int Execute(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            Open();
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                return command.ExecuteNonQuery();
            }
        }

        public T ExecuteScalar<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                Open();
                var result = command.ExecuteScalar();
                return result == DBNull.Value ? default : (T)Convert.ChangeType(result, typeof(T));
            }
        }

        public IEnumerable<T> Query<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                Open();
                using (var reader = command.ExecuteReader())
                {

                    var results = new List<T>();
                    while (reader.Read())
                    {
                        results.Add(MapToObject<T>(reader));
                    }
                    return results;
                }
            }
        }

        public T QueryFirst<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                Open();
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapToObject<T>(reader);
                    }

                    throw new InvalidOperationException("序列不包含任何元素");
                }
            }
        }

        public T QueryFirstOrDefault<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                Open();
                using (var reader = command.ExecuteReader())
                {
                    return reader.Read() ? MapToObject<T>(reader) : default;
                }

            }
        }

        public DataTable QueryTable(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                using (var adapter = new SqlDataAdapter(command))
                {
                    Open();

                    var dataTable = new DataTable();
                    adapter.Fill(dataTable);
                    return dataTable;
                }
            }
        }
        #endregion
        // 将所有 "using var ..." 替换为传统的 using 块

        #region 异步方法
        public async Task<int> ExecuteAsync(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            await OpenAsync();
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                return await command.ExecuteNonQueryAsync();
            }
        }

        public async Task<T> ExecuteScalarAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            await OpenAsync();
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                var result = await command.ExecuteScalarAsync();
                return result == DBNull.Value ? default : (T)Convert.ChangeType(result, typeof(T));
            }
        }

        public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            await OpenAsync();
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                using (var reader = await command.ExecuteReaderAsync())
                {
                    var results = new List<T>();
                    while (await reader.ReadAsync())
                    {
                        results.Add(MapToObject<T>(reader));
                    }
                    return results;
                }
            }
        }

        public async Task<T> QueryFirstAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            await OpenAsync();
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return MapToObject<T>(reader);
                    }

                    throw new InvalidOperationException("序列不包含任何元素");
                }
            }
        }

        public async Task<T> QueryFirstOrDefaultAsync<T>(string sql, object parameters = null, IDbTransaction transaction = null)
        {
            await OpenAsync();
            using (var command = CreateCommand(sql, parameters, transaction))
            {
                using (var reader = await command.ExecuteReaderAsync())
                {
                    return await reader.ReadAsync() ? MapToObject<T>(reader) : default;
                }
            }
        }

        private async Task OpenAsync()
        {
            if (_connection == null)
            {
                _connection = new SqlConnection(_connectionString);
            }

            if (_connection.State != ConnectionState.Open)
            {
                await _connection.OpenAsync();
            }
        }
        #endregion

        #region 事务支持
        public bool IsInTransaction => _transaction != null;

        public IDbTransaction BeginTransaction()
        {
            Open();
            _transaction = _connection.BeginTransaction();
            return _transaction;
        }

        public void Commit()
        {
            _transaction?.Commit();
            _transaction?.Dispose();
            _transaction = null;
        }

        public void Rollback()
        {
            _transaction?.Rollback();
            _transaction?.Dispose();
            _transaction = null;
        }
        public int ExecuteMultiple(string sql, IEnumerable<object> parametersList, IDbTransaction transaction = null)
        {
            Open();
            int totalAffected = 0;

            foreach (var parameters in parametersList)
            {
                using (var command = CreateCommand(sql, parameters, transaction))
                {
                    totalAffected += command.ExecuteNonQuery();
                }
            }

            return totalAffected;
        }

        public async Task<int> ExecuteMultipleAsync(string sql, IEnumerable<object> parametersList, IDbTransaction transaction = null)
        {
            await OpenAsync();
            int totalAffected = 0;

            foreach (var parameters in parametersList)
            {
                using (var command = CreateCommand(sql, parameters, transaction))
                {
                    totalAffected += await command.ExecuteNonQueryAsync();
                }
            }

            return totalAffected;
        }
        #endregion

        #region 辅助方法
        private SqlCommand CreateCommand(string sql, object parameters, IDbTransaction transaction)
        {
            var command = _connection.CreateCommand();
            command.CommandText = sql;
            command.CommandTimeout = _commandTimeout;
            command.Transaction = transaction as SqlTransaction;

            if (parameters != null)
            {
                AddParameters(command, parameters);
            }

            return command;
        }

        private void AddParameters(SqlCommand command, object parameters)
        {
            if (parameters is IDictionary<string, object> dictionary)
            {
                foreach (var kvp in dictionary)
                {
                    command.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value ?? DBNull.Value);
                }
            }
            else
            {
                var properties = parameters.GetType().GetProperties();
                foreach (var prop in properties)
                {
                    command.Parameters.AddWithValue($"@{prop.Name}", prop.GetValue(parameters) ?? DBNull.Value);
                }
            }
        }

        private T MapToObject<T>(SqlDataReader reader)
        {
            if (typeof(T) == typeof(object) || typeof(T).IsPrimitive || typeof(T) == typeof(string))
            {
                return (T)Convert.ChangeType(reader[0], typeof(T));
            }

            var instance = Activator.CreateInstance<T>();
            var properties = typeof(T).GetProperties();

            for (int i = 0; i < reader.FieldCount; i++)
            {
                var columnName = reader.GetName(i);
                var property = Array.Find(properties, p =>
                    p.Name.Equals(columnName, StringComparison.OrdinalIgnoreCase));

                if (property != null && property.CanWrite && !reader.IsDBNull(i))
                {
                    var value = reader.GetValue(i);
                    property.SetValue(instance, value is DBNull ? null : value);
                }
            }

            return instance;
        }
        #endregion

        #region IDisposable
        private bool _disposed = false;

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _transaction?.Dispose();
                    _connection?.Dispose();
                }
                _disposed = true;
            }
        }
        #endregion



        // 添加连接字符串更新方法
        public void UpdateConnectionString(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("连接字符串不能为空", nameof(connectionString));

            // 关闭现有连接
            Close();
            _connection?.Dispose();
            _connection = null;

            // 更新连接字符串
            _connectionString = connectionString;
        }
    }
}
