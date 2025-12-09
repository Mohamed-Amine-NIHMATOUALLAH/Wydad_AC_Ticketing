namespace Wydad_AC_Ticketing.Models
{
    public class Competition
    {
        public int id { get; set; }
        public string name { get; set; }
        public byte[] logo { get; set; }
        public string type { get; set; }    // "National", "Club", "International", "Cup Amicale", "Cup"
        public string region { get; set; }  // "Africa", "World", "Morocco"

        public Competition(string Name, byte[] Logo, string Type, string Region)
        {
            name = Name;
            logo = Logo;
            type = Type;
            region = Region;
        }
        public Competition(int ID , string Name, byte[] Logo, string Type, string Region)
        {
            id = ID;
            name = Name;
            logo = Logo;
            type = Type;
            region = Region;
        }

        public Competition() { }
    }
}
