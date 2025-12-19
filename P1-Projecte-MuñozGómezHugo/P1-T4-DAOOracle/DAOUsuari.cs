using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using P1_T4_IDAO;
using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_DAOOracle
{
    public class DAOUsuari : IDAOUsuari
    {
        private readonly OracleSQLContext _context;

        public DAOUsuari(OracleSQLContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Recupera un usuari pel seu login utilitzant SQL pur.
        /// </summary>
        public Usuari GetUsuariByLogin(string login)
        {
            Usuari u = null;
            // Obtenim la connexió subjacent d'EF Core
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == ConnectionState.Closed) connexio.Open();

            string sql = "SELECT US_LOGIN, US_PASSWORD, US_NOM_COMPLET FROM US_USUARI WHERE US_LOGIN = :login";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                // Enllacem la comanda a la transacció actual del context
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                Utils.CrearParametre(cmd, login, "login", DbType.String);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // Mapegem el resultat a l'objecte Usuari
                        u = new Usuari
                        {
                            Login = reader["US_LOGIN"].ToString(),
                            PasswordHash = reader["US_PASSWORD"].ToString(),
                            // Comprovem nuls per evitar errors
                            NomComplet = reader["US_NOM_COMPLET"] == DBNull.Value
                             ? "Sense Nom"
                             : reader["US_NOM_COMPLET"].ToString()
                        };
                    }
                }
            }
            return u;
        }

        /// <summary>
        /// Insereix un registre a la taula d'historial d'accessos.
        /// </summary>
        public void RegistrarAcces(string login)
        {
            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == System.Data.ConnectionState.Closed) connexio.Open();

            string sql = "INSERT INTO US_HISTORIAL (HS_US_LOGIN) VALUES (:login)";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                Utils.CrearParametre(cmd, login, "login", System.Data.DbType.String);

                cmd.ExecuteNonQuery(); // Executa l'INSERT sense retornar dades
            }
        }

        /// <summary>
        /// Obté l'últim accés global al sistema (d'algú que no sigui jo).
        /// </summary>
        public string ObtenirUltimAccesGlobal(string elMeuLogin)
        {
            string resultat = "Ningú abans que tu";

            var connexio = _context.Database.GetDbConnection();
            if (connexio.State == System.Data.ConnectionState.Closed) connexio.Open();

            // SQL amb FETCH FIRST per obtenir només 1 registre
            string sql = @"SELECT h.HS_DATA, u.US_NOM_COMPLET 
                    FROM US_HISTORIAL h
                    JOIN US_USUARI u ON h.HS_US_LOGIN = u.US_LOGIN
                    WHERE h.HS_US_LOGIN != :login
                    ORDER BY h.HS_DATA DESC
                    FETCH FIRST 1 ROWS ONLY";

            using (var cmd = connexio.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                Utils.CrearParametre(cmd, elMeuLogin, "login", System.Data.DbType.String);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        DateTime data = Convert.ToDateTime(reader["HS_DATA"]);
                        string nom = reader["US_NOM_COMPLET"].ToString();
                        resultat = $"{nom} al {data:dd-MM-yyyy HH:mm}";
                    }
                }
            }
            return resultat;
        }
    }
}