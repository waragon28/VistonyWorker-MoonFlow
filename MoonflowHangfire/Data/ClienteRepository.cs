using Microsoft.Data.SqlClient;
using System.Data;
using MoonflowHangfire.Models;

namespace MoonflowHangfire.Data
{
    public class ClienteRepository
    {
        private readonly string _connectionString = string.Empty;
        private readonly DbConnectionProvider _connectionProvider;


        //public ClienteRepository(IConfiguration configuration)
        //{
        //    _connectionString = configuration.GetConnectionString("ClientesConnection");
        //}

        public ClienteRepository(DbConnectionProvider connectionProvider)
        {
            _connectionProvider = connectionProvider;
        }

        public List<ClienteModel> ObtenerClientes()
        {
            var clientes = new List<ClienteModel>();

            //using var connection = new SqlConnection(_connectionString);
            using var connection = _connectionProvider.GetClientesConnection();

            using var command = new SqlCommand("MFLOW_CLIENTES", connection);
            command.CommandType = CommandType.StoredProcedure;

            connection.Open();
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                clientes.Add(new ClienteModel
                {
                    documentTypeId = Convert.ToInt32(reader["documentTypeId"]),
                    documentNumber = reader["documentNumber"].ToString(),
                    name = reader["name"].ToString(),
                    cellphone1 = string.IsNullOrWhiteSpace(reader["cellphone1"].ToString()) ? null : reader["cellphone1"].ToString(),
                    cellphone2 = string.IsNullOrWhiteSpace(reader["cellphone2"].ToString()) ? null : reader["cellphone2"].ToString(),
                    cellphone3 = string.IsNullOrWhiteSpace(reader["cellphone3"].ToString()) ? null : reader["cellphone3"].ToString(),
                    
                    deleted = reader["deleted"].ToString(),
                    adviserUserCode = string.IsNullOrWhiteSpace(reader["adviserUserCode"].ToString()) ? null : reader["adviserUserCode"].ToString(),

                });
            }

            return clientes;
        }
    }
}
