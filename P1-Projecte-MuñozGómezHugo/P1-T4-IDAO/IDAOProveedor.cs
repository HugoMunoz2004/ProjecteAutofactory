using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Interfície per a les operacions de dades de Proveïdors.
    /// </summary>
    public interface IDAOProveedor
    {
        /// <summary>
        /// Obté un proveïdor específic.
        /// </summary>
        /// <param name="id">Codi del proveïdor.</param>
        /// <returns>L'objecte Proveidor o null.</returns>
        Proveidor getProveidor(int id);

        /// <summary>
        /// Obté tots els proveïdors.
        /// </summary>
        /// <returns>Llista de proveïdors.</returns>
        List<Proveidor> getProveidors();
    }
}
