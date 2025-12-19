using P1_T4_Model;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Defineix les operacions de seguretat i control d'accés.
    /// </summary>
    public interface IDAOUsuari
    {
        /// <summary>
        /// Cerca un usuari a la base de dades pel seu nom de login (case-insensitive).
        /// </summary>
        /// <returns>L'objecte Usuari amb el hash de la contrasenya, o null si no existeix.</returns>
        Usuari GetUsuariByLogin(string login);

        /// <summary>
        /// Guarda un registre a la taula d'auditoria amb la data i hora de l'accés.
        /// </summary>
        void RegistrarAcces(string login);

        /// <summary>
        /// Obté la data/hora de l'últim accés registrat al sistema per qualsevol usuari
        /// (excepte el que està fent la consulta, per veure activitat aliena).
        /// </summary>
        string ObtenirUltimAccesGlobal(string elMeuLogin);
    }
}