
using System;
using System.Configuration;
using System.Data.SqlClient;

namespace UchebnyeKursy
{
    public static class Database
    {
        private static readonly string connectionString =
            ConfigurationManager.ConnectionStrings["SchoolDB"].ConnectionString;

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }

        public static bool TestConnection(out string error)
        {
            try
            {
                using (SqlConnection connection = GetConnection())
                {
                    connection.Open();
                }

                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
