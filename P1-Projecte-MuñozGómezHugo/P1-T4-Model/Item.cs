using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_Model
{
    public abstract class Item
    {
        public int Codi { get; set; }
        public String Nom { get; set; }
        public String Descripcio { get; set; }
        public int Stock { get; set; }
        public string UrlFoto { get; set; }

        public Item() { }
    }
}
