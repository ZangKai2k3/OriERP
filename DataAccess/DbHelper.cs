using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace OriERP.DataAccess
{
    internal sealed class DbHelper
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["OriERP"].ConnectionString;

        public static SqlParameter TaoThamSo(string name, SqlDbType type, object value, int size = 0)
        {
            var p = new SqlParameter(name, type) { Value = value ?? DBNull.Value };
            if (size != 0) p.Size = size;
            if (type == SqlDbType.Decimal)
            {
                p.Precision = 18;
                p.Scale = 0;
            }
            return p;
        }

        public DataTable DocDuLieu(string text, params SqlParameter[] parameters)
        {
            using (var connection = MoKetNoi())
                return DocDuLieu(connection, null, CommandType.Text, text, parameters);
        }

        public DataTable GoiThuTuc(string name, params SqlParameter[] parameters)
        {
            using (var connection = MoKetNoi())
                return DocDuLieu(connection, null, CommandType.StoredProcedure, name, parameters);
        }

        public T ThucHienGiaoDich<T>(Func<SqlConnection, SqlTransaction, T> operation)
        {
            using (var connection = MoKetNoi())
            using (var transaction = connection.BeginTransaction())
            {
                var result = operation(connection, transaction);
                transaction.Commit();
                return result;
            }
        }

        public static DataTable GoiThuTuc(SqlConnection connection, SqlTransaction transaction, string name,
            params SqlParameter[] parameters)
        {
            return DocDuLieu(connection, transaction, CommandType.StoredProcedure, name, parameters);
        }

        private SqlConnection MoKetNoi()
        {
            var connection = new SqlConnection(connectionString);
            try
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON; SET CONCAT_NULL_YIELDS_NULL ON; SET ARITHABORT ON; SET NUMERIC_ROUNDABORT OFF;";
                    command.ExecuteNonQuery();
                }
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private static DataTable DocDuLieu(SqlConnection connection, SqlTransaction transaction, CommandType type,
            string text, SqlParameter[] parameters)
        {
            var table = new DataTable();
            using (var command = new SqlCommand(text, connection, transaction))
            {
                command.CommandType = type;
                command.Parameters.AddRange(parameters);
                using (var reader = command.ExecuteReader())
                {
                    if (reader.FieldCount > 0) table.Load(reader);
                    while (!reader.IsClosed && reader.NextResult()) { }
                }
            }
            return table;
        }
    }
}
