using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_Model
{
    public class Proveidor
    {
        public int Codi { get; set; }
        public String Cif { get; set; }
        public String RaoSocial { get; set; }
        public String LineaAdrecaFacturacio { get; set; }
        public String PersonaContacte { get; set; }
        public String TelefonContacte { get; set; }
        public Municipi Municipi { get; set; }

        public Proveidor() { }
    }
}
