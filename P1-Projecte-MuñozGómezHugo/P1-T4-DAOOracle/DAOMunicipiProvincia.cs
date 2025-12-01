using P1_T4_IDAO;
using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Implementació Oracle per a l'accés a dades de Municipis i Províncies.
    /// FA SERVIR DbContext PER GESTIONAR LA CONNEXIÓ I TRANSACCIÓ.
    /// </summary>
    public class DAOMunicipiProvincia : IDAOMunicipiProvincia
    {
        private readonly OracleSQLContext _context;

        /// <summary>
        /// Constructor. Rep el DbContext del UnitOfWork.
        /// </summary>
        public DAOMunicipiProvincia(OracleSQLContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Obté tots els municipis amb la seva província assignada.
        /// </summary>
        public List<Municipi> getMunicipis()
        {
            var llista = new List<Municipi>();

            // Obtenim la connexió des del DbContext
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == System.Data.ConnectionState.Closed)
            {
                connexio.Open();
            }

            // Consulta SQL (sense canvis)
            string sql = @"SELECT m.mu_pr_codi, m.mu_num, m.mu_nom, 
                              p.pr_codi, p.pr_nom 
                       FROM Municipi m 
                       JOIN Provincia p ON m.mu_pr_codi = p.pr_codi
                       ORDER BY p.pr_nom, m.mu_nom";

            // Creem un DbCommand (genèric)
            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                // Assignem la transacció des del DbContext
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                // Executem amb un DbDataReader (genèric)
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var p = new Provincia
                        {
                            Codi = Convert.ToInt32(reader["pr_codi"]),
                            Nom = reader["pr_nom"].ToString()
                        };
                        var m = new Municipi
                        {
                            CodiProvincia = Convert.ToInt32(reader["mu_pr_codi"]),
                            CodiMunicipi = Convert.ToInt32(reader["mu_num"]),
                            Nom = reader["mu_nom"].ToString(),
                            Provincia = p
                        };
                        llista.Add(m);
                    }
                }
            }
            return llista;
        }

        /// <summary>
        /// Obté totes les províncies.
        /// </summary>
        public List<Provincia> getProvincies()
        {
            var llista = new List<Provincia>();

            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == System.Data.ConnectionState.Closed)
            {
                connexio.Open();
            }

            string sql = "SELECT pr_codi, pr_nom FROM Provincia ORDER BY pr_nom";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        llista.Add(new Provincia
                        {
                            Codi = Convert.ToInt32(reader["pr_codi"]),
                            Nom = reader["pr_nom"].ToString()
                        });
                    }
                }
            }
            return llista;
        }
    }
}