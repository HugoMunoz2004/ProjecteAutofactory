using P1_T4_IDAO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Implementa el patró Unit of Work.
    /// Rep un DbContext (OracleSQLContext) i l'utilitza per
    /// gestionar transaccions i passar-lo als DAOs.
    /// </summary>
    public class UnitOfWork : IDisposable
    {
        private readonly OracleSQLContext _context;
        private bool disposed = false;

        public IDAOComponent Components { get; }
        public IDAOProducte Productes { get; }
        public IDAOProveedor Proveedors { get; }
        public IDAOMunicipiProvincia MunicipiProvincia { get; }

        public UnitOfWork(OracleSQLContext context)
        {
            _context = context;

            // Creem les instàncies dels DAOs, passant-los el DbContext
            Components = new DAOComponent(_context);
            Productes = new DAOProducte(_context);
            Proveedors = new DAOProveidor(_context);
            MunicipiProvincia = new DAOMunicipiProvincia(_context);
        }

        // Mètodes de transacció que deleguen al DbContext
        public void BeginTransaction() => _context.Database.BeginTransaction();
        public void Commit() => _context.Database.CurrentTransaction?.Commit();
        public void Rollback() => _context.Database.CurrentTransaction?.Rollback();

        // Implementació de IDisposable per tancar el context (connexió)
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!this.disposed)
            {
                if (disposing)
                {
                    _context.Dispose(); // Tanca la connexió
                }
            }
            this.disposed = true;
        }
    }
}
