using System;
using System.Data.Common;
using System.Data;      

namespace P1_T4_DAOOracle
{
    internal class Utils
    {
        public static void CrearParametre(
            DbCommand consulta,
            object value,
            string name,
            System.Data.DbType tipus
        )
        {
            DbParameter p = consulta.CreateParameter();
            p.Value = value;
            p.ParameterName = name;
            p.DbType = tipus;
            consulta.Parameters.Add(p);
        }
    }
}
