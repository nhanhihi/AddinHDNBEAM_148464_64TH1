using System.Collections.Generic;

namespace AddinHDNBeam_148464_64TH1.Models
{
    public class BeamObject
    {
        // Danh sách Element ID của các đoạn dầm Revit ghép lại thành dầm liên tục
        public List<string> MainBeamIds { get; set; } = new List<string>();
        
        public string Mark { get; set; } = string.Empty;
        public double Width { get; set; }  // Chiều rộng tiết diện dầm (m)
        public double Height { get; set; } // Chiều cao tiết diện dầm (m)
        
        // Danh sách gối đỡ, dầm phụ và nhịp cấu thành
        public List<SupportData> Supports { get; set; } = new List<SupportData>();
        public List<SecondaryBeamData> SecondaryBeams { get; set; } = new List<SecondaryBeamData>();
        public List<SpanData> Spans { get; set; } = new List<SpanData>();

        public void AddSpan(SpanData span)
        {
            Spans.Add(span);
        }

        public void AddSupport(SupportData support)
        {
            Supports.Add(support);
        }

        public void AddSecondaryBeam(SecondaryBeamData secondaryBeam)
        {
            SecondaryBeams.Add(secondaryBeam);
        }
    }
}
