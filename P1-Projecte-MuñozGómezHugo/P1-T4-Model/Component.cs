namespace P1_T4_Model
{
    /// <summary>
    /// Representa un material bàsic comprat a proveïdors.
    /// </summary>
    public class Component : Item
    {
        public int CodiFabricant { get; set; }
        public decimal PreuMig { get; set; }
        public int UnitatMesura { get; set; }

        public Component() { }
    }
}