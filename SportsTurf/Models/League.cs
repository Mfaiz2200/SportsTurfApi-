using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SportsTurf.Models
{
    public class League
    {
        public int Id { get; set; }
        public int SportId { get; set; }
        public Sport Sport { get; set; }
        public string LeagueName { get; set; }


        public ICollection<Team> Teams { get; set; }
    }
}
