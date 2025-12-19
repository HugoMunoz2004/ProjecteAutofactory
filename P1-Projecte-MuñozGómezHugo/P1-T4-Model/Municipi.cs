namespace P1_T4_Model
{
    public class Municipi
    {
        public int CodiProvincia { get; set; }
        public int CodiMunicipi { get; set; }
        public string Nom { get; set; }

        // Relació de navegació
        public Provincia Provincia { get; set; }

        public Municipi() { }

        public override string ToString() => Nom;
    }
}