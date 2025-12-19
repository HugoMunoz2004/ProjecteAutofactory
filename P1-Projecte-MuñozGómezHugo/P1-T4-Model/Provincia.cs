namespace P1_T4_Model
{
    public class Provincia
    {
        public int Codi { get; set; }
        public string Nom { get; set; }

        public Provincia() { }

        public override string ToString() => Nom;
    }
}