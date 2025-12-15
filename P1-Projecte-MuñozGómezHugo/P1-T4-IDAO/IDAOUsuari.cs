using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace P1_T4_IDAO
{
    public interface IDAOUsuari
    {
        /// <summary>
        /// Recupera un usuari pel seu login. Retorna null si no existeix.
        /// </summary>
        Usuari GetUsuariByLogin(string login);

        void RegistrarAcces(string login);

        string ObtenirUltimAccesGlobal(string elMeuLogin);
    }
}
