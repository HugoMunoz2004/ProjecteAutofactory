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
    /// <summary>
    /// Implementació DAO per a la gestió de Productes i la seva llista de materials (BOM).
    /// Gestiona taules ITEM, PRODUCTE i PROD_ITEM.
    /// </summary>
    public class DAOProducte : IDAOProducte
    {
        private readonly OracleSQLContext _context;

        public DAOProducte(OracleSQLContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Insereix un nou producte a la base de dades.
        /// L'operació es fa en tres passos: 
        /// 1. Generar nou ID. 
        /// 2. Inserir a ITEM i PRODUCTE. 
        /// 3. Inserir la composició BOM a PROD_ITEM.
        /// </summary>
        public void insertProducte(Producte p)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // Recuperem la transacció activa del UnitOfWork
                var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

                // 1. GENERACIÓ D'ID MANUAL (Màxim + 1)
                int nouId = 0;
                using (var cmdId = connexio.CreateCommand())
                {
                    cmdId.Transaction = transaccio;
                    cmdId.CommandText = "SELECT NVL(MAX(IT_CODI), 0) + 1 FROM Item";
                    nouId = Convert.ToInt32(cmdId.ExecuteScalar());
                }
                p.Codi = nouId; // Assignem el nou ID a l'objecte

                // 2. INSERCIÓ A LA TAULA PARE (ITEM)
                string sqlItem = @"INSERT INTO Item (it_codi, it_nom, it_desc, it_stock, it_foto, it_tipus) 
                                   Values (:id, :nom, :p_desc, :stock, :foto, 'P')";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = transaccio;
                    // BindByName necessari per Oracle.ManagedDataAccess quan fem servir paràmetres amb nom
                    if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdItem, p.Codi, "id", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Descripcio ?? " ", "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, p.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, p.Foto ?? (object)DBNull.Value, "foto", DbType.Binary);

                    cmdItem.ExecuteNonQuery();
                }

                // 3. INSERCIÓ A LA TAULA FILLA (PRODUCTE) - Només conté la PK
                string sqlProd = "INSERT INTO Producte (pr_codi) VALUES (:id)";
                using (var cmdProd = connexio.CreateCommand())
                {
                    cmdProd.CommandText = sqlProd;
                    cmdProd.Transaction = transaccio;
                    if (cmdProd is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdProd, p.Codi, "id", DbType.Int32);
                    cmdProd.ExecuteNonQuery();
                }

                // 4. INSERCIÓ DEL BOM (Recepta/Composició)
                string sqlBOM = @"INSERT INTO Prod_Item (pi_pr_codi, pi_it_codi, quantitat) 
                          VALUES (:pr_codi, :it_codi, :quant)";

                foreach (var entry in p.ComposicioBOM)
                {
                    using (var cmdBOM = connexio.CreateCommand())
                    {
                        cmdBOM.CommandText = sqlBOM;
                        cmdBOM.Transaction = transaccio;
                        if (cmdBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

                        Utils.CrearParametre(cmdBOM, p.Codi, "pr_codi", DbType.Int32);       // ID del Pare (Producte actual)
                        Utils.CrearParametre(cmdBOM, entry.Key.Codi, "it_codi", DbType.Int32); // ID del Fill (Ingredient)
                        Utils.CrearParametre(cmdBOM, entry.Value, "quant", DbType.Int32);      // Quantitat necessària

                        cmdBOM.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                // Envoltem l'excepció per donar context de on ha fallat
                throw new Exception("Error BBDD a insertProducte: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Actualitza les dades d'un producte i regenera completament el seu BOM.
        /// </summary>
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

                // 1. ACTUALITZAR DADES BÀSIQUES (ITEM)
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
                    Utils.CrearParametre(cmdItem, p.Foto ?? (object)DBNull.Value, "foto", DbType.Binary);
                    Utils.CrearParametre(cmdItem, p.Codi, "id", DbType.Int32);

                    cmdItem.ExecuteNonQuery();
                }

                // 2. GESTIÓ DEL BOM: ESBORRAT TOTAL I RE-INSERCIÓ
                // Aquesta estratègia simplifica la lògica en lloc de detectar canvis (diff)

                // A) Esborrar tot el BOM antic
                string sqlDeleteBOM = "DELETE FROM Prod_Item WHERE pi_pr_codi = :id";
                using (var cmdDelBOM = connexio.CreateCommand())
                {
                    cmdDelBOM.CommandText = sqlDeleteBOM;
                    cmdDelBOM.Transaction = transaccio;
                    if (cmdDelBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdDelBOM, p.Codi, "id", DbType.Int32);
                    cmdDelBOM.ExecuteNonQuery();
                }

                // B) Inserir el nou BOM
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

        /// <summary>
        /// Elimina un producte. Verifica primer que no sigui utilitzat com a ingredient en altres productes.
        /// </summary>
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

                // 1. VALIDACIÓ D'INTEGRITAT: Està sent usat com a ingredient?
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

                // 2. ELIMINAR EL SEU BOM (Ell com a pare)
                string sqlBOM = "DELETE FROM Prod_Item WHERE pi_pr_codi = :id";
                using (var cmdBOM = connexio.CreateCommand())
                {
                    cmdBOM.CommandText = sqlBOM;
                    cmdBOM.Transaction = transaccio;
                    if (cmdBOM is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdBOM, id, "id", DbType.Int32);
                    cmdBOM.ExecuteNonQuery();
                }

                // 3. ELIMINAR DE LA TAULA PRODUCTE
                string sqlProd = "DELETE FROM Producte WHERE pr_codi = :id";
                using (var cmdProd = connexio.CreateCommand())
                {
                    cmdProd.CommandText = sqlProd;
                    cmdProd.Transaction = transaccio;
                    if (cmdProd is OracleCommand oraCmd) oraCmd.BindByName = true;

                    Utils.CrearParametre(cmdProd, id, "id", DbType.Int32);
                    cmdProd.ExecuteNonQuery();
                }

                // 4. ELIMINAR DE LA TAULA ITEM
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

        /// <summary>
        /// Obté un producte complet, incloent la seva composició BOM.
        /// </summary>
        public Producte getProducte(int id)
        {
            Producte p = null;
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }

            // 1. OBTENIR DADES BÀSIQUES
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

            // 2. SI EL PRODUCTE EXISTEIX, CARREGAR EL BOM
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

                            // Discriminem si l'ingredient és Component o Sub-Producte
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

        /// <summary>
        /// Llista tots els productes (sense carregar el BOM profund per rendiment).
        /// </summary>
        public List<Producte> getProductes()
        {
            var llista = new List<Producte>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed)
            {
                connexio.Open();
            }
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

        /// <summary>
        /// Helper per convertir una fila de DBDataReader a objecte Producte.
        /// </summary>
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
                Stock = stock,
                Foto = reader["it_foto"] != DBNull.Value ? (byte[])reader["it_foto"] : null
            };
        }

        /// <summary>
        /// Obté tots els ítems (components o productes) que poden ser ingredients,
        /// excepte un mateix (per evitar afegir-se a si mateix).
        /// Inclou el preu mig si és un component.
        /// </summary>
        public List<Item> GetPossiblesIngredients(int idExcloure)
        {
            var llista = new List<Item>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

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
                        decimal preu = 0;
                        if (reader["cm_preu_mig"] != DBNull.Value)
                            preu = Convert.ToDecimal(reader["cm_preu_mig"]);

                        Item item = null;

                        if (tipus == "C")
                            item = new Component { Codi = codi, Nom = nom, PreuMig = preu };
                        else if (tipus == "P")
                            item = new Producte { Codi = codi, Nom = nom };

                        if (item != null) llista.Add(item);
                    }
                }
            }
            return llista;
        }

        /// <summary>
        /// Obté la composició (BOM) d'un producte específic.
        /// Retorna un Diccionari [ItemIngredient -> Quantitat].
        /// </summary>
        public Dictionary<Item, int> GetComposicioProducte(int idProducte)
        {
            var resultat = new Dictionary<Item, int>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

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
                        decimal preu = 0;
                        if (reader["cm_preu_mig"] != DBNull.Value)
                            preu = Convert.ToDecimal(reader["cm_preu_mig"]);

                        Item item = null;
                        if (tipus == "C")
                            item = new Component { Codi = codi, Nom = nom, PreuMig = preu };
                        else if (tipus == "P")
                            item = new Producte { Codi = codi, Nom = nom };

                        if (item != null) resultat.Add(item, quantitat);
                    }
                }
            }
            return resultat;
        }

        /// <summary>
        /// Mètode recursiu per evitar bucles infinits a l'estructura BOM.
        /// (Ex: A conté B, B conté A -> Error).
        /// </summary>
        /// <param name="idPare">ID del producte que estem editant.</param>
        /// <param name="idFill">ID de l'ingredient que volem afegir.</param>
        /// <returns>True si es detecta una referència circular.</returns>
        public bool ComprovarReferenciaCircular(int idPare, int idFill)
        {
            // Cas base immediat: no em puc contenir a mi mateix
            if (idPare == idFill) return true;

            // Obtenim els fills de l'ingredient que vull afegir
            var fillsDelFill = GetComposicioProducte(idFill);

            foreach (var subItem in fillsDelFill)
            {
                // Si l'ingredient és un altre producte, hem de seguir baixant (recursivitat)
                if (subItem.Key is Producte)
                {
                    if (ComprovarReferenciaCircular(idPare, subItem.Key.Codi))
                        return true;
                }
            }
            return false;
        }

    }
}