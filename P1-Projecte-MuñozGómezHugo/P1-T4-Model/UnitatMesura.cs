namespace P1_T4_Model
{
    public class UnitatMesura
    {
        public int Codi { get; set; } // UM_CODI
        public string Nom { get; set; } // UM_NOM

        // Opcional: Per si vols que surti maco al ComboBox sense DisplayMemberPath (per defecte)
        public override string ToString()
        {
            return Nom;
        }
    }
}