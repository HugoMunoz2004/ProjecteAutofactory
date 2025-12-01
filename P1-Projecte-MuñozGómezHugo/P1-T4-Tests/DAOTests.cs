using Microsoft.VisualStudio.TestTools.UnitTesting;
using P1_T4_Model;
using P1_T4_DAOOracle;
using System.Linq;
using System;

namespace P1_T4_Tests
{
    [TestClass]
    public class DAOTests
    {
        [TestMethod]
        [Description("Comprova que getProveidors carrega correctament el Municipi i la Província.")]
        public void Test_01_Proveidor_Get()
        {
            OracleSQLFactory.getUWO(uow =>
            {
                var llistaProveidors = uow.Proveedors.getProveidors();
                Assert.IsNotNull(llistaProveidors, "La llista de proveïdors és nul·la.");
                Assert.IsTrue(llistaProveidors.Count > 0, "No s'ha trobat cap proveïdor (o la BBDD és buida).");

                Proveidor primerProveidor = llistaProveidors[0];
                Assert.IsNotNull(primerProveidor.Municipi, "El Municipi del proveïdor és nul (el JOIN ha fallat).");
                Assert.IsNotNull(primerProveidor.Municipi.Provincia, "La Província del Municipi és nul·la (el segon JOIN ha fallat).");
            });
        }

        [TestMethod]
        [Description("Comprova que InsertComponent i GetComponent funcionen correctament.")]
        public void Test_02_Component_Insert_i_Get()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    var nouComponent = new Component
                    {
                        Codi = 99999,
                        Nom = "Component de Test (Test_02)",
                        Descripcio = "Això és un test automàtic",
                        Stock = 123,
                        CodiFabricant = 789,
                        UrlFoto = "test.jpg",
                        UnitatMesura = UnitatMesura.Unitats
                    };
                    uow.Components.insertComponent(nouComponent);
                    Component componentDeLaBBDD = uow.Components.getComponent(99999);

                    Assert.IsNotNull(componentDeLaBBDD, "El component és nul (getComponent ha fallat).");
                    Assert.AreEqual("Component de Test (Test_02)", componentDeLaBBDD.Nom, "El Nom no coincideix.");
                    Assert.AreEqual(123, componentDeLaBBDD.Stock, "L'Stock no coincideix.");
                    Assert.AreEqual(UnitatMesura.Unitats, componentDeLaBBDD.UnitatMesura, "La Unitat de Mesura no coincideix.");

                    throw new Exception("Test finalitzat correctament. Forçant Rollback.");
                });
            }
            catch (Exception ex)
            {
                if (ex.Message != "Test finalitzat correctament. Forçant Rollback.")
                {
                    throw;
                }
            }
        }

        [TestMethod]
        [Description("Comprova InsertProducte amb un BOM i GetProducte.")]
        public void Test_03_Producte_Insert_i_Get_BOM()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    var componentPerBOM = new Component
                    {
                        Codi = 77777,
                        Nom = "Tornillo de Test BOM",
                        Descripcio = "Component per provar el BOM",
                        Stock = 500,
                        CodiFabricant = 100,
                        UrlFoto = "tornillo.jpg",
                        UnitatMesura = UnitatMesura.Unitats
                    };
                    uow.Components.insertComponent(componentPerBOM);

                    var nouProducte = new Producte
                    {
                        Codi = 88888,
                        Nom = "Producte de Test (Test_03)",
                        Descripcio = "Producte per provar el BOM",
                        Stock = 50,
                        UrlFoto = "prod.jpg"
                    };
                    nouProducte.ComposicioBOM.Add(componentPerBOM, 5);

                    uow.Productes.insertProducte(nouProducte);
                    Producte producteDeLaBBDD = uow.Productes.getProducte(88888);

                    Assert.IsNotNull(producteDeLaBBDD, "El producte és nul (getProducte ha fallat).");
                    Assert.AreEqual("Producte de Test (Test_03)", producteDeLaBBDD.Nom);
                    Assert.AreEqual(1, producteDeLaBBDD.ComposicioBOM.Count, "El BOM no té 1 element.");
                    Assert.AreEqual(77777, producteDeLaBBDD.ComposicioBOM.Keys.First().Codi, "El Codi de l'item al BOM no és 77777.");
                    Assert.AreEqual(5, producteDeLaBBDD.ComposicioBOM.Values.First(), "La quantitat del BOM no és 5.");

                    throw new Exception("Test finalitzat correctament. Forçant Rollback.");
                });
            }
            catch (Exception ex)
            {
                if (ex.Message != "Test finalitzat correctament. Forçant Rollback.")
                {
                    throw;
                }
            }
        }

        [TestMethod]
        [Description("Comprova el cicle de vida sencer: Insert, Update i Delete.")]
        public void Test_04_Component_Update_i_Delete()
        {
            int codiTest = 55555;
            string nomInicial = "Component per UPDATE";
            string nomActualitzat = "NOM ACTUALITZAT CORRECTAMENT";

            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    var nouComponent = new Component
                    {
                        Codi = codiTest,
                        Nom = nomInicial,
                        Descripcio = "Provant UPDATE i DELETE",
                        Stock = 10,
                        CodiFabricant = 1,
                        UrlFoto = "test.jpg",
                        UnitatMesura = UnitatMesura.Peça
                    };
                    uow.Components.insertComponent(nouComponent);

                    Component componentDeLaBBDD = uow.Components.getComponent(codiTest);
                    componentDeLaBBDD.Nom = nomActualitzat;
                    componentDeLaBBDD.Stock = 99;

                    uow.Components.updateComponent(componentDeLaBBDD);

                    var componentActualitzat = uow.Components.getComponent(codiTest);

                    Assert.IsNotNull(componentActualitzat, "L'UPDATE ha fallat.");
                    Assert.AreEqual(nomActualitzat, componentActualitzat.Nom, "El Nom no s'ha actualitzat.");
                    Assert.AreEqual(99, componentActualitzat.Stock, "L'Stock no s'ha actualitzat.");

                    uow.Components.deleteComponent(codiTest);
                    var componentEsborrat = uow.Components.getComponent(codiTest);

                    Assert.IsNull(componentEsborrat, "El component no s'ha esborrat correctament.");

                    throw new Exception("Test finalitzat correctament. Forçant Rollback.");
                });
            }
            catch (Exception ex)
            {
                if (ex.Message != "Test finalitzat correctament. Forçant Rollback.")
                {
                    throw;
                }
            }
        }
    }
}