using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Context d'Entity Framework que actua com a pont amb la BBDD Oracle.
    /// S'encarrega de llegir la configuració i establir la cadena de connexió.
    /// </summary>
    public class OracleSQLContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionBuilder)
        {
            // Només configurem si no s'ha fet prèviament
            if (!optionBuilder.IsConfigured)
            {
                // 1. Construïm el lector de configuració apuntant a la carpeta de l'executable
                var builder = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

                IConfigurationRoot config = builder.Build();

                // 2. Llegim la cadena de connexió del fitxer JSON
                string connectionString = config.GetConnectionString("OracleConnection");

                // 3. Connectem utilitzant el driver d'Oracle
                optionBuilder.UseOracle(connectionString);
            }
        }
    }
}