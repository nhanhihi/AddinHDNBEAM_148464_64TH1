namespace AddinHDNBeam_148464_64TH1.Models
{
    public class BeamRebarData
    {
        // Thép trên
        public int TopDiameter { get; set; }
        public int TopCount { get; set; }
        public int TopLayer { get; set; }

        // Thép dưới
        public int BottomDiameter { get; set; }
        public int BottomCount { get; set; }
        public int BottomLayer { get; set; }

        // Thép giá
        public int SideDiameter { get; set; }
        public int SideLayer { get; set; }

        // Đai
        public int StirrupDiameter { get; set; }
        public int StirrupSpacing { get; set; }
    }

    public class AdditionalBarItem
    {
        public int Layer { get; set; }
        public int Diameter { get; set; }
        public int Count { get; set; }
        public string StartSpan { get; set; }
        public string EndSpan { get; set; }
        public double StartLength { get; set; }
        public double EndLength { get; set; }
        public double TotalLength { get; set; }
    }

    public class SupportBarItem
    {
        public int Layer { get; set; }
        public int Diameter { get; set; }
        public int Count { get; set; }
        public string SupportName { get; set; }
        public double LeftLength { get; set; }
        public double RightLength { get; set; }
    }
}