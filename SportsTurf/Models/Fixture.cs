using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SportsTurf.Models
{
    public class Fixture
    {
        public string TeamA { get; set; }
        public string? TeamB { get; set; }
        public int? ScoreA { get; set; }
        public int? ScoreB { get; set; }
        public string StatusOrTime { get; set; }
    }
}
