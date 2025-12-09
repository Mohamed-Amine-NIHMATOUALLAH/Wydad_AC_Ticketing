namespace Wydad_AC_Ticketing.Models
{
    public class ZoneStade
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string type { get; set; }
        public int Capacity { get; set; }

        public ZoneStade() { }
        public ZoneStade(int id, string name, string type, int capacity)
        {
            Id = id;
            Name = name;
            this.type = type;
            Capacity = capacity;
        }
        public ZoneStade(string name, string type, int capacity)
        {
            Name = name;
            this.type = type;
            Capacity = capacity;
        }
    }


}
