using Autodesk.Revit.DB;
using AddinHDNBeam_148464_64TH1.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AddinHDNBeam_148464_64TH1.Services
{
    public static class BeamGeometryService
    {
        public static BeamObject AnalyzeBeam(Document doc, FamilyInstance mainBeam)
        {
            BeamObject beamObj = new BeamObject();
            beamObj.MainBeamIds.Add(mainBeam.Id.ToString());
            beamObj.Mark = mainBeam.Name;

            // Lấy kích thước tiết diện dầm chính
            FamilySymbol beamSymbol = mainBeam.Symbol;
            beamObj.Width = GetDimensionParameter(beamSymbol, "b", "B", "Width", "Chiều rộng") * 0.3048; // sang mét
            beamObj.Height = GetDimensionParameter(beamSymbol, "h", "H", "Height", "Chiều cao") * 0.3048; // sang mét

            if (beamObj.Width <= 0) beamObj.Width = 0.3; // Mặc định 300mm
            if (beamObj.Height <= 0) beamObj.Height = 0.6; // Mặc định 600mm

            // Lấy trục dầm chính
            LocationCurve location = mainBeam.Location as LocationCurve;
            if (location == null) return beamObj;
            Curve beamCurve = location.Curve;
            XYZ startPt = beamCurve.GetEndPoint(0);
            XYZ endPt = beamCurve.GetEndPoint(1);

            // 1. Quét tìm Gối Đỡ (Cột chịu lực)
            List<SupportData> supports = DetectSupports(doc, beamCurve, startPt, endPt);
            beamObj.Supports = supports.OrderBy(s => s.Position).ToList();

            // 2. Quét tìm Dầm Phụ giao cắt
            List<SecondaryBeamData> secondaryBeams = DetectSecondaryBeams(doc, mainBeam, beamCurve, startPt, endPt);
            beamObj.SecondaryBeams = secondaryBeams.OrderBy(b => b.Position).ToList();

            // 3. Tự động chia các nhịp dầm (Spans)
            beamObj.Spans = GenerateSpans(beamObj.Supports);

            return beamObj;
        }

        private static List<SupportData> DetectSupports(Document doc, Curve beamCurve, XYZ startPt, XYZ endPt)
        {
            List<SupportData> list = new List<SupportData>();

            // Lấy tất cả cột kết cấu trong mô hình
            List<FamilyInstance> columns = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_StructuralColumns)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>()
                .ToList();

            double beamZ = (startPt.Z + endPt.Z) / 2.0;

            foreach (FamilyInstance col in columns)
            {
                LocationPoint colLoc = col.Location as LocationPoint;
                if (colLoc == null) continue;

                XYZ colPt = colLoc.Point;

                // Chiếu điểm của cột lên đường trục dầm
                IntersectionResult intersect = beamCurve.Project(colPt);
                if (intersect == null) continue;

                XYZ projPt = intersect.XYZPoint;
                double distXY = new XYZ(colPt.X, colPt.Y, 0).DistanceTo(new XYZ(projPt.X, projPt.Y, 0));

                // BoundingBox của cột
                BoundingBoxXYZ colBox = col.get_BoundingBox(null);
                double colWidthFeet = 1.5; // Mặc định 450mm

                if (colBox != null)
                {
                    double dx = colBox.Max.X - colBox.Min.X;
                    double dy = colBox.Max.Y - colBox.Min.Y;
                    colWidthFeet = Math.Max(dx, dy); // Lấy kích thước lớn nhất làm chiều rộng gối
                }

                // Nếu cột nằm đủ gần trục dầm trong mặt phẳng XY (cho phép dung sai rộng hơn)
                double maxAllowableDistance = Math.Max(colWidthFeet * 1.5, 2.5); // Tối thiểu 2.5 feet (750mm)
                if (distXY <= maxAllowableDistance)
                {
                    // Kiểm tra cao độ của cột so với dầm (nằm trong phạm vi chiều cao 1 tầng ~ 3m / 10 feet)
                    if (Math.Abs(colPt.Z - beamZ) < 10.0)
                    {
                        SupportData support = new SupportData
                        {
                            ElementId = col.Id.ToString(),
                            Name = col.Name,
                            Position = startPt.DistanceTo(projPt) * 0.3048, // Đổi sang mét
                            Width = colWidthFeet * 0.3048, // Đổi sang mét
                            Type = SupportType.COLUMN
                        };
                        list.Add(support);
                    }
                }
            }

            // Nếu không quét được cột nào (trường hợp dầm vẽ tự do), tự động tạo 2 gối giả ở 2 đầu dầm
            if (list.Count < 2)
            {
                list.Clear();
                list.Add(new SupportData
                {
                    ElementId = "StartDummy",
                    Name = "Gối Biên A",
                    Position = 0,
                    Width = 0.4,
                    Type = SupportType.COLUMN
                });
                list.Add(new SupportData
                {
                    ElementId = "EndDummy",
                    Name = "Gối Biên B",
                    Position = beamCurve.Length * 0.3048,
                    Width = 0.4,
                    Type = SupportType.COLUMN
                });
            }

            return list;
        }

        private static List<SecondaryBeamData> DetectSecondaryBeams(
            Document doc, 
            FamilyInstance mainBeam, 
            Curve beamCurve, 
            XYZ startPt, 
            XYZ endPt)
        {
            List<SecondaryBeamData> list = new List<SecondaryBeamData>();

            // Lấy tất cả dầm kết cấu trong mô hình
            List<FamilyInstance> allBeams = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_StructuralFraming)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>()
                .ToList();

            XYZ mainDir = (endPt - startPt).Normalize();

            foreach (FamilyInstance otherBeam in allBeams)
            {
                if (otherBeam.Id == mainBeam.Id) continue;

                LocationCurve otherLoc = otherBeam.Location as LocationCurve;
                if (otherLoc == null) continue;

                Curve otherCurve = otherLoc.Curve;

                // Tìm điểm giao cắt
                IntersectionResultArray results;
                SetComparisonResult compare = beamCurve.Intersect(otherCurve, out results);

                if (compare == SetComparisonResult.Overlap && results != null && results.Size > 0)
                {
                    XYZ intersectPt = results.get_Item(0).XYZPoint;

                    // Tính góc giao cắt để loại bỏ các dầm song song / collinear
                    XYZ otherStart = otherCurve.GetEndPoint(0);
                    XYZ otherEnd = otherCurve.GetEndPoint(1);
                    XYZ otherDir = (otherEnd - otherStart).Normalize();

                    double dot = Math.Abs(mainDir.DotProduct(otherDir));
                    if (dot > 0.95) continue; // Bỏ qua nếu song song hoặc lệch góc quá ít

                    // Tính chiều rộng dầm phụ
                    FamilySymbol otherSymbol = otherBeam.Symbol;
                    double widthM = GetDimensionParameter(otherSymbol, "b", "B", "Width", "Chiều rộng") * 0.3048;
                    if (widthM <= 0) widthM = 0.22; // Mặc định dầm phụ 220mm

                    SecondaryBeamData secBeam = new SecondaryBeamData
                    {
                        ElementId = otherBeam.Id.ToString(),
                        Name = otherBeam.Name,
                        Position = startPt.DistanceTo(intersectPt) * 0.3048,
                        Width = widthM
                    };
                    list.Add(secBeam);
                }
            }

            return list;
        }

        private static List<SpanData> GenerateSpans(List<SupportData> sortedSupports)
        {
            List<SpanData> spans = new List<SpanData>();

            if (sortedSupports == null || sortedSupports.Count < 2) return spans;

            for (int i = 0; i < sortedSupports.Count - 1; i++)
            {
                SupportData left = sortedSupports[i];
                SupportData right = sortedSupports[i + 1];

                double lengthTimTim = right.Position - left.Position;
                double clearLength = lengthTimTim - (left.Width / 2.0) - (right.Width / 2.0);

                if (clearLength <= 0) clearLength = lengthTimTim * 0.9; // Phòng lỗi hình học chồng lấn

                SpanData span = new SpanData
                {
                    SpanIndex = i + 1,
                    Length = lengthTimTim,
                    ClearLength = clearLength,
                    LeftSupportId = left.ElementId,
                    RightSupportId = right.ElementId
                };

                // Gán cấu hình thép mặc định cho từng nhịp dầm
                span.RebarData = new BeamRebarData
                {
                    TopDiameter = 18,
                    TopCount = 4,
                    BottomDiameter = 20,
                    BottomCount = 4,
                    SideDiameter = 10,
                    SideLayer = 1,
                    StirrupDiameter = 10,
                    StirrupSpacing = 200
                };

                spans.Add(span);
            }

            return spans;
        }

        private static double GetDimensionParameter(FamilySymbol symbol, params string[] names)
        {
            foreach (string name in names)
            {
                Parameter p = symbol.LookupParameter(name);
                if (p != null) return p.AsDouble();
            }
            return 0;
        }
    }
}
