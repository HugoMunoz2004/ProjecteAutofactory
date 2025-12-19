using System;
using System.Data.Common;
using System.Data;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Classe d'utilitats estàtica per facilitar operacions repetitives amb ADO.NET.
    /// </summary>
    internal class Utils
    {
        /// <summary>
        /// Crea un DbParameter, li assigna valor i tipus, i l'afegeix a la consulta.
        /// Abstrau la creació específica del proveïdor de dades (Oracle, SQLServer, etc.).
        /// </summary>
        /// <param name="consulta">L'objecte command on s'afegirà el paràmetre.</param>
        /// <param name="value">El valor que tindrà el paràmetre.</param>
        /// <param name="name">El nom del paràmetre (ex: "id").</param>
        /// <param name="tipus">El tipus de dada SQL (ex: DbType.Int32).</param>
        public static void CrearParametre(DbCommand consulta, object value, string name, System.Data.DbType tipus)
        {
            DbParameter p = consulta.CreateParameter();
            p.Value = value;         // Assignem el valor
            p.ParameterName = name;  // Assignem el nom per fer el binding
            p.DbType = tipus;        // Assignem el tipus de dada
            consulta.Parameters.Add(p); // L'afegim a la col·lecció
        }
    }
}