using System.Collections.Generic;

namespace P1_T4_Model
{
    /// <summary>
    /// Representa un item fabricat per l'empresa, compost per altres items.
    /// </summary>
    public class Producte : Item
    {
        /// <summary>
        /// Llista de Materials (BOM): Item (Clau) -> Quantitat necessària (Valor).
        /// </summary>
        public Dictionary<Item, int> ComposicioBOM { get; set; }

        public Producte()
        {
            ComposicioBOM = new Dictionary<Item, int>();
        }
    }
}