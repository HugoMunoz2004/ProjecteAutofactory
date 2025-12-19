using System.Collections.Generic;
using System.Data;
using P1_T4_Model;

namespace P1_T4_IDAO
{
    /// <summary>
    /// Defineix el contracte per a les operacions de base de dades relacionades amb els Components.
    /// </summary>
    public interface IDAOComponent
    {
        // --- CRUD BÀSIC ---

        /// <summary>
        /// Elimina un component de la BBDD per la seva ID.
        /// </summary>
        void deleteComponent(int id);

        /// <summary>
        /// Obté un component específic pel seu codi, incloent dades bàsiques i imatge.
        /// </summary>
        Component getComponent(int id);

        /// <summary>
        /// Obté la llista completa de tots els components disponibles.
        /// </summary>
        List<Component> getComponents();

        /// <summary>
        /// Insereix un nou component a la base de dades.
        /// </summary>
        void insertComponent(Component c);

        /// <summary>
        /// Actualitza les dades d'un component existent.
        /// </summary>
        void updateComponent(Component c);

        // --- VALIDACIONS I CONSULTES ESPECÍFIQUES ---

        /// <summary>
        /// Comprova si ja existeix un component amb aquest nom per evitar duplicats.
        /// </summary>
        /// <param name="nom">Nom a comprovar.</param>
        /// <param name="idExcloure">Opcional: ID del component actual (per quan estem editant el mateix).</param>
        bool ExisteixNomComponent(string nom, int idExcloure = 0);

        /// <summary>
        /// Verifica si el component està sent utilitzat en alguna recepta (BOM) de producte.
        /// Útil per impedir l'eliminació si té dependències.
        /// </summary>
        bool ComponentEnUs(int idComponent);

        /// <summary>
        /// Retorna una llista amb els noms dels productes que contenen aquest component.
        /// Serveix per mostrar missatges d'error informatius a l'usuari.
        /// </summary>
        List<string> GetNomsProductesQueUtilitzen(int idComponent);

        // --- GESTIÓ DE PREUS I PROVEÏDORS ---

        /// <summary>
        /// Obté una taula amb els preus que ofereix cada proveïdor per a un component específic.
        /// </summary>
        DataTable getPreusProveidors(int idComponent);

        /// <summary>
        /// Assigna un nou preu d'un proveïdor per a un component.
        /// </summary>
        void InsertPreuProveidor(int idComponent, int idProveidor, decimal preu);

        /// <summary>
        /// Elimina l'oferta de preu d'un proveïdor per a un component.
        /// </summary>
        void DeletePreuProveidor(int idComponent, int idProveidor);

        // --- MESTRES AUXILIARS ---

        /// <summary>
        /// Recupera el llistat de totes les unitats de mesura disponibles (kg, m, u, etc.).
        /// </summary>
        List<UnitatMesura> getUnitatsMesura();
    }
}