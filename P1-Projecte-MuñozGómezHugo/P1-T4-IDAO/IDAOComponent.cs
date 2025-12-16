using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using P1_T4_Model;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Interfície per a les operacions de dades de Components.
    /// </summary>
    public interface IDAOComponent
    {
        /// <summary>
        /// Elimina un component de la BBDD.
        /// </summary>
        /// <param name="id">Codi del component a eliminar.</param>
        void deleteComponent(int id);

        /// <summary>
        /// Obté un component específic pel seu codi.
        /// </summary>
        /// <param name="id">Codi del component.</param>
        /// <returns>L'objecte Component o null si no es troba.</returns>
        Component getComponent(int id);

        /// <summary>
        /// Obté tots els components.
        /// </summary>
        /// <returns>Llista de components.</returns>
        List<Component> getComponents();

        /// <summary>
        /// Insereix un nou component a la BBDD.
        /// </summary>
        /// <param name="c">Objecte component amb les dades.</param>
        void insertComponent(Component c);

        /// <summary>
        /// Actualitza les dades d'un component existent.
        /// </summary>
        /// <param name="c">Objecte component amb les dades actualitzades.</param>
        void updateComponent(Component c);



        bool ExisteixNomComponent(string nom, int idExcloure = 0);


        bool ComponentEnUs(int idComponent);

        DataTable getPreusProveidors(int idComponent);

        void InsertPreuProveidor(int idComponent, int idProveidor, decimal preu);


        void DeletePreuProveidor(int idComponent, int idProveidor);

        List<UnitatMesura> getUnitatsMesura();

        List<string> GetNomsProductesQueUtilitzen(int idComponent);
    }
}
