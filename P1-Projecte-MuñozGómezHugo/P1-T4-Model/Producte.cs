using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_Model
{
    public class Producte : Item
    {
        public Dictionary<Item, int> ComposicioBOM { get; set; }

        public Producte()
        {
            ComposicioBOM = new Dictionary<Item, int>();
        }
    }
}
