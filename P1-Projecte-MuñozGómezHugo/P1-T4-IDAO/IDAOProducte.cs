using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Interfície per a les operacions de dades de Productes.
    /// </summary>
    public interface IDAOProducte
    {
        /// <summary>
        /// Elimina un producte i el seu BOM.
        /// </summary>
        /// <param name="id">Codi del producte a eliminar.</param>
        void deleteProducte(int id);

        /// <summary>
        /// Obté un producte i el seu BOM de primer nivell.
        /// </summary>
        /// <param name="id">Codi del producte.</param>
        /// <returns>L'objecte Producte o null si no es troba.</returns>
        Producte getProducte(int id);

        /// <summary>
        /// Obté tots els productes (sense carregar el BOM).
        /// </summary>
        /// <returns>Llista de productes.</returns>
        List<Producte> getProductes();

        /// <summary>
        /// Insereix un nou producte i el seu BOM.
        /// </summary>
        /// <param name="p">Objecte producte amb les dades.</param>
        void insertProducte(Producte p);

        /// <summary>
        /// Actualitza un producte i el seu BOM.
        /// </summary>
        /// <param name="p">Objecte producte amb les dades actualitzades.</param>
        void updateProducte(Producte p);


        List<Item> GetPossiblesIngredients(int idExcloure);

        Dictionary<Item, int> GetComposicioProducte(int idProducte);

        bool ComprovarReferenciaCircular(int idPare, int idFill);
    }
}
