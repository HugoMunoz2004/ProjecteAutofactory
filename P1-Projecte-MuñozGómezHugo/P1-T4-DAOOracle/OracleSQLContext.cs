using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Context d'Entity Framework que gestiona la connexió a la BBDD Oracle.
    /// </summary>
    public class OracleSQLContext : DbContext
    {
        private static string _connectionString = "DATA SOURCE=10.2.41.246:1521/XEPDB1;USER ID=PROJECTE;PASSWORD=projecte;";

        protected override void OnConfiguring(DbContextOptionsBuilder optionBuilder)
        {
            // Li diem a EF Core que faci servir Oracle amb aquesta cadena
            optionBuilder.UseOracle(_connectionString);
        }
    }
}
