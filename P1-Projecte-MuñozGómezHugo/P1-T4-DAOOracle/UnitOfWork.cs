using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using Microsoft.EntityFrameworkCore.Storage;

using P1_T4_IDAO;

namespace P1_T4_DAOOracle
{

    public class UnitOfWork : IDisposable
    {

        private readonly OracleSQLContext _context;
        private IDAOComponent components;
        private IDAOMunicipiProvincia municipiProvincia;
        private IDAOProducte productes;
        private IDAOProveedor proveedors;
        private IDAOUsuari usuaris;

        public UnitOfWork(OracleSQLContext context)
        {
            _context = context;
            Components = new DAOComponent(_context);
            Productes = new DAOProducte(_context);
            Proveedors = new DAOProveidor(_context);
            MunicipiProvincia = new DAOMunicipiProvincia(_context);
            usuaris = new DAOUsuari(_context);

        }

        public void BeginTransaction() => _context.Database.BeginTransaction();

        public void Commit() => _context.Database.CurrentTransaction?.Commit();

        public void Rollback() => _context.Database.CurrentTransaction?.Rollback();

        public void Dispose()
        {
        }
        public IDAOComponent Components
        {
            get
            {
                return components;
            }
            set
            {
                components = value;
            }
        }

        public IDAOProducte Productes
        {
            get
            {
                return productes;
            }
            set
            {
                productes = value;
            }
        }

        public IDAOProveedor Proveedors
        {
            get
            {
                return proveedors;
            }
            set
            {
                proveedors = value;
            }
        }

        public IDAOMunicipiProvincia MunicipiProvincia
        {
            get
            {
                return municipiProvincia;
            }
            set
            {
                municipiProvincia = value;
            }
        }

        public IDAOUsuari Usuaris
        {
            get
            {
                return usuaris;
            }
            set
            {
                usuaris = value;
            }

        }


    }
}