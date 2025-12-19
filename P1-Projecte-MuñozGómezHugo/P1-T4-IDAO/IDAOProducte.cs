using P1_T4_Model;
using System.Collections.Generic;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Defineix el contracte per a les operacions de base de dades relacionades amb els Productes i els seus BOMs.
    /// </summary>
    public interface IDAOProducte
    {
        // --- CRUD BÀSIC ---

        /// <summary>
        /// Elimina un producte. També hauria d'eliminar les seves línies de composició (BOM).
        /// </summary>
        void deleteProducte(int id);

        /// <summary>
        /// Obté un producte amb les seves dades bàsiques i carrega el seu BOM de primer nivell.
        /// </summary>
        Producte getProducte(int id);

        /// <summary>
        /// Obté la llista de productes (normalment sense carregar els BOMs pesats per rendiment).
        /// </summary>
        List<Producte> getProductes();

        /// <summary>
        /// Insereix un producte i la seva llista de materials (BOM).
        /// </summary>
        void insertProducte(Producte p);

        /// <summary>
        /// Actualitza les dades del producte i regenera la seva composició BOM.
        /// </summary>
        void updateProducte(Producte p);

        // --- GESTIÓ DEL BOM (Bill of Materials) ---

        /// <summary>
        /// Retorna tots els Items (Components o Productes) que poden formar part d'una recepta.
        /// Exclou el propi producte (idExcloure) per evitar un bucle infinit immediat.
        /// </summary>
        List<Item> GetPossiblesIngredients(int idExcloure);

        /// <summary>
        /// Recupera la recepta exacta d'un producte: quins items el formen i en quina quantitat.
        /// </summary>
        Dictionary<Item, int> GetComposicioProducte(int idProducte);

        /// <summary>
        /// Comprova recursivament si afegir un fill a un pare crearia un cicle infinit.
        /// (Ex: A conté B, B conté C, i intentem posar A dins de C).
        /// </summary>
        /// <returns>True si es detecta un cicle (error), False si és segur.</returns>
        bool ComprovarReferenciaCircular(int idPare, int idFill);
    }
}