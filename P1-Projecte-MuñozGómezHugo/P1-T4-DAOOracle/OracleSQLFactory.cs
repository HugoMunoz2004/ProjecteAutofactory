using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Factoria per gestionar la creació i el cicle de vida del Unit of Work.
    /// </summary>
    public class OracleSQLFactory
    {
        /// <summary>
        /// Mètode estàtic que encapsula tota la lògica d'obrir connexió, transacció i tancament.
        /// </summary>
        /// <param name="action">L'acció (codi) que volem executar contra la BBDD.</param>
        public static void getUWO(Action<UnitOfWork> action)
        {
            using (var uow = new UnitOfWork(new OracleSQLContext()))
            {
                // Iniciem transacció automàticament
                uow.BeginTransaction();

                // Executem el codi que ens han passat per paràmetre
                action(uow);
  
            }
        }
    }
}