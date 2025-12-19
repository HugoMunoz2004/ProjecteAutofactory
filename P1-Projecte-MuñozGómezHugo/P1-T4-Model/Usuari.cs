namespace P1_T4_Model
{
    public class Usuari
    {
        public string Login { get; set; }

        /// <summary>
        /// Contrasenya encriptada (Hash BCrypt).
        /// </summary>
        public string PasswordHash { get; set; }

        public string NomComplet { get; set; }
    }
}