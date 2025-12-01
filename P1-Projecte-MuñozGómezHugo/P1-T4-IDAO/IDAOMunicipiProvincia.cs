using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Interfície per a les operacions de dades de Municipis i Províncies.
    /// </summary>
    public interface IDAOMunicipiProvincia
    {
        /// <summary>
        /// Obté tots els municipis amb la seva província assignada.
        /// </summary>
        /// <returns>Llista de municipis.</returns>
        List<Municipi> getMunicipis();

        /// <summary>
        /// Obté totes les províncies.
        /// </summary>
        /// <returns>Llista de províncies.</returns>
        List<Provincia> getProvincies();
    }
}
