namespace P1_T4_Model
{
    public class Proveidor
    {
        public int Codi { get; set; }
        public string Cif { get; set; }
        public string RaoSocial { get; set; }
        public string LineaAdrecaFacturacio { get; set; }

        // Dades de contacte
        public string PersonaContacte { get; set; }
        public string TelefonContacte { get; set; }

        // Relació
        public Municipi Municipi { get; set; }

        public Proveidor() { }

        public override string ToString() => RaoSocial;
    }
}