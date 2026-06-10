using Microsoft.Data.SqlClient;
using System.Data;
using MoonflowHangfire.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MoonflowHangfire.Data
{
    public class OrdenPagoRepository
    {
        private readonly DbConnectionProvider _connectionProvider;

        public OrdenPagoRepository(DbConnectionProvider connectionProvider)
        {
            _connectionProvider = connectionProvider;
        }

        public List<OrdenPagoModel> ObtenerPagos()
        {
            var pagos = new List<OrdenPagoModel>();

            using var connection = _connectionProvider.GetClientesConnection();
            using var command = new SqlCommand("MFLOW_ORDENPAGO", connection); // asegúrate que este SP existe
            command.CommandType = CommandType.StoredProcedure;

            connection.Open();
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                pagos.Add(new OrdenPagoModel
                {
                    documentNumber = reader["documentNumber"].ToString(),
                    documentTypeId = Convert.ToInt32(reader["documentTypeId"]),
                    paymentCode = reader["paymentCode"].ToString(),
                    amount = Convert.ToDecimal(reader["amount"]),
                    balance = Convert.ToDecimal(reader["balance"]),
                    dueDate = Convert.ToDateTime(reader["dueDate"]),
                    quota = Convert.ToInt32(reader["quota"]),
                    currency = reader["currency"].ToString(),
                    issuedDate = Convert.ToDateTime(reader["issuedDate"]),
                    deleted = reader["deleted"].ToString(),
                    description = reader["description"].ToString(),
                    externalOrderId = reader["externalOrderId"].ToString()
                });
            }

            return pagos;
        }
    }
}
