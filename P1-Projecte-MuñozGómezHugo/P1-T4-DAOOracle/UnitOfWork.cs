using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using Microsoft.EntityFrameworkCore.Storage;
using P1_T4_IDAO;

namespace P1_T4_DAOOracle
{
    /// <summary>
    /// Implementació del patró Unit of Work.
    /// S'encarrega d'agrupar diversos DAOs compartint el mateix context de connexió
    /// i gestionant la transacció de base de dades de forma unificada.
    /// </summary>
    public class UnitOfWork : IDisposable
    {
        private readonly OracleSQLContext _context;

        // Variables privades per emmagatzemar les instàncies dels DAOs
        private IDAOComponent components;
        private IDAOMunicipiProvincia municipiProvincia;
        private IDAOProducte productes;
        private IDAOProveedor proveedors;
        private IDAOUsuari usuaris;

        /// <summary>
        /// Constructor: Rep el context d'EF Core i inicialitza tots els DAOs passant-los aquest context.
        /// </summary>
        public UnitOfWork(OracleSQLContext context)
        {
            _context = context;
            // Inicialitzem els DAOs perquè comparteixin la mateixa connexió (_context)
            Components = new DAOComponent(_context);
            Productes = new DAOProducte(_context);
            Proveedors = new DAOProveidor(_context);
            MunicipiProvincia = new DAOMunicipiProvincia(_context);
            usuaris = new DAOUsuari(_context);
        }

        // --- Gestió de Transaccions delegada al DbContext ---

        public void BeginTransaction() => _context.Database.BeginTransaction();

        public void Commit() => _context.Database.CurrentTransaction?.Commit();

        public void Rollback() => _context.Database.CurrentTransaction?.Rollback();

        /// <summary>
        /// Mètode per alliberar recursos (connexions, memòria) quan s'acaba el bloc using.
        /// </summary>
        public void Dispose()
        {

        }

        // --- Propietats públiques per accedir als DAOs ---

        public IDAOComponent Components
        {
            get { return components; }
            set { components = value; }
        }

        public IDAOProducte Productes
        {
            get { return productes; }
            set { productes = value; }
        }

        public IDAOProveedor Proveedors
        {
            get { return proveedors; }
            set { proveedors = value; }
        }

        public IDAOMunicipiProvincia MunicipiProvincia
        {
            get { return municipiProvincia; }
            set { municipiProvincia = value; }
        }

        public IDAOUsuari Usuaris
        {
            get { return usuaris; }
            set { usuaris = value; }
        }
    }
}