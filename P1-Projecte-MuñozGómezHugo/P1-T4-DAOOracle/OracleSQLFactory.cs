using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_DAOOracle
{
    public class OracleSQLFactory
    {
        public static void getUWO(Action<UnitOfWork> action)
        {
            using (var uow = new UnitOfWork(new OracleSQLContext()))
            {
                uow.BeginTransaction();
                action(uow);
            }

        }

    }
}
