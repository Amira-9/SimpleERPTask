using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;
using System.Data.SqlClient;
namespace SimpleERPTask.Data
{
    public class DbHelper
    {
        private string connectionString;

        public DbHelper()
        {
            connectionString = ConfigurationManager
                .ConnectionStrings["ERPConnection"]
                .ConnectionString;
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}
