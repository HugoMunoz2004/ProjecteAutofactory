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
    /// Implementació DAO per a Components.
    /// Gestiona les taules ITEM, COMPONENTE i PROV_COMP (relació preus proveïdors).
    /// </summary>
    public class DAOComponent : IDAOComponent
    {
        private readonly OracleSQLContext _context;

        public DAOComponent(OracleSQLContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Insereix un nou component generant ID manualment.
        /// </summary>
        public void insertComponent(Component c)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();
            
            // 1. Generar ID
            int nouId = 0;
            using (var cmdId = connexio.CreateCommand())
            {
                cmdId.Transaction = transaccio;
                cmdId.CommandText = "SELECT NVL(MAX(IT_CODI), 0) + 1 FROM Item";
                nouId = Convert.ToInt32(cmdId.ExecuteScalar());
            }
            c.Codi = nouId;

            // 2. Insertar a taula pare ITEM
            string sqlItem = "INSERT INTO Item (it_codi, it_nom, it_desc, it_stock, it_foto, it_tipus) VALUES (:id, :nom, :p_desc, :stock, :foto, 'C')";
            using (var cmdItem = connexio.CreateCommand())
            {
                cmdItem.Transaction = transaccio;
                cmdItem.CommandText = sqlItem;
                if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;

                Utils.CrearParametre(cmdItem, c.Codi, "id", DbType.Int32);
                Utils.CrearParametre(cmdItem, c.Nom, "nom", DbType.String);
                Utils.CrearParametre(cmdItem, c.Descripcio ?? " ", "p_desc", DbType.String);
                Utils.CrearParametre(cmdItem, c.Stock, "stock", DbType.Int32);
                Utils.CrearParametre(cmdItem, c.Foto ?? (object)DBNull.Value, "foto", DbType.Binary);
                cmdItem.ExecuteNonQuery();
            }
            
            // 3. Insertar a taula filla COMPONENTE
            string sqlComp = "INSERT INTO Componente (cm_codi, cm_um_codi, cm_codi_fabricant) VALUES (:id, :um_codi, :codi_fab)";
            using (var cmdComp = connexio.CreateCommand())
            {
                cmdComp.Transaction = transaccio;
                cmdComp.CommandText = sqlComp;
                if (cmdComp is OracleCommand oraCmd) oraCmd.BindByName = true;

                Utils.CrearParametre(cmdComp, c.Codi, "id", DbType.Int32);
                // Si la unitat és 0, posem 1 per defecte
                Utils.CrearParametre(cmdComp, (c.UnitatMesura == 0 ? 1 : c.UnitatMesura), "um_codi", DbType.Int32);
                Utils.CrearParametre(cmdComp, c.CodiFabricant, "codi_fab", DbType.Int32);
                cmdComp.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Actualitza les dades d'un component a les dues taules (ITEM i COMPONENTE).
        /// </summary>
        public void updateComponent(Component c)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

            // 1. Update ITEM
            string sqlItem = @"UPDATE Item SET it_nom = :nom, it_desc = :p_desc, it_stock = :stock, it_foto = :foto WHERE it_codi = :id AND it_tipus = 'C'";
            using (var cmdItem = connexio.CreateCommand())
            {
                cmdItem.Transaction = transaccio;
                cmdItem.CommandText = sqlItem;
                if (cmdItem is OracleCommand oraCmd) oraCmd.BindByName = true;

                Utils.CrearParametre(cmdItem, c.Nom, "nom", DbType.String);
                Utils.CrearParametre(cmdItem, c.Descripcio ?? " ", "p_desc", DbType.String);
                Utils.CrearParametre(cmdItem, c.Stock, "stock", DbType.Int32);
                Utils.CrearParametre(cmdItem, c.Foto ?? (object)DBNull.Value, "foto", DbType.Binary);
                Utils.CrearParametre(cmdItem, c.Codi, "id", DbType.Int32);
                cmdItem.ExecuteNonQuery();
            }

            // 2. Update COMPONENTE
            string sqlComp = @"UPDATE Componente SET cm_um_codi = :um_codi, cm_codi_fabricant = :codi_fab WHERE cm_codi = :id";
            using (var cmdComp = connexio.CreateCommand())
            {
                cmdComp.Transaction = transaccio;
                cmdComp.CommandText = sqlComp;
                if (cmdComp is OracleCommand oraCmd) oraCmd.BindByName = true;

                Utils.CrearParametre(cmdComp, (c.UnitatMesura == 0 ? 1 : c.UnitatMesura), "um_codi", DbType.Int32);
                Utils.CrearParametre(cmdComp, c.CodiFabricant, "codi_fab", DbType.Int32);
                Utils.CrearParametre(cmdComp, c.Codi, "id", DbType.Int32);
                cmdComp.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Elimina un component. S'han d'eliminar les dades en ordre per respectar les Foreign Keys.
        /// 1. Prov_Comp (Preus).
        /// 2. Componente (Filla).
        /// 3. Item (Pare).
        /// </summary>
        public void deleteComponent(int id)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

            using (var cmd = connexio.CreateCommand())
            {
                cmd.Transaction = transaccio;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;

                // 1. Eliminar preus de proveïdors associats
                cmd.CommandText = "DELETE FROM Prov_Comp WHERE pc_cm_it_codi = :id";
                cmd.Parameters.Clear();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);
                cmd.ExecuteNonQuery();

                // 2. Eliminar de la taula específica COMPONENTE
                cmd.CommandText = "DELETE FROM Componente WHERE cm_codi = :id";
                cmd.Parameters.Clear();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);
                cmd.ExecuteNonQuery();

                // 3. Eliminar de la taula base ITEM
                cmd.CommandText = "DELETE FROM Item WHERE it_codi = :id";
                cmd.Parameters.Clear();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Recupera un component específic.
        /// </summary>
        public Component getComponent(int id)
        {
            Component c = null;
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

            string sql = @"SELECT i.it_codi, i.it_nom, i.it_desc, i.it_stock, i.it_foto,
                             cm.cm_codi_fabricant, cm.cm_preu_mig, cm.cm_um_codi
                           FROM Item i
                           JOIN Componente cm ON i.it_codi = cm.cm_codi
                           WHERE i.it_codi = :id AND i.it_tipus = 'C'";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read()) c = MapejarComponent(reader);
                }
            }
            return c;
        }

        public List<Component> getComponents()
        {
            var llista = new List<Component>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

            string sql = @"SELECT i.it_codi, i.it_nom, i.it_desc, i.it_stock, i.it_foto,
                             cm.cm_codi_fabricant, cm.cm_preu_mig, cm.cm_um_codi
                           FROM Item i
                           JOIN Componente cm ON i.it_codi = cm.cm_codi
                           WHERE i.it_tipus = 'C'
                           ORDER BY i.it_nom";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) llista.Add(MapejarComponent(reader));
                }
            }
            return llista;
        }

        /// <summary>
        /// Converteix la fila de BBDD a objecte Component.
        /// </summary>
        private Component MapejarComponent(DbDataReader reader)
        {
            try
            {
                int codi = Convert.ToInt32(reader["it_codi"]);
                string nom = reader["it_nom"] == DBNull.Value ? "" : reader["it_nom"].ToString();
                string desc = reader["it_desc"] == DBNull.Value ? "" : reader["it_desc"].ToString();
                int stock = reader["it_stock"] == DBNull.Value ? 0 : Convert.ToInt32(reader["it_stock"]);
                byte[] foto = reader["it_foto"] != DBNull.Value ? (byte[])reader["it_foto"] : null;
                decimal preu = 0;
                if (reader["cm_preu_mig"] != DBNull.Value)
                {
                    preu = Convert.ToDecimal(reader["cm_preu_mig"]);
                }

                int umCodi = reader["cm_um_codi"] == DBNull.Value ? 0 : Convert.ToInt32(reader["cm_um_codi"]);
                int codiFab = reader["cm_codi_fabricant"] == DBNull.Value ? 0 : Convert.ToInt32(reader["cm_codi_fabricant"]);

                return new Component
                {
                    Codi = codi,
                    Nom = nom,
                    Descripcio = desc,
                    Stock = stock,
                    Foto = foto,
                    CodiFabricant = codiFab,
                    PreuMig = preu,
                    UnitatMesura = umCodi
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Error Mapejant Component ID {reader["it_codi"]}: {ex.Message}");
            }
        }

        /// <summary>
        /// Verifica si existeix un component amb el mateix nom (per evitar duplicats).
        /// </summary>
        public bool ExisteixNomComponent(string nom, int idExcloure = 0)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            // UPPER per fer la comparació case-insensitive
            string sql = "SELECT COUNT(*) FROM ITEM WHERE UPPER(IT_NOM) = UPPER(:nom) AND IT_CODI != :id AND IT_TIPUS = 'C'";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, nom, "nom", DbType.String);
                Utils.CrearParametre(cmd, idExcloure, "id", DbType.Int32);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// Verifica si el component està sent utilitzat com a ingredient en algun producte.
        /// Important abans d'eliminar.
        /// </summary>
        public bool ComponentEnUs(int idComponent)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            string sql = "SELECT COUNT(*) FROM PROD_ITEM WHERE PI_IT_CODI_FIL = :id";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idComponent, "id", DbType.Int32);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// Obté la llista de preus de proveïdors per a un component.
        /// </summary>
        public DataTable getPreusProveidors(int idComponent)
        {
            var dt = new DataTable();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            string sql = @"SELECT pc.pc_pv_codi, p.pv_rao_social, pc.pc_preu 
                           FROM Prov_Comp pc 
                           JOIN Proveidor p ON pc.pc_pv_codi = p.pv_codi 
                           WHERE pc.pc_cm_it_codi = :id";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idComponent, "id", DbType.Int32);
                // Utilitzem DataAdapter per omplir el DataTable ràpidament
                using (var adapter = new OracleDataAdapter((OracleCommand)cmd)) { adapter.Fill(dt); }
            }
            return dt;
        }

        /// <summary>
        /// Afegeix un nou preu de proveïdor.
        /// </summary>
        public void InsertPreuProveidor(int idComponent, int idProveidor, decimal preu)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();
            string sql = "INSERT INTO Prov_Comp (pc_cm_it_codi, pc_pv_codi, pc_preu) VALUES (:id_comp, :id_prov, :preu)";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.Transaction = transaccio;
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idComponent, "id_comp", DbType.Int32);
                Utils.CrearParametre(cmd, idProveidor, "id_prov", DbType.Int32);
                Utils.CrearParametre(cmd, preu, "preu", DbType.Decimal);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Elimina un preu de proveïdor.
        /// </summary>
        public void DeletePreuProveidor(int idComponent, int idProveidor)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();
            string sql = "DELETE FROM Prov_Comp WHERE pc_cm_it_codi = :id_comp AND pc_pv_codi = :id_prov";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.Transaction = transaccio;
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idComponent, "id_comp", DbType.Int32);
                Utils.CrearParametre(cmd, idProveidor, "id_prov", DbType.Int32);
                cmd.ExecuteNonQuery();
            }
        }

        public List<UnitatMesura> getUnitatsMesura()
        {
            var llista = new List<UnitatMesura>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            string sql = "SELECT um_codi, um_nom FROM UnitatMesura ORDER BY um_nom";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        llista.Add(new UnitatMesura
                        {
                            Codi = Convert.ToInt32(reader["um_codi"]),
                            Nom = reader["um_nom"].ToString()
                        });
                    }
                }
            }
            return llista;
        }

        /// <summary>
        /// Retorna els noms dels productes que contenen aquest component.
        /// </summary>
        public List<string> GetNomsProductesQueUtilitzen(int idComponent)
        {
            var llista = new List<string>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            // JOIN per obtenir el nom del producte pare
            string sql = "SELECT i.it_nom FROM Prod_Item pi JOIN Item i ON pi.pi_pr_codi = i.it_codi WHERE pi.pi_it_codi = :id";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idComponent, "id", DbType.Int32);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) llista.Add(reader["it_nom"].ToString());
                }
            }
            return llista;
        }
    }
}