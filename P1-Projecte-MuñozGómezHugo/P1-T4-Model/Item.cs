using System;

namespace P1_T4_Model
{
    /// <summary>
    /// Classe abstracta base que representa qualsevol element (Producte o Component).
    /// </summary>
    public abstract class Item
    {
        public int Codi { get; set; }
        public string Nom { get; set; }
        public string Descripcio { get; set; }
        public int Stock { get; set; }
        public byte[] Foto { get; set; }

        public Item() { }

        public override bool Equals(object obj)
        {
            if (obj is Item other)
            {
                return this.Codi == other.Codi;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return Codi.GetHashCode();
        }

        public override string ToString()
        {
            return Nom;
        }
    }
}