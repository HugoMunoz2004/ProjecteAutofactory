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

                var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

                // ---------------------------------------------------------
                // 1. CALCUL NOU ID (Això és el que faltava)
                // ---------------------------------------------------------
                int nouId = 0;
                using (var cmdId = connexio.CreateCommand())
                {
                    cmdId.Transaction = transaccio;
                    // Busquem el màxim actual i li sumem 1. Si no n'hi ha, comencem per 1.
                    cmdId.CommandText = "SELECT NVL(MAX(IT_CODI), 0) + 1 FROM Item";
                    nouId = Convert.ToInt32(cmdId.ExecuteScalar());
                }

                // Assignem l'ID calculat a l'objecte abans de guardar
                p.Codi = nouId;
                // ---------------------------------------------------------

                // 2. Inserir a la taula base 'Item'
                string sqlItem = @"INSERT INTO Item (it_codi, it_nom, it_desc, it_stock, it_foto, it_tipus) 
                           Values (:id, :nom, :p_desc, :stock, :foto, 'P')";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = transaccio;
                    if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdItem, p.Codi, "id", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Descripcio ?? " ", "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.Foto ?? (object)DBNull.Value, "foto", DbType.Binary);

                    cmdItem.ExecuteNonQuery();
                }

                string sqlProd = "INSERT INTO Producte (pr_codi) VALUES (:id)";
                using (var cmdProd = connexio.CreateCommand())
                {
                    cmdProd.CommandText = sqlProd;
                    cmdProd.Transaction = transaccio;
                    if (cmdProd is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdProd, p.Codi, "id", DbType.Int32);
                    cmdProd.ExecuteNonQuery();
                }

                string sqlBOM = @"INSERT INTO Prod_Item (pi_pr_codi, pi_it_codi, quantitat) 
                          VALUES (:pr_codi, :it_codi, :quant)";

                foreach (var entry in p.ComposicioBOM)
                {
                    using (var cmdBOM = connexio.CreateCommand())
                    {
                        cmdBOM.CommandText = sqlBOM;
                        cmdBOM.Transaction = transaccio;
                        if (cmdBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

                        Utils.CrearParametre(cmdBOM, p.Codi, "pr_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Key.Codi, "it_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Value, "quant", DbType.Int32);

                        cmdBOM.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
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

                var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

                string sqlItem = @"UPDATE Item SET it_nom = :nom, it_desc = :p_desc, it_stock = :stock, 
                                 it_foto = :foto 
                                 WHERE it_codi = :id AND it_tipus = 'P'";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = transaccio;
                    if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdItem, p.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Descripcio ?? " ", "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Stock, "stock", DbType.Int32);

                    // CANVI: DbType.Binary per a BLOB
                    Utils.CrearParametre(cmdItem, p.Foto ?? (object)DBNull.Value, "foto", DbType.Binary);

                    Utils.CrearParametre(cmdItem, p.Codi, "id", DbType.Int32);

                    cmdItem.ExecuteNonQuery();
                }

                // 2. Actualitzar BOM (Mètode 'Delete-All then Insert-All')
                string sqlDeleteBOM = "DELETE FROM Prod_Item WHERE pi_pr_codi = :id";
                using (var cmdDelBOM = connexio.CreateCommand())
                {
                    cmdDelBOM.CommandText = sqlDeleteBOM;
                    cmdDelBOM.Transaction = transaccio;
                    if (cmdDelBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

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
                        cmdBOM.Transaction = transaccio;
                        if (cmdBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

                        Utils.CrearParametre(cmdBOM, p.Codi, "pr_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Key.Codi, "it_codi", DbType.Int32);
                        Utils.CrearParametre(cmdBOM, entry.Value, "quant", DbType.Int32);

                        cmdBOM.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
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

                var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

                // 1. Comprovar referències (on aquest producte és ingredient d'un altre)
                string sqlCheckBOM = "SELECT COUNT(*) FROM Prod_Item WHERE pi_it_codi = :id";
                using (var cmdCheck = connexio.CreateCommand())
                {
                    cmdCheck.CommandText = sqlCheckBOM;
                    cmdCheck.Transaction = transaccio;
                    if (cmdCheck is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdCheck, id, "id", DbType.Int32);

                    if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                    {
                        throw new InvalidOperationException("No es pot eliminar el producte. Està referenciat en un altre BOM (Prod_Item).");
                    }
                }

                // 2. Eliminar el seu propi BOM (on aquest producte és el pare)
                string sqlBOM = "DELETE FROM Prod_Item WHERE pi_pr_codi = :id";
                using (var cmdBOM = connexio.CreateCommand())
                {
                    cmdBOM.CommandText = sqlBOM;
                    cmdBOM.Transaction = transaccio;
                    if (cmdBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdBOM, id, "id", DbType.Int32);
                    cmdBOM.ExecuteNonQuery();
                }

                // 3. Eliminar de 'Producte' (taula filla)
                string sqlProd = "DELETE FROM Producte WHERE pr_codi = :id";
                using (var cmdProd = connexio.CreateCommand())
                {
                    cmdProd.CommandText = sqlProd;
                    cmdProd.Transaction = transaccio;
                    if (cmdProd is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdProd, id, "id", DbType.Int32);
                    cmdProd.ExecuteNonQuery();
                }

                // 4. Eliminar de 'Item' (taula pare)
                string sqlItem = "DELETE FROM Item WHERE it_codi = :id";
                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = transaccio;
                    if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdItem, id, "id", DbType.Int32);
                    cmdItem.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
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

            // 1. Obtenir dades base del producte (AMB BLOB)
            // CANVI: it_foto en lloc de it_url_foto
            string sql = @"SELECT i.it_codi, i.it_nom, i.it_desc, i.it_stock, i.it_foto 
                        FROM Item i
                        JOIN Producte p ON i.it_codi = p.pr_codi
                        WHERE i.it_codi = :id AND i.it_tipus = 'P'";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;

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
                    if (cmdBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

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

            // CANVI: it_foto
            string sql = @"SELECT i.it_codi, i.it_nom, i.it_desc, i.it_stock, i.it_foto 
                        FROM Item i
                        JOIN Producte p ON i.it_codi = p.pr_codi
                        WHERE i.it_tipus = 'P'
                        ORDER BY i.it_nom";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;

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

        private Producte MapejarProducte(DbDataReader reader)
        {
            int stock = 0;
            if (reader["it_stock"] != DBNull.Value)
            {
                int.TryParse(reader["it_stock"].ToString(), out stock);
            }

            return new Producte
            {
                Codi = Convert.ToInt32(reader["it_codi"]),
                Nom = reader["it_nom"] == DBNull.Value ? "" : reader["it_nom"].ToString(),
                Descripcio = reader["it_desc"] == DBNull.Value ? "" : reader["it_desc"].ToString(),
                Stock = stock, // Segur
                Foto = reader["it_foto"] != DBNull.Value ? (byte[])reader["it_foto"] : null
            };
        }

        public List<Item> GetPossiblesIngredients(int idExcloure)
        {
            var llista = new List<Item>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

            // NOU: Fem LEFT JOIN amb Componente per obtenir el preu (si és component)
            string sql = @"SELECT i.it_codi, i.it_nom, i.it_tipus, cm.cm_preu_mig
                   FROM Item i
                   LEFT JOIN Componente cm ON i.it_codi = cm.cm_codi
                   WHERE i.it_codi != :id 
                   ORDER BY i.it_tipus, i.it_nom";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idExcloure, "id", DbType.Int32);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int codi = Convert.ToInt32(reader["it_codi"]);
                        string nom = reader["it_nom"].ToString();
                        string tipus = reader["it_tipus"].ToString();

                        // NOU: Llegim el preu de forma segura
                        decimal preu = 0;
                        if (reader["cm_preu_mig"] != DBNull.Value)
                            preu = Convert.ToDecimal(reader["cm_preu_mig"]);

                        Item item = null;

                        if (tipus == "C")
                            item = new Component { Codi = codi, Nom = nom, PreuMig = preu };
                        else if (tipus == "P")
                            item = new Producte { Codi = codi, Nom = nom }; // Els productes de moment costen 0

                        if (item != null) llista.Add(item);
                    }
                }
            }
            return llista;
        }


        public Dictionary<Item, int> GetComposicioProducte(int idProducte)
        {
            var resultat = new Dictionary<Item, int>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

            // NOU: Afegim el camp cm_preu_mig al SELECT i el LEFT JOIN
            string sql = @"SELECT pi.quantitat, i.it_codi, i.it_nom, i.it_tipus, c.cm_preu_mig
                   FROM Prod_Item pi
                   JOIN Item i ON pi.pi_it_codi = i.it_codi
                   LEFT JOIN Componente c ON i.it_codi = c.cm_codi
                   WHERE pi.pi_pr_codi = :id";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idProducte, "id", DbType.Int32);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int codi = Convert.ToInt32(reader["it_codi"]);
                        string nom = reader["it_nom"].ToString();
                        string tipus = reader["it_tipus"].ToString();
                        int quantitat = Convert.ToInt32(reader["quantitat"]);

                        // Llegim el preu (si és null serà 0)
                        decimal preu = 0;
                        if (reader["cm_preu_mig"] != DBNull.Value)
                            preu = Convert.ToDecimal(reader["cm_preu_mig"]);

                        Item item = null;
                        if (tipus == "C")
                            item = new Component { Codi = codi, Nom = nom, PreuMig = preu };
                        else if (tipus == "P")
                            item = new Producte { Codi = codi, Nom = nom }; // Els productes no tenen preu directe

                        if (item != null) resultat.Add(item, quantitat);
                    }
                }
            }
            return resultat;
        }

        public bool ComprovarReferenciaCircular(int idPare, int idFill)
        {
            if (idPare == idFill) return true;

            var fillsDelFill = GetComposicioProducte(idFill);

            foreach (var subItem in fillsDelFill)
            {
                if (subItem.Key is Producte)
                {
                    if (ComprovarReferenciaCircular(idPare, subItem.Key.Codi))
                        return true;
                }
            }
            return false; // Tot net
        }

    }
}