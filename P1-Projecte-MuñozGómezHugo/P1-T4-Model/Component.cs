using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_Model
{
    public class Component : Item
    {
        public int CodiFabricant { get; set; }
        public decimal PreuMig { get; set; }
        public UnitatMesura UnitatMesura { get; set; }

        public Component() { }
    }
}
