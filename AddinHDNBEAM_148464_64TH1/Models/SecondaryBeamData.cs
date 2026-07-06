namespace AddinHDNBeam_148464_64TH1.Models
{
    public class SecondaryBeamData
    {
        public string ElementId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public double Position { get; set; } // Vị trí giao cắt tính từ đầu dầm liên tục (m)
        public double Width { get; set; }    // Chiều rộng của dầm phụ (m)
    }
}
