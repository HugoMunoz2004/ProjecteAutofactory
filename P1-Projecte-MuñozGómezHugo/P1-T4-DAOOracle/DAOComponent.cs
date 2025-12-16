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

        // --- INSERTS, UPDATES, DELETES (Igual que abans) ---
        public void insertComponent(Component c)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

            // 1. Calcular ID
            int nouId = 0;
            using (var cmdId = connexio.CreateCommand())
            {
                cmdId.Transaction = transaccio;
                cmdId.CommandText = "SELECT NVL(MAX(IT_CODI), 0) + 1 FROM Item";
                nouId = Convert.ToInt32(cmdId.ExecuteScalar());
            }
            c.Codi = nouId;

            // 2. Insertar Item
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

            // 3. Insertar Componente
            string sqlComp = "INSERT INTO Componente (cm_codi, cm_um_codi, cm_codi_fabricant) VALUES (:id, :um_codi, :codi_fab)";
            using (var cmdComp = connexio.CreateCommand())
            {
                cmdComp.Transaction = transaccio;
                cmdComp.CommandText = sqlComp;
                if (cmdComp is OracleCommand oraCmd) oraCmd.BindByName = true;

                Utils.CrearParametre(cmdComp, c.Codi, "id", DbType.Int32);
                Utils.CrearParametre(cmdComp, (c.UnitatMesura == 0 ? 1 : c.UnitatMesura), "um_codi", DbType.Int32);
                Utils.CrearParametre(cmdComp, c.CodiFabricant, "codi_fab", DbType.Int32);
                cmdComp.ExecuteNonQuery();
            }
        }

        public void updateComponent(Component c)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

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

        public void deleteComponent(int id)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            var transaccio = _context.Database.CurrentTransaction?.GetDbTransaction();

            using (var cmd = connexio.CreateCommand())
            {
                cmd.Transaction = transaccio;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;

                cmd.CommandText = "DELETE FROM Prov_Comp WHERE pc_cm_it_codi = :id";
                cmd.Parameters.Clear();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);
                cmd.ExecuteNonQuery();

                cmd.CommandText = "DELETE FROM Componente WHERE cm_codi = :id";
                cmd.Parameters.Clear();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);
                cmd.ExecuteNonQuery();

                cmd.CommandText = "DELETE FROM Item WHERE it_codi = :id";
                cmd.Parameters.Clear();
                Utils.CrearParametre(cmd, id, "id", DbType.Int32);
                cmd.ExecuteNonQuery();
            }
        }

        // --- SELECTS ---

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

        // --- EL PUNT CLAU: MAPEIG SEGUR ---
        private Component MapejarComponent(DbDataReader reader)
        {
            try
            {
                // 1. Convert.ToInt32 gestiona automàticament els nulls si fem servir el ternari adequadament
                // o convertim l'objecte.

                int codi = Convert.ToInt32(reader["it_codi"]);
                string nom = reader["it_nom"] == DBNull.Value ? "" : reader["it_nom"].ToString();
                string desc = reader["it_desc"] == DBNull.Value ? "" : reader["it_desc"].ToString();

                // STOCK: Convert.ToInt32 sap convertir un 'decimal' d'oracle a 'int'
                int stock = reader["it_stock"] == DBNull.Value ? 0 : Convert.ToInt32(reader["it_stock"]);

                // BLOB
                byte[] foto = reader["it_foto"] != DBNull.Value ? (byte[])reader["it_foto"] : null;

                // PREU MIG: Aquí és on tenies l'error del "3".
                // Convert.ToDecimal és molt més flexible que fer (decimal)reader[...]
                decimal preu = 0;
                if (reader["cm_preu_mig"] != DBNull.Value)
                {
                    preu = Convert.ToDecimal(reader["cm_preu_mig"]);
                }

                // INTs que podrien venir com a decimals d'Oracle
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
                // Aquest missatge t'ajudarà si encara fallés alguna cosa, però amb Convert.ToDecimal no hauria
                throw new Exception($"Error Mapejant Component ID {reader["it_codi"]}: {ex.Message}");
            }
        }

        // --- UTILS ADICIONALS (Sense canvis importants) ---
        public bool ExisteixNomComponent(string nom, int idExcloure = 0)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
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

        public DataTable getPreusProveidors(int idComponent)
        {
            var dt = new DataTable();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
            string sql = @"SELECT pc.pc_pv_codi, p.pv_rao_social, pc.pc_preu FROM Prov_Comp pc JOIN Proveidor p ON pc.pc_pv_codi = p.pv_codi WHERE pc.pc_cm_it_codi = :id";
            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                if (cmd is OracleCommand oraCmd) oraCmd.BindByName = true;
                Utils.CrearParametre(cmd, idComponent, "id", DbType.Int32);
                using (var adapter = new OracleDataAdapter((OracleCommand)cmd)) { adapter.Fill(dt); }
            }
            return dt;
        }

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

        public List<string> GetNomsProductesQueUtilitzen(int idComponent)
        {
            var llista = new List<string>();
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();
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