using Oracle.ManagedDataAccess.Client;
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
    public class DAOComponent : IDAOComponent
    {
        private readonly OracleSQLContext _context;

        public DAOComponent(OracleSQLContext context)
        {
            _context = context;
        }

        public void insertComponent(Component c)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed) connexio.Open();

                var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

                int nouId = 0;
                using (var cmdId = connexio.CreateCommand())
                {
                    cmdId.Transaction = transaccio;
                    cmdId.CommandText = "SELECT NVL(MAX(IT_CODI), 0) + 1 FROM Item";
                    nouId = Convert.ToInt32(cmdId.ExecuteScalar());
                }
                c.Codi = nouId;

                string sqlItem = "INSERT INTO Item (it_codi, it_nom, it_desc, it_stock, it_url_foto, it_tipus) VALUES (:id, :nom, :p_desc, :stock, :url, 'C')";

                using (var cmdItem = (OracleCommand)connexio.CreateCommand())
                {
                    cmdItem.Transaction = (OracleTransaction)transaccio;
                    cmdItem.CommandText = sqlItem;
                    cmdItem.BindByName = true;
                    cmdItem.Parameters.Add("id", OracleDbType.Int32).Value = c.Codi;
                    cmdItem.Parameters.Add("nom", OracleDbType.Varchar2).Value = c.Nom;
                    cmdItem.Parameters.Add("p_desc", OracleDbType.Varchar2).Value = c.Descripcio ?? " ";
                    cmdItem.Parameters.Add("stock", OracleDbType.Int32).Value = c.Stock;
                    cmdItem.Parameters.Add("url", OracleDbType.Varchar2).Value = c.UrlFoto ?? (object)DBNull.Value;

                    int filesItem = cmdItem.ExecuteNonQuery();

                    // COMPROVACIÓ DEPURACIÓ
                    if (filesItem == 0) throw new Exception("L'Insert a ITEM ha retornat 0 files insertades!");
                }

                // -------------------------------------------------------
                // PAS 3: INSERTAR A COMPONENTE
                // -------------------------------------------------------
                string sqlComp = "INSERT INTO Componente (cm_codi, cm_um_codi, cm_codi_fabricant, cm_preu_mig) VALUES (:id, :um_codi, :codi_fab, :preu)";

                using (var cmdComp = (OracleCommand)connexio.CreateCommand())
                {
                    cmdComp.Transaction = (OracleTransaction)transaccio;
                    cmdComp.CommandText = sqlComp;
                    cmdComp.BindByName = true;

                    int idUnitat = (int)c.UnitatMesura;
                    if (idUnitat == 0) idUnitat = 1; // Protecció FK

                    cmdComp.Parameters.Add("id", OracleDbType.Int32).Value = c.Codi;
                    cmdComp.Parameters.Add("um_codi", OracleDbType.Int32).Value = idUnitat;
                    cmdComp.Parameters.Add("codi_fab", OracleDbType.Int32).Value = c.CodiFabricant;
                    cmdComp.Parameters.Add("preu", OracleDbType.Decimal).Value = c.PreuMig;

                    int filesComp = cmdComp.ExecuteNonQuery();

                    // COMPROVACIÓ DEPURACIÓ
                    if (filesComp == 0) throw new Exception("L'Insert a COMPONENTE ha retornat 0 files insertades!");
                }
            }
            catch (Exception ex)
            {
                // Això farà que la finestra mostri l'error
                throw new Exception($"ERROR DAO EXPLICIT: {ex.Message}", ex);
            }
        }

        public void updateComponent(Component c)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed) connexio.Open();

                // UPDATE ITEM
                string sqlItem = @"UPDATE Item SET it_nom = :nom, it_desc = :p_desc, it_stock = :stock, 
                                 it_url_foto = :url 
                                 WHERE it_codi = :id AND it_tipus = 'C'";

                using (var cmdItem = connexio.CreateCommand())
                {
                    if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdItem, c.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Descripcio ?? " ", "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, c.UrlFoto ?? (object)DBNull.Value, "url", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Codi, "id", DbType.Int32);

                    cmdItem.ExecuteNonQuery();
                }

                // UPDATE COMPONENTE
                string sqlComp = @"UPDATE Componente SET cm_um_codi = :um_codi, cm_codi_fabricant = :codi_fab, 
                                 cm_preu_mig = :preu
                                 WHERE cm_codi = :id";

                using (var cmdComp = connexio.CreateCommand())
                {
                    if (cmdComp is OracleCommand oraCmd) oraCmd.BindByName = true;
                    cmdComp.CommandText = sqlComp;
                    cmdComp.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    int idUnitat = (int)c.UnitatMesura;
                    if (idUnitat == 0) idUnitat = 1;

                    Utils.CrearParametre(cmdComp, idUnitat, "um_codi", DbType.Int32);
                    Utils.CrearParametre(cmdComp, c.CodiFabricant, "codi_fab", DbType.Int32);
                    Utils.CrearParametre(cmdComp, c.PreuMig, "preu", DbType.Decimal);
                    Utils.CrearParametre(cmdComp, c.Codi, "id", DbType.Int32);

                    cmdComp.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error Update: " + ex.Message, ex);
            }
        }

        public void deleteComponent(int id)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed) connexio.Open();

                // 1. DELETE Componente
                string sqlComp = "DELETE FROM Componente WHERE cm_codi = :id";
                using (var cmdComp = connexio.CreateCommand())
                {
                    if (cmdComp is OracleCommand oraCmd) oraCmd.BindByName = true;
                    cmdComp.CommandText = sqlComp;
                    cmdComp.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdComp, id, "id", DbType.Int32);
                    cmdComp.ExecuteNonQuery();
                }

                // 2. DELETE Item
                string sqlItem = "DELETE FROM Item WHERE it_codi = :id";
                using (var cmdItem = connexio.CreateCommand())
                {
                    if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdItem, id, "id", DbType.Int32);
                    cmdItem.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error Delete: " + ex.Message, ex);
            }
        }

        public Component getComponent(int id)
        {
            Component c = null;
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            string sql = @"SELECT i.it_codi, i.it_nom, i.it_desc, i.it_stock, i.it_url_foto,
                              cm.cm_codi_fabricant, cm.cm_preu_mig,
                              cm.cm_um_codi
                       FROM Item i
                       JOIN Componente cm ON i.it_codi = cm.cm_codi
                       WHERE i.it_codi = :id AND i.it_tipus = 'C'";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        c = MapejarComponent(reader);
                    }
                }
            }
            return c;
        }

        public List<Component> getComponents()
        {
            var llista = new List<Component>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            string sql = @"SELECT i.it_codi, i.it_nom, i.it_desc, i.it_stock, i.it_url_foto,
                              cm.cm_codi_fabricant, cm.cm_preu_mig,
                              cm.cm_um_codi
                       FROM Item i
                       JOIN Componente cm ON i.it_codi = cm.cm_codi
                       WHERE i.it_tipus = 'C'
                       ORDER BY i.it_nom";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        llista.Add(MapejarComponent(reader));
                    }
                }
            }
            return llista;
        }

        private Component MapejarComponent(DbDataReader reader)
        {
            int umCodi = reader["cm_um_codi"] == DBNull.Value ? 0 : Convert.ToInt32(reader["cm_um_codi"]);
            int codiFab = reader["cm_codi_fabricant"] == DBNull.Value ? 0 : Convert.ToInt32(reader["cm_codi_fabricant"]);
            decimal preu = reader["cm_preu_mig"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["cm_preu_mig"]);

            var c = new Component
            {
                Codi = Convert.ToInt32(reader["it_codi"]),
                Nom = reader["it_nom"] == DBNull.Value ? "" : reader["it_nom"].ToString(),
                Descripcio = reader["it_desc"] == DBNull.Value ? "" : reader["it_desc"].ToString(),
                Stock = reader["it_stock"] == DBNull.Value ? 0 : Convert.ToInt32(reader["it_stock"]),
                UrlFoto = reader["it_url_foto"] == DBNull.Value ? null : reader["it_url_foto"].ToString(),
                CodiFabricant = codiFab,
                PreuMig = preu,
                UnitatMesura = (UnitatMesura)umCodi
            };
            return c;
        }


    }
}