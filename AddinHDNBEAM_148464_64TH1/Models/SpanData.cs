namespace AddinHDNBeam_148464_64TH1.Models
{
    public class SpanData
    {
        public int SpanIndex { get; set; }
        public double Length { get; set; }        // Chiều dài tim-tim nhịp dầm (m)
        public double ClearLength { get; set; }   // Chiều dài thông thủy nhịp dầm (m)
        public string LeftSupportId { get; set; } = string.Empty;
        public string RightSupportId { get; set; } = string.Empty;

        // Chiều dài các phân vùng đai (m)
        public double L1 { get; set; }
        public double L2 { get; set; }
        public double L3 { get; set; }

        // Khoảng cách đai các phân vùng (mm)
        public int S1 { get; set; } = 100;
        public int S2 { get; set; } = 200;
        public int S3 { get; set; } = 100;
        
        // Cấu hình cốt thép dọc cụ thể cho nhịp này
        public BeamRebarData RebarData { get; set; } = new BeamRebarData();
    }
}
