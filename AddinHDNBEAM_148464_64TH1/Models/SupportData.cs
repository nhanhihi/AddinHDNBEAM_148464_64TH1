namespace AddinHDNBeam_148464_64TH1.Models
{
    public enum SupportType
    {
        COLUMN,      // Cột
        WALL,        // Tường
        GIRDER       // Dầm chính
    }

    public class SupportData
    {
        public string ElementId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public double Position { get; set; } // Vị trí tính từ đầu dầm liên tục (m)
        public double Width { get; set; }    // Chiều rộng gối tựa dọc trục dầm (m)
        public SupportType Type { get; set; } = SupportType.COLUMN;
    }
}
