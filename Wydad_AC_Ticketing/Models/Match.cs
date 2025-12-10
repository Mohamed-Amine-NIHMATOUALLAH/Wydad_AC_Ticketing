namespace Wydad_AC_Ticketing.Models
{
    public class Match
    {
        public int Id { get; set; }

        public Team TeamHome { get; set; }
        public Team TeamVisitor { get; set; }

        public DateTime MatchDateTime { get; set; }   // Date + Heure

        public string MatchLocation { get; set; }

        public Competition Competition { get; set; }
        public byte[] Photo { get; set; }


        public Match() { }
        public Match(int id, Team teamHome, Team teamVisitor, DateTime matchDateTime, string matchLocation, Competition competition)
        {
            Id = id;
            TeamHome = teamHome;
            TeamVisitor = teamVisitor;
            MatchDateTime = matchDateTime;
            MatchLocation = matchLocation;
            Competition = competition;
        }
        public Match(Team teamHome, Team teamVisitor, DateTime matchDateTime, string matchLocation, Competition competition)
        {
            TeamHome = teamHome;
            TeamVisitor = teamVisitor;
            MatchDateTime = matchDateTime;
            MatchLocation = matchLocation;
            Competition = competition;
        }

    }
}
