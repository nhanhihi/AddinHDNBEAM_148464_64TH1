using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AddinHDNBeam_148464_64TH1.Models
{
    public class ProjectData
    {
        public string ProjectName { get; set; } = "";
        public string ProjectFolder { get; set; } = "";
        public string AccessFilePath { get; set; } = "";
        public string LengthUnit { get; set; } = "m";
        public string ForceUnit { get; set; } = "kN";
        public string ConcreteGrade { get; set; } = "B25";
        public string SteelGrade { get; set; } = "CB300-V";
    }
}
