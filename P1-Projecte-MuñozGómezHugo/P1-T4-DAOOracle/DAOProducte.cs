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
    public class DAOProducte : IDAOProducte
    {
        private readonly OracleSQLContext _context;

        public DAOProducte(OracleSQLContext context)
        {
            _context = context;
        }

        public void insertProducte(Producte p)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // 1. Inserir a la taula base 'Item'
                string sqlItem = @"INSERT INTO Item (it_codi, it_nom, it_desc, it_stock, it_url_foto, it_tipus) 
                               VALUES (:id, :nom, :p_desc, :stock, :url, 'P')";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdItem, p.Codi, "id", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Descripcio, "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.UrlFoto, "url", DbType.String);

                    cmdItem.ExecuteNonQuery();
                }

                // 2. Inserir a la taula filla 'Producte'
                string sqlProd = "INSERT INTO Producte (pr_codi) VALUES (:id)";
                using (var cmdProd = connexio.CreateCommand())
                {
                    cmdProd.CommandText = sqlProd;
                    cmdProd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdProd, p.Codi, "id", DbType.Int32);
                    cmdProd.ExecuteNonQuery();
                }

                // 3. Inserir el BOM (Bill of Materials) a 'Prod_Item'
                string sqlBOM = @"INSERT INTO Prod_Item (pi_pr_codi, pi_it_codi, quantitat) 
                              VALUES (:pr_codi, :it_codi, :quant)";

                foreach (var entry in p.ComposicioBOM)
                {
                    using (var cmdBOM = connexio.CreateCommand())
                    {
                        cmdBOM.CommandText = sqlBOM;
                        cmdBOM.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                        Utils.CrearParametre(cmdBOM, p.Codi, "pr_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Key.Codi, "it_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Value, "quant", DbType.Int32);

                        cmdBOM.ExecuteNonQuery();
                    }
                }
            }
            catch (OracleException ex)
            {
                throw new Exception("Error BBDD a insertProducte: " + ex.Message, ex);
            }
        }

        public void updateProducte(Producte p)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // 1. Actualitzar 'Item' (dades base)
                string sqlItem = @"UPDATE Item SET it_nom = :nom, it_desc = :p_desc, it_stock = :stock, 
                                 it_url_foto = :url 
                               WHERE it_codi = :id AND it_tipus = 'P'";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdItem, p.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Descripcio, "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.UrlFoto, "url", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Codi, "id", DbType.Int32);

                    cmdItem.ExecuteNonQuery();
                }

                // 2. Actualitzar BOM (Mètode 'Delete-All then Insert-All')
                string sqlDeleteBOM = "DELETE FROM Prod_Item WHERE pi_pr_codi = :id";
                using (var cmdDelBOM = connexio.CreateCommand())
                {
                    cmdDelBOM.CommandText = sqlDeleteBOM;
                    cmdDelBOM.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdDelBOM, p.Codi, "id", DbType.Int32);
                    cmdDelBOM.ExecuteNonQuery();
                }

                // 3. Re-inserir el BOM actualitzat
                string sqlInsertBOM = @"INSERT INTO Prod_Item (pi_pr_codi, pi_it_codi, quantitat) 
                                    VALUES (:pr_codi, :it_codi, :quant)";
                foreach (var entry in p.ComposicioBOM)
                {
                    using (var cmdBOM = connexio.CreateCommand())
                    {
                        cmdBOM.CommandText = sqlInsertBOM;
                        cmdBOM.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                        Utils.CrearParametre(cmdBOM, p.Codi, "pr_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Key.Codi, "it_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Value, "quant", DbType.Int32);

                        cmdBOM.ExecuteNonQuery();
                    }
                }
            }
            catch (OracleException ex)
            {
                throw new Exception("Error BBDD a updateProducte: " + ex.Message, ex);
            }
        }

        public void deleteProducte(int id)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // 1. Comprovar referències
                string sqlCheckBOM = "SELECT COUNT(*) FROM Prod_Item WHERE pi_it_codi = :id";
                using (var cmdCheck = connexio.CreateCommand())
                {
                    cmdCheck.CommandText = sqlCheckBOM;
                    cmdCheck.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdCheck, id, "id", DbType.Int32);
                    if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                    {
                        throw new InvalidOperationException("No es pot eliminar el producte. Està referenciat en un altre BOM (Prod_Item).");
                    }
                }

                // 2. Eliminar el seu propi BOM
                string sqlBOM = "DELETE FROM Prod_Item WHERE pi_pr_codi = :id";
                using (var cmdBOM = connexio.CreateCommand())
                {
                    cmdBOM.CommandText = sqlBOM;
                    cmdBOM.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdBOM, id, "id", DbType.Int32);
                    cmdBOM.ExecuteNonQuery();
                }

                // 3. Eliminar de 'Producte' (taula filla)
                string sqlProd = "DELETE FROM Producte WHERE pr_codi = :id";
                using (var cmdProd = connexio.CreateCommand())
                {
                    cmdProd.CommandText = sqlProd;
                    cmdProd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdProd, id, "id", DbType.Int32);
                    cmdProd.ExecuteNonQuery();
                }

                // 4. Eliminar de 'Item' (taula pare)
                string sqlItem = "DELETE FROM Item WHERE it_codi = :id";
                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdItem, id, "id", DbType.Int32);
                    cmdItem.ExecuteNonQuery();
                }
            }
            catch (OracleException ex)
            {
                throw new Exception("Error BBDD a deleteProducte: " + ex.Message, ex);
            }
        }

        public Producte getProducte(int id)
        {
            Producte p = null;
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            // 1. Obtenir dades base del producte
            string sql = @"SELECT it_codi, it_nom, it_desc, it_stock, it_url_foto 
                       FROM Item i
                       JOIN Producte p ON i.it_codi = p.pr_codi
                       WHERE i.it_codi = :id AND i.it_tipus = 'P'";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        p = MapejarProducte(reader);
                    }
                }
            }

            // 2. Si el producte existeix, carregar el seu BOM
            if (p != null)
            {
                string sqlBOM = @"SELECT pi.quantitat, 
                                     i.it_codi, i.it_nom, i.it_tipus
                              FROM Prod_Item pi
                              JOIN Item i ON pi.pi_it_codi = i.it_codi
                              WHERE pi.pi_pr_codi = :id";

                using (var cmdBOM = connexio.CreateCommand())
                {
                    cmdBOM.CommandText = sqlBOM;
                    cmdBOM.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdBOM, id, "id", DbType.Int32);

                    using (var readerBOM = cmdBOM.ExecuteReader())
                    {
                        while (readerBOM.Read())
                        {
                            Item itemBOM = null;
                            int itemCodi = Convert.ToInt32(readerBOM["it_codi"]);
                            string itemNom = readerBOM["it_nom"].ToString();
                            string itemTipus = readerBOM["it_tipus"].ToString();
                            int quantitat = Convert.ToInt32(readerBOM["quantitat"]);

                            if (itemTipus == "C")
                            {
                                itemBOM = new Component { Codi = itemCodi, Nom = itemNom };
                            }
                            else if (itemTipus == "P")
                            {
                                itemBOM = new Producte { Codi = itemCodi, Nom = itemNom };
                            }

                            if (itemBOM != null)
                            {
                                p.ComposicioBOM.Add(itemBOM, quantitat);
                            }
                        }
                    }
                }
            }
            return p;
        }

        public List<Producte> getProductes()
        {
            var llista = new List<Producte>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            string sql = @"SELECT it_codi, it_nom, it_desc, it_stock, it_url_foto 
                       FROM Item i
                       JOIN Producte p ON i.it_codi = p.pr_codi
                       WHERE i.it_tipus = 'P'
                       ORDER BY i.it_nom";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        llista.Add(MapejarProducte(reader));
                    }
                }
            }
            return llista;
        }

        private Producte MapejarProducte(DbDataReader reader) // Canviat a DbDataReader
        {
            return new Producte
            {
                Codi = reader["it_codi"] == DBNull.Value ? 0 : Convert.ToInt32(reader["it_codi"]),
                Nom = reader["it_nom"] == DBNull.Value ? "" : reader["it_nom"].ToString(),
                Descripcio = reader["it_desc"] == DBNull.Value ? "" : reader["it_desc"].ToString(),
                Stock = reader["it_stock"] == DBNull.Value ? 0 : Convert.ToInt32(reader["it_stock"]),
                UrlFoto = reader["it_url_foto"] == DBNull.Value ? null : reader["it_url_foto"].ToString()
            };
        }
    }
}