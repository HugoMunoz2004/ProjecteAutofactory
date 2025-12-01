using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Fàbrica per crear i gestionar el UnitOfWork.
    /// S'encarrega d'iniciar/confirmar/revertir transaccions.
    /// </summary>
    public class OracleSQLFactory
    {
        /// <summary>
        /// Obté un UnitOfWork, executa una acció dins d'una transacció,
        /// i fa Commit o Rollback automàticament.
        /// </summary>
        /// <param name="action">L'acció (codi) a executar dins la transacció.</param>
        public static void getUWO(Action<UnitOfWork> action)
        {
            using (var uow = new UnitOfWork(new OracleSQLContext()))
            {
                uow.BeginTransaction();
                try
                {
                    action(uow);
                    uow.Commit();
                }
                catch (Exception)
                {
                    uow.Rollback();
                    throw;
                }
            }
        }
    }
}
