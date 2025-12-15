using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_Model
{
    public class Usuari
    {
        public string Login { get; set; }
        public string PasswordHash { get; set; } // Guardarem el hash, no la pass plana
        public string NomComplet { get; set; }
    }
}
