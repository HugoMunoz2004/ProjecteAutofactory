namespace P1_T4_Model
{
    public class UnitatMesura
    {
        public int Codi { get; set; }
        public string Nom { get; set; }

        public override string ToString()
        {
            return Nom;
        }
    }
}