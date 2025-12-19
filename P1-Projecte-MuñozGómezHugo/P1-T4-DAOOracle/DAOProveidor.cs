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
    /// Implementació Oracle per a l'accés a dades de Proveïdors.
    /// Utilitza DbContext per gestionar la connexió però executa SQL natiu.
    /// </summary>
    public class DAOProveidor : IDAOProveedor
    {
        private readonly OracleSQLContext _context;

        public DAOProveidor(OracleSQLContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Obté un proveïdor específic pel seu codi fent JOINs amb Municipi i Província.
        /// </summary>
        public Proveidor getProveidor(int id)
        {
            Proveidor p = null;

            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            string sql = @"SELECT pv.pv_codi, pv.pv_CIF, pv.pv_rao_social, pv.pv_lin_adre_fac, 
                              pv.pv_persona_contacte, pv.pv_telef_contacte,
                              m.mu_pr_codi, m.mu_num, m.mu_nom,
                              pr.pr_codi, pr.pr_nom
                        FROM Proveidor pv
                        JOIN Municipi m ON pv.pv_mu_pr_codi = m.mu_pr_codi AND pv.pv_mu_num = m.mu_num
                        JOIN Provincia pr ON m.mu_pr_codi = pr.pr_codi
                        WHERE pv.pv_codi = :id";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                Utils.CrearParametre(cmd, id, "id", DbType.Int32);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // Deleguem la creació de l'objecte a un mètode auxiliar
                        p = MapejarProveidor(reader);
                    }
                }
            }
            return p;
        }

        /// <summary>
        /// Obté la llista completa de proveïdors ordenada per Raó Social.
        /// </summary>
        public List<Proveidor> getProveidors()
        {
            var llista = new List<Proveidor>();

            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            string sql = @"SELECT pv.pv_codi, pv.pv_CIF, pv.pv_rao_social, pv.pv_lin_adre_fac, 
                              pv.pv_persona_contacte, pv.pv_telef_contacte,
                              m.mu_pr_codi, m.mu_num, m.mu_nom,
                              pr.pr_codi, pr.pr_nom
                        FROM Proveidor pv
                        JOIN Municipi m ON pv.pv_mu_pr_codi = m.mu_pr_codi AND pv.pv_mu_num = m.mu_num
                        JOIN Provincia pr ON m.mu_pr_codi = pr.pr_codi
                        ORDER BY pv.pv_rao_social";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        llista.Add(MapejarProveidor(reader));
                    }
                }
            }
            return llista;
        }

        /// <summary>
        /// Mètode privat auxiliar (Helper) per convertir una fila del DataReader a un objecte Proveidor.
        /// Construeix també els objectes niats Provincia i Municipi.
        /// </summary>
        private Proveidor MapejarProveidor(DbDataReader reader)
        {
            var prov = new Provincia
            {
                Codi = Convert.ToInt32(reader["pr_codi"]),
                Nom = reader["pr_nom"].ToString()
            };

            var mun = new Municipi
            {
                CodiProvincia = Convert.ToInt32(reader["mu_pr_codi"]),
                CodiMunicipi = Convert.ToInt32(reader["mu_num"]),
                Nom = reader["mu_nom"].ToString(),
                Provincia = prov // Relació
            };

            var p = new Proveidor
            {
                Codi = Convert.ToInt32(reader["pv_codi"]),
                Cif = reader["pv_CIF"] == DBNull.Value ? "" : reader["pv_CIF"].ToString(),
                RaoSocial = reader["pv_rao_social"] == DBNull.Value ? "Sense Nom" : reader["pv_rao_social"].ToString(),
                LineaAdrecaFacturacio = reader["pv_lin_adre_fac"] == DBNull.Value ? "" : reader["pv_lin_adre_fac"].ToString(),
                PersonaContacte = reader["pv_persona_contacte"] == DBNull.Value ? "" : reader["pv_persona_contacte"].ToString(),
                TelefonContacte = reader["pv_telef_contacte"] == DBNull.Value ? "" : reader["pv_telef_contacte"].ToString(),
                Municipi = mun // Relació
            };

            return p;
        }
    }
}