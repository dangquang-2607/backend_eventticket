using Dapper;
using Microsoft.Data.SqlClient;

namespace event_ticket.Data
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;
        public DatabaseHelper(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task ExecuteSqlFileAsync(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File SQL không tồn tại", filePath);

            var sql = await File.ReadAllTextAsync(filePath);

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Thực thi toàn bộ script SQL
            await connection.ExecuteAsync(sql);
        }
    }
}
