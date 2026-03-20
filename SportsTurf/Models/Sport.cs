using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SportsTurf.Models
{
    public class Sport
    {
        public int Id { get; set; }
        public string SportName { get; set; }

        public ICollection<League> Leagues { get; set; }
    }
}
