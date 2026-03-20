using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SportsTurf.Models
{
    public class Team
    {
        public int Id { get; set; }
        public int LeagueId { get; set; }
        public League League { get; set; }
        public string Name { get; set; }

        public ICollection<UsersTeam> UserTeams { get; set; }




    }
}
