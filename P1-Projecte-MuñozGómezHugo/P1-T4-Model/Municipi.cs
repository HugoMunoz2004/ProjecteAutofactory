using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_Model
{
    public class Municipi
    {
        public int CodiProvincia { get; set; }
        public int CodiMunicipi { get; set; }
        public String Nom { get; set; }
        public Provincia Provincia { get; set; }

        public Municipi() { }
    }
}
