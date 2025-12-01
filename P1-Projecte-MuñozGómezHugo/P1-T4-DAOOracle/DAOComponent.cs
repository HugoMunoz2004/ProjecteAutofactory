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
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // 1. Inserir a la taula base 'Item'
                string sqlItem = @"INSERT INTO Item (it_codi, it_nom, it_desc, it_stock, it_url_foto, it_tipus) 
                               VALUES (:id, :nom, :p_desc, :stock, :url, 'C')";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdItem, c.Codi, "id", DbType.Int32);
                    Utils.CrearParametre(cmdItem, c.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Descripcio, "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, c.UrlFoto, "url", DbType.String);

                    cmdItem.ExecuteNonQuery();
                }

                // 2. Inserir a la taula filla 'Componente'
                string sqlComp = @"INSERT INTO Componente (cm_codi, cm_um_codi, cm_codi_fabricant) 
                               VALUES (:id, :um_codi, :codi_fab)";

                using (var cmdComp = connexio.CreateCommand())
                {
                    cmdComp.CommandText = sqlComp;
                    cmdComp.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdComp, c.Codi, "id", DbType.Int32);
                    Utils.CrearParametre(cmdComp, (int)c.UnitatMesura, "um_codi", DbType.Int32);
                    Utils.CrearParametre(cmdComp, c.CodiFabricant, "codi_fab", DbType.Int32);

                    cmdComp.ExecuteNonQuery();
                }
            }
            catch (OracleException ex)
            {
                throw new Exception("Error BBDD a insertComponent: " + ex.Message, ex);
            }
        }

        public void updateComponent(Component c)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // 1. Actualitzar la taula base 'Item'
                string sqlItem = @"UPDATE Item SET it_nom = :nom, it_desc = :p_desc, it_stock = :stock, 
                                 it_url_foto = :url 
                               WHERE it_codi = :id AND it_tipus = 'C'";

                using (var cmdItem = connexio.CreateCommand())
                {
                    cmdItem.CommandText = sqlItem;
                    cmdItem.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdItem, c.Nom, "nom", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Descripcio, "p_desc", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Stock, "stock", DbType.Int32);
                    Utils.CrearParametre(cmdItem, c.UrlFoto, "url", DbType.String);
                    Utils.CrearParametre(cmdItem, c.Codi, "id", DbType.Int32);

                    cmdItem.ExecuteNonQuery();
                }

                // 2. Actualitzar la taula filla 'Componente'
                string sqlComp = @"UPDATE Componente SET cm_um_codi = :um_codi, cm_codi_fabricant = :codi_fab
                               WHERE cm_codi = :id";

                using (var cmdComp = connexio.CreateCommand())
                {
                    cmdComp.CommandText = sqlComp;
                    cmdComp.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                    Utils.CrearParametre(cmdComp, (int)c.UnitatMesura, "um_codi", DbType.Int32);
                    Utils.CrearParametre(cmdComp, c.CodiFabricant, "codi_fab", DbType.Int32);
                    Utils.CrearParametre(cmdComp, c.Codi, "id", DbType.Int32);

                    cmdComp.ExecuteNonQuery();
                }
            }
            catch (OracleException ex)
            {
                throw new Exception("Error BBDD a updateComponent: " + ex.Message, ex);
            }
        }

        public void deleteComponent(int id)
        {
            try
            {
                var connexio = _context.Database.GetDbConnection();
                if (connexio.State == ConnectionState.Closed)
                {
                    connexio.Open();
                }

                // 1. Comprovar referències (requeriment funcional)
                string sqlCheckBOM = "SELECT COUNT(*) FROM Prod_Item WHERE pi_it_codi = :id";
                using (var cmdCheck = connexio.CreateCommand())
                {
                    cmdCheck.CommandText = sqlCheckBOM;
                    cmdCheck.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdCheck, id, "id", DbType.Int32);

                    if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                    {
                        throw new InvalidOperationException("No es pot eliminar el component. Està referenciat en un BOM (Prod_Item).");
                    }
                }

                // 2. Comprovar referències a proveïdors
                string sqlCheckProv = "SELECT COUNT(*) FROM Prov_Comp WHERE pc_cm_it_codi = :id";
                using (var cmdCheck = connexio.CreateCommand())
                {
                    cmdCheck.CommandText = sqlCheckProv;
                    cmdCheck.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdCheck, id, "id", DbType.Int32);

                    if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                    {
                        throw new InvalidOperationException("No es pot eliminar el component. Està referenciat per un proveïdor (Prov_Comp).");
                    }
                }

                // 3. Eliminar de la taula filla 'Componente' (primer, per la FK)
                string sqlComp = "DELETE FROM Componente WHERE cm_codi = :id";
                using (var cmdComp = connexio.CreateCommand())
                {
                    cmdComp.CommandText = sqlComp;
                    cmdComp.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                    Utils.CrearParametre(cmdComp, id, "id", DbType.Int32);
                    cmdComp.ExecuteNonQuery();
                }

                // 4. Eliminar de la taula base 'Item' (després)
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
                throw new Exception("Error BBDD a deleteComponent: " + ex.Message, ex);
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
            int umCodi = Convert.ToInt32(reader["cm_um_codi"]);
            var c = new Component
            {
                Codi = Convert.ToInt32(reader["it_codi"]),
                Nom = reader["it_nom"].ToString(),
                Descripcio = reader["it_desc"].ToString(),
                Stock = Convert.ToInt32(reader["it_stock"]),
                UrlFoto = reader["it_url_foto"].ToString(),
                CodiFabricant = Convert.ToInt32(reader["cm_codi_fabricant"]),
                PreuMig = Convert.ToDecimal(reader["cm_preu_mig"]),
                UnitatMesura = (UnitatMesura)umCodi
            };
            return c;
        }
    }
}