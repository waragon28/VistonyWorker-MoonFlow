using Microsoft.Data.SqlClient;

namespace MoonflowHangfire.Data
{
    public class DbConnectionProvider
    {
        // Cadena de conexión fija (sin appsettings)
        private const string ClientesConnectionString =
            "Server=SERVER25;Database=SAP_VISTONY_STG_PE;User Id=mflow;Password=W3bv1st0;TrustServerCertificate=True;";

        public SqlConnection GetClientesConnection()
        {
            return new SqlConnection(ClientesConnectionString);
        }
    }
}
