using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using AddinHDNBeam_148464_64TH1.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AddinHDNBeam_148464_64TH1.Services
{
    public static class RebarCreateService
    {
        public static void CreateBeamMainBars(
            Document doc,
            FamilyInstance beam,
            int topCount,
            int topDiameter,
            string topTypeName,
            double topNeoLyLeft,
            double topNeoLxLeft,
            double topNeoLyRight,
            int topLayerNum,
            int bottomCount,
            int bottomDiameter,
            string bottomTypeName,
            double bottomNeoLyLeft,
            double bottomNeoLxLeft,
            double bottomNeoLyRight,
            int bottomLayerNum)
        {
            LocationCurve location = beam.Location as LocationCurve;

            if (location == null)
            {
                return;
            }

            Curve beamCurve = location.Curve;

            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);

            XYZ beamDir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = beamDir.CrossProduct(up).Normalize();

            RebarBarType topType = GetRebarBarType(doc, topDiameter);
            RebarBarType bottomType = GetRebarBarType(doc, bottomDiameter);

            if (topType == null || bottomType == null)
            {
                Autodesk.Revit.UI.TaskDialog.Show(
                    "HDNBEAM",
                    "Không tìm thấy RebarBarType phù hợp.");
                return;
            }

            BoundingBoxXYZ box = beam.get_BoundingBox(null);

            if (box == null)
            {
                return;
            }

            double cover = MmToFt(45);
            double beamWidthFt = GetBeamWidth(beam);

            // Vẽ thép dọc trên
            if (topLayerNum == 2 && topCount > 2)
            {
                int layer1Count = (topCount + 1) / 2;
                int layer2Count = topCount - layer1Count;

                double topZ1 = box.Max.Z - cover;
                double topSpacing = MmToFt(30) + GetBarDiameter(topType);
                double topZ2 = topZ1 - topSpacing;

                CreateBarsByType(doc, beam, topType, p0, p1, side, beamDir, topZ1, layer1Count, topTypeName, topNeoLyLeft, beamWidthFt, "TopMain");
                CreateBarsByType(doc, beam, topType, p0, p1, side, beamDir, topZ2, layer2Count, topTypeName, topNeoLyLeft, beamWidthFt, "TopMain");
            }
            else
            {
                double topZ = box.Max.Z - cover;
                CreateBarsByType(doc, beam, topType, p0, p1, side, beamDir, topZ, topCount, topTypeName, topNeoLyLeft, beamWidthFt, "TopMain");
            }

            // Vẽ thép dọc dưới
            if (bottomLayerNum == 2 && bottomCount > 2)
            {
                int layer1Count = (bottomCount + 1) / 2;
                int layer2Count = bottomCount - layer1Count;

                double bottomZ1 = box.Min.Z + cover;
                double bottomSpacing = MmToFt(30) + GetBarDiameter(bottomType);
                double bottomZ2 = bottomZ1 + bottomSpacing;

                CreateBarsByType(doc, beam, bottomType, p0, p1, side, beamDir, bottomZ1, layer1Count, bottomTypeName, bottomNeoLyLeft, beamWidthFt, "BottomMain");
                CreateBarsByType(doc, beam, bottomType, p0, p1, side, beamDir, bottomZ2, layer2Count, bottomTypeName, bottomNeoLyLeft, beamWidthFt, "BottomMain");
            }
            else
            {
                double bottomZ = box.Min.Z + cover;
                CreateBarsByType(doc, beam, bottomType, p0, p1, side, beamDir, bottomZ, bottomCount, bottomTypeName, bottomNeoLyLeft, beamWidthFt, "BottomMain");
            }
        }

        private static void CreateBarsByType(
            Document doc,
            FamilyInstance beam,
            RebarBarType barType,
            XYZ p0,
            XYZ p1,
            XYZ side,
            XYZ beamDir,
            double z,
            int count,
            string typeName,
            double neoLyLeftMm,
            double beamWidthFt,
            string role)
        {
            double cover = MmToFt(45);
            double barRadius = GetBarDiameter(barType) / 2.0;
            // Chiều rộng rải cốt thép nằm gọn trong cốt đai
            double clearWidth = beamWidthFt - 2 * cover - 2 * barRadius - MmToFt(10);
            if (clearWidth < 0.1) clearWidth = beamWidthFt * 0.6;

            double startOffset = 0;
            double actualSpacing = 0;

            if (count > 1)
            {
                actualSpacing = clearWidth / (count - 1);
                startOffset = -clearWidth / 2.0;
            }

            for (int i = 0; i < count; i++)
            {
                double offset = startOffset + i * actualSpacing;

                XYZ start = new XYZ(p0.X, p0.Y, z) + side * offset;
                XYZ end = new XYZ(p1.X, p1.Y, z) + side * offset;

                List<Curve> curves = new List<Curve>();

                if (typeName == "M_17A")
                {
                    double neoLyLeft = MmToFt(neoLyLeftMm);

                    XYZ a = start + XYZ.BasisZ * (-neoLyLeft);
                    XYZ b = start;
                    XYZ c = end;

                    AddLineIfValid(curves, a, b);
                    AddLineIfValid(curves, b, c);
                }
                else if (typeName == "M_17B")
                {
                    double neoLy = MmToFt(neoLyLeftMm);

                    XYZ a = start;
                    XYZ b = end;
                    XYZ c = end + XYZ.BasisZ * (-neoLy);

                    AddLineIfValid(curves, a, b);
                    AddLineIfValid(curves, b, c);
                }
                else
                {
                    AddLineIfValid(curves, start, end);
                }

                Rebar rebar = Rebar.CreateFromCurves(
                    doc,
                    RebarStyle.Standard,
                    barType,
                    null,
                    null,
                    beam,
                    side,
                    curves,
                    RebarHookOrientation.Left,
                    RebarHookOrientation.Right,
                    true,
                    true);

                rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set(role);
            }
        }
        private static void AddLineIfValid(List<Curve> curves, XYZ p1, XYZ p2)
        {
            if (p1.DistanceTo(p2) > 0.001)
            {
                curves.Add(Line.CreateBound(p1, p2));
            }
        }

        public static void CreateBeamStirrups(
     Document doc,
     FamilyInstance beam,
     int stirrupDiameter,
     double spacingMm)
        {
            LocationCurve location = beam.Location as LocationCurve;

            if (location == null)
            {
                return;
            }

            Curve beamCurve = location.Curve;

            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);

            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);

            if (box == null)
            {
                return;
            }

            RebarBarType stirrupType = GetRebarBarType(doc, stirrupDiameter);

            if (stirrupType == null)
            {
                Autodesk.Revit.UI.TaskDialog.Show(
                    "HDNBEAM",
                    "Không tìm thấy loại thép đai Ø" + stirrupDiameter);
                return;
            }

            double cover = MmToFt(40);
            double spacing = MmToFt(spacingMm);

            double width = MmToFt(250);
            double height = (box.Max.Z - box.Min.Z) - 2 * cover;

            if (height <= MmToFt(50))
            {
                Autodesk.Revit.UI.TaskDialog.Show(
                    "HDNBEAM",
                    "Chiều cao đai không hợp lệ.");
                return;
            }

            double length = beamCurve.Length;
            int number = (int)(length / spacing);

            if (number < 2)
            {
                return;
            }

            for (int i = 1; i < number; i++)
            {
                XYZ center = p0 + dir * (i * spacing);

                double zBottom = box.Min.Z + cover;
                double zTop = box.Max.Z - cover;

                XYZ a = center - side * width / 2 + new XYZ(0, 0, zBottom - center.Z);
                XYZ b = center + side * width / 2 + new XYZ(0, 0, zBottom - center.Z);
                XYZ c = center + side * width / 2 + new XYZ(0, 0, zTop - center.Z);
                XYZ d = center - side * width / 2 + new XYZ(0, 0, zTop - center.Z);

                List<Curve> curves = new List<Curve>
        {
            Line.CreateBound(a, b),
            Line.CreateBound(b, c),
            Line.CreateBound(c, d),
            Line.CreateBound(d, a)
        };

                Rebar rebar = Rebar.CreateFromCurves(
                    doc,
                    RebarStyle.StirrupTie,
                    stirrupType,
                    null,
                    null,
                    beam,
                    dir,
                    curves,
                    RebarHookOrientation.Left,
                    RebarHookOrientation.Right,
                    true,
                    true);
                rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("Stirrup");
            }
        }

        public static void CreateBeamStirrupsMultiSpan(
            Document doc,
            FamilyInstance beam,
            BeamObject beamObj)
        {
            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            Curve beamCurve = location.Curve;
            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);

            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box == null) return;

            double cover = MmToFt(40);
            double width = MmToFt(beamObj.Width * 1000.0);
            double height = (box.Max.Z - box.Min.Z) - 2 * cover;

            if (height <= MmToFt(50)) return;

            foreach (var span in beamObj.Spans)
            {
                RebarBarType stirrupType = GetRebarBarType(doc, span.RebarData.StirrupDiameter);
                if (stirrupType == null) continue;

                int leftIdx = span.SpanIndex - 1;
                int rightIdx = span.SpanIndex;

                if (leftIdx < 0 || rightIdx >= beamObj.Supports.Count) continue;

                var leftSupport = beamObj.Supports[leftIdx];
                var rightSupport = beamObj.Supports[rightIdx];

                double leftClearStart = leftSupport.Position + (leftSupport.Width / 2.0);
                double rightClearEnd = rightSupport.Position - (rightSupport.Width / 2.0);

                // Phân vùng 1: L1
                double l1Limit = leftClearStart + span.L1;
                double step1 = span.S1 > 0 ? (span.S1 / 1000.0) : 0.15;
                for (double x = leftClearStart; x < l1Limit; x += step1)
                {
                    CreateSingleStirrup(doc, beam, stirrupType, p0, dir, side, x, width, height, box.Min.Z + cover, box.Max.Z - cover);
                }

                // Phân vùng 2: L2
                double l2Limit = rightClearEnd - span.L3;
                double step2 = span.S2 > 0 ? (span.S2 / 1000.0) : 0.20;
                for (double x = l1Limit; x < l2Limit; x += step2)
                {
                    CreateSingleStirrup(doc, beam, stirrupType, p0, dir, side, x, width, height, box.Min.Z + cover, box.Max.Z - cover);
                }

                // Phân vùng 3: L3
                double step3 = span.S3 > 0 ? (span.S3 / 1000.0) : 0.15;
                for (double x = l2Limit; x <= rightClearEnd; x += step3)
                {
                    CreateSingleStirrup(doc, beam, stirrupType, p0, dir, side, x, width, height, box.Min.Z + cover, box.Max.Z - cover);
                }
            }
        }

        public static void CreateSupportTopBars(
            Document doc,
            FamilyInstance beam,
            BeamObject beamObj,
            List<SupportBarItem> supportBarItems)
        {
            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            Curve beamCurve = location.Curve;
            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);
            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box == null) return;

            double cover = MmToFt(45);

            foreach (var item in supportBarItems)
            {
                int supportIdx = 0;
                try
                {
                    string numPart = item.SupportName.Split(' ')[1];
                    supportIdx = int.Parse(numPart) - 1;
                }
                catch { continue; }

                if (supportIdx < 0 || supportIdx >= beamObj.Supports.Count) continue;

                var support = beamObj.Supports[supportIdx];

                double extendLeft = MmToFt(item.LeftLength);
                double extendRight = MmToFt(item.RightLength);

                double startPosMeter = support.Position - (extendLeft * 0.3048);
                double endPosMeter = support.Position + (extendRight * 0.3048);

                double beamLengthMeter = beamCurve.Length * 0.3048;
                if (startPosMeter < 0) startPosMeter = 0.05;
                if (endPosMeter > beamLengthMeter) endPosMeter = beamLengthMeter - 0.05;

                double startFt = startPosMeter / 0.3048;
                double endFt = endPosMeter / 0.3048;

                RebarBarType barType = GetRebarBarType(doc, item.Diameter);
                if (barType == null) continue;

                double z = box.Max.Z - cover - (item.Layer - 1) * (MmToFt(30) + GetBarDiameter(barType));
                double beamWidthFt = GetBeamWidth(beam);
                double barRadius = GetBarDiameter(barType) / 2.0;
                double clearWidth = beamWidthFt - 2 * cover - 2 * barRadius - MmToFt(10);
                if (clearWidth < 0.1) clearWidth = beamWidthFt * 0.6;

                double startOffset = 0;
                double actualSpacing = 0;
                if (item.Count > 1)
                {
                    actualSpacing = clearWidth / (item.Count - 1);
                    startOffset = -clearWidth / 2.0;
                }

                for (int j = 0; j < item.Count; j++)
                {
                    double offset = startOffset + j * actualSpacing;
                    XYZ startPt = p0 + dir * startFt + new XYZ(0, 0, z - p0.Z) + side * offset;
                    XYZ endPt = p0 + dir * endFt + new XYZ(0, 0, z - p0.Z) + side * offset;

                    List<Curve> curves = new List<Curve> { Line.CreateBound(startPt, endPt) };

                    Rebar rebar = Rebar.CreateFromCurves(
                        doc,
                        RebarStyle.Standard,
                        barType,
                        null,
                        null,
                        beam,
                        side,
                        curves,
                        RebarHookOrientation.Left,
                        RebarHookOrientation.Right,
                        true,
                        true);
                    rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("TopAdd");
                }
            }
        }

        public static void CreateSpanBottomBars(
            Document doc,
            FamilyInstance beam,
            BeamObject beamObj,
            List<AdditionalBarItem> bottomBarItems)
        {
            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            Curve beamCurve = location.Curve;
            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);
            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box == null) return;

            double cover = MmToFt(45);

            foreach (var item in bottomBarItems)
            {
                int startSpanIdx = 0;
                int endSpanIdx = 0;
                try
                {
                    startSpanIdx = int.Parse(item.StartSpan.Replace("Nhịp ", "")) - 1;
                    endSpanIdx = int.Parse(item.EndSpan.Replace("Nhịp ", "")) - 1;
                }
                catch { continue; }

                if (startSpanIdx < 0 || endSpanIdx < startSpanIdx || endSpanIdx >= beamObj.Spans.Count) continue;

                var leftSupport = beamObj.Supports[startSpanIdx];
                double leftClearStart = leftSupport.Position + (leftSupport.Width / 2.0);
                double startPosMeter = leftClearStart + (item.StartLength / 1000.0);

                var rightSupport = beamObj.Supports[endSpanIdx + 1];
                double rightClearEnd = rightSupport.Position - (rightSupport.Width / 2.0);
                double endPosMeter = rightClearEnd - (item.EndLength / 1000.0);

                double startFt = startPosMeter / 0.3048;
                double endFt = endPosMeter / 0.3048;

                RebarBarType barType = GetRebarBarType(doc, item.Diameter);
                if (barType == null) continue;

                double z = box.Min.Z + cover + (item.Layer - 1) * (MmToFt(30) + GetBarDiameter(barType));
                double beamWidthFt = GetBeamWidth(beam);
                double barRadius = GetBarDiameter(barType) / 2.0;
                double clearWidth = beamWidthFt - 2 * cover - 2 * barRadius - MmToFt(10);
                if (clearWidth < 0.1) clearWidth = beamWidthFt * 0.6;

                double startOffset = 0;
                double actualSpacing = 0;
                if (item.Count > 1)
                {
                    actualSpacing = clearWidth / (item.Count - 1);
                    startOffset = -clearWidth / 2.0;
                }

                for (int j = 0; j < item.Count; j++)
                {
                    double offset = startOffset + j * actualSpacing;
                    XYZ startPt = p0 + dir * startFt + new XYZ(0, 0, z - p0.Z) + side * offset;
                    XYZ endPt = p0 + dir * endFt + new XYZ(0, 0, z - p0.Z) + side * offset;

                    List<Curve> curves = new List<Curve> { Line.CreateBound(startPt, endPt) };

                    Rebar rebar = Rebar.CreateFromCurves(
                        doc,
                        RebarStyle.Standard,
                        barType,
                        null,
                        null,
                        beam,
                        side,
                        curves,
                        RebarHookOrientation.Left,
                        RebarHookOrientation.Right,
                        true,
                        true);
                    rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("BottomAdd");
                }
            }
        }

        private static void CreateSingleStirrup(
            Document doc,
            FamilyInstance beam,
            RebarBarType stirrupType,
            XYZ p0,
            XYZ dir,
            XYZ side,
            double xMeter,
            double widthFt,
            double heightFt,
            double zBottom,
            double zTop)
        {
            double xFt = xMeter / 0.3048;
            XYZ center = p0 + dir * xFt;

            XYZ a = center - side * widthFt / 2 + new XYZ(0, 0, zBottom - center.Z);
            XYZ b = center + side * widthFt / 2 + new XYZ(0, 0, zBottom - center.Z);
            XYZ c = center + side * widthFt / 2 + new XYZ(0, 0, zTop - center.Z);
            XYZ d = center - side * widthFt / 2 + new XYZ(0, 0, zTop - center.Z);

            List<Curve> curves = new List<Curve>
            {
                Line.CreateBound(a, b),
                Line.CreateBound(b, c),
                Line.CreateBound(c, d),
                Line.CreateBound(d, a)
            };

            Rebar rebar = Rebar.CreateFromCurves(
                doc,
                RebarStyle.StirrupTie,
                stirrupType,
                null,
                null,
                beam,
                dir,
                curves,
                RebarHookOrientation.Left,
                RebarHookOrientation.Right,
                true,
                true);
            rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("Stirrup");
        }

        private static double GetBeamWidth(FamilyInstance beam)
        {
            string[] names = { "b", "B", "Width", "Chiều rộng", "b_width" };
            foreach (string name in names)
            {
                // 1. Tìm trên FamilyInstance trước (Instance Parameter)
                Parameter p = beam.LookupParameter(name);
                if (p != null && p.HasValue)
                {
                    return p.AsDouble();
                }

                // 2. Tìm trên FamilySymbol sau (Type Parameter)
                p = beam.Symbol.LookupParameter(name);
                if (p != null && p.HasValue)
                {
                    return p.AsDouble();
                }
            }

            // Fallback: tính hình học vuông góc trục dầm
            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box != null)
            {
                LocationCurve location = beam.Location as LocationCurve;
                if (location != null)
                {
                    XYZ p0 = location.Curve.GetEndPoint(0);
                    XYZ p1 = location.Curve.GetEndPoint(1);
                    XYZ dir = (p1 - p0).Normalize();
                    XYZ side = dir.CrossProduct(XYZ.BasisZ).Normalize();
                    
                    double dx = box.Max.X - box.Min.X;
                    double dy = box.Max.Y - box.Min.Y;
                    double widthVal = Math.Abs(dx * side.X) + Math.Abs(dy * side.Y);
                    if (widthVal > 0.1) return widthVal;
                }
            }

            return MmToFt(300);
        }

        private static double GetBarDiameter(RebarBarType barType)
        {
            Parameter p = barType.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER);
            return p != null ? p.AsDouble() : MmToFt(20);
        }

        private static RebarBarType GetRebarBarType(Document doc, int diameter)
        {
            double diaFt = MmToFt(diameter);

            List<RebarBarType> types = new FilteredElementCollector(doc)
                .OfClass(typeof(RebarBarType))
                .Cast<RebarBarType>()
                .ToList();

            if (types.Count == 0) return null;

            // 1. Tìm loại thép khớp chính xác đường kính (lệch dưới 1.5mm)
            RebarBarType exactMatch = types.FirstOrDefault(x =>
            {
                Parameter p = x.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER);
                return p != null && Math.Abs(p.AsDouble() - diaFt) < MmToFt(1.5);
            });
            if (exactMatch != null) return exactMatch;

            // 2. Nếu không có loại chính xác, tìm loại có đường kính gần nhất
            RebarBarType closestMatch = types.OrderBy(x =>
            {
                Parameter p = x.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER);
                return p != null ? Math.Abs(p.AsDouble() - diaFt) : double.MaxValue;
            }).FirstOrDefault();
            if (closestMatch != null) return closestMatch;

            // 3. Fallback cuối cùng: lấy loại thép đầu tiên trong dự án
            return types.First();
        }

        public static void CreateHangerStirrups(
            Document doc,
            FamilyInstance beam,
            BeamObject beamObj,
            int hangerDia,
            int hangerCount)
        {
            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            Curve beamCurve = location.Curve;
            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);
            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box == null) return;

            double cover = MmToFt(40);
            double width = MmToFt(beamObj.Width * 1000.0);
            double height = (box.Max.Z - box.Min.Z) - 2 * cover;

            RebarBarType stirrupType = GetRebarBarType(doc, hangerDia);
            if (stirrupType == null) return;

            foreach (var secBeam in beamObj.SecondaryBeams)
            {
                double posM = secBeam.Position;

                // Rải đai treo mỗi bên dầm phụ cách nhau 50mm
                for (int k = 1; k <= hangerCount; k++)
                {
                    double dist = 0.05 * k; // 50mm, 100mm, 150mm...
                    double xLeft = posM - dist;
                    double xRight = posM + dist;

                    if (xLeft > 0.1)
                    {
                        CreateSingleStirrup(doc, beam, stirrupType, p0, dir, side, xLeft, width, height, box.Min.Z + cover, box.Max.Z - cover);
                    }
                    if (xRight < beamCurve.Length * 0.3048 - 0.1)
                    {
                        CreateSingleStirrup(doc, beam, stirrupType, p0, dir, side, xRight, width, height, box.Min.Z + cover, box.Max.Z - cover);
                    }
                }
            }
        }

        public static void CreateSpecialStirrups(
            Document doc,
            FamilyInstance beam,
            BeamObject beamObj,
            int specialDia,
            double spacingMm,
            bool isHook)
        {
            if (spacingMm <= 0) return;

            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            Curve beamCurve = location.Curve;
            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);
            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box == null) return;

            double cover = MmToFt(45);
            double zMin = box.Min.Z + cover;
            double zMax = box.Max.Z - cover;

            RebarBarType barType = GetRebarBarType(doc, specialDia);
            if (barType == null) return;

            double spacingFt = MmToFt(spacingMm);
            double lengthFt = beamCurve.Length;

            // Rải dọc theo dầm tại vị trí tâm tiết diện dầm
            for (double x = cover; x <= lengthFt - cover; x += spacingFt)
            {
                XYZ startPt = p0 + dir * x + new XYZ(0, 0, zMin - p0.Z);
                XYZ endPt = p0 + dir * x + new XYZ(0, 0, zMax - p0.Z);

                List<Curve> curves = new List<Curve> { Line.CreateBound(startPt, endPt) };

                Rebar rebar = Rebar.CreateFromCurves(
                    doc,
                    RebarStyle.Standard,
                    barType,
                    null, // Hook start
                    null, // Hook end
                    beam,
                    side,
                    curves,
                    RebarHookOrientation.Left,
                    RebarHookOrientation.Right,
                    true,
                    true);
                rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("SpecialStirrup");
            }
        }

        public static void CreateBeamSideBars(
            Document doc,
            FamilyInstance beam,
            int sideLayer,
            int sideDiameter)
        {
            if (sideLayer <= 0 || sideDiameter <= 0) return;

            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            XYZ p0 = location.Curve.GetEndPoint(0);
            XYZ p1 = location.Curve.GetEndPoint(1);
            XYZ dir = (p1 - p0).Normalize();
            XYZ side = dir.CrossProduct(XYZ.BasisZ).Normalize();

            BoundingBoxXYZ box = beam.get_BoundingBox(null);
            if (box == null) return;

            RebarBarType barType = GetRebarBarType(doc, sideDiameter);
            if (barType == null) return;

            double cover = MmToFt(45);
            double beamWidthFt = GetBeamWidth(beam);
            double barRadius = GetBarDiameter(barType) / 2.0;
            double clearWidth = beamWidthFt - 2 * cover - 2 * barRadius - MmToFt(10);
            if (clearWidth < 0.1) clearWidth = beamWidthFt * 0.6;

            double zTop = box.Max.Z - cover - MmToFt(40);
            double zBottom = box.Min.Z + cover + MmToFt(40);
            double totalHeight = zTop - zBottom;

            if (totalHeight <= 0.1) return;

            double step = totalHeight / (sideLayer + 1);

            for (int k = 1; k <= sideLayer; k++)
            {
                double z = zBottom + k * step;

                // Thép sườn trái
                double offsetLeft = -clearWidth / 2.0;
                XYZ startLeft = new XYZ(p0.X, p0.Y, z) + side * offsetLeft;
                XYZ endLeft = new XYZ(p1.X, p1.Y, z) + side * offsetLeft;

                List<Curve> curvesLeft = new List<Curve> { Line.CreateBound(startLeft, endLeft) };
                Rebar rebarLeft = Rebar.CreateFromCurves(
                    doc, RebarStyle.Standard, barType, null, null, beam, side, curvesLeft,
                    RebarHookOrientation.Left, RebarHookOrientation.Right, true, true);
                rebarLeft.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("Side");

                // Thép sườn phải
                double offsetRight = clearWidth / 2.0;
                XYZ startRight = new XYZ(p0.X, p0.Y, z) + side * offsetRight;
                XYZ endRight = new XYZ(p1.X, p1.Y, z) + side * offsetRight;

                List<Curve> curvesRight = new List<Curve> { Line.CreateBound(startRight, endRight) };
                Rebar rebarRight = Rebar.CreateFromCurves(
                    doc, RebarStyle.Standard, barType, null, null, beam, side, curvesRight,
                    RebarHookOrientation.Left, RebarHookOrientation.Right, true, true);
                rebarRight.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("Side");
            }
        }
        public static void FormatRebarsPresentation(Document doc, FamilyInstance beam)
        {
            Autodesk.Revit.DB.View activeView = doc.ActiveView;
            if (activeView == null) return;

            // Đặt mức chi tiết view là Fine để hiển thị dạng ống tròn
            if (activeView.DetailLevel != ViewDetailLevel.Fine)
            {
                try
                {
                    activeView.DetailLevel = ViewDetailLevel.Fine;
                }
                catch {}
            }

            // 1. Cài đặt hiển thị 3D Solid và Unobscured
            List<Rebar> rebars = new FilteredElementCollector(doc)
                .OfClass(typeof(Rebar))
                .Cast<Rebar>()
                .Where(r => r.GetHostId() == beam.Id)
                .ToList();

            // Tìm solid pattern phục vụ tô màu đặc trong view Shaded/Realistic
            FillPatternElement solidPattern = new FilteredElementCollector(doc)
                .OfClass(typeof(FillPatternElement))
                .Cast<FillPatternElement>()
                .FirstOrDefault(p => p.Name.IndexOf("solid", StringComparison.OrdinalIgnoreCase) >= 0 
                                  || p.Name.IndexOf("đặc", StringComparison.OrdinalIgnoreCase) >= 0);
            
            ElementId solidPatternId = solidPattern != null ? solidPattern.Id : ElementId.InvalidElementId;

            foreach (Rebar rebar in rebars)
            {
                try
                {
                    rebar.SetUnobscuredInView(activeView, true);
                }
                catch {}

                // 2. Tô màu tương ứng dựa vào Comment
                string comment = rebar.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "";
                Autodesk.Revit.DB.Color color = new Autodesk.Revit.DB.Color(128, 128, 128); // Mặc định: xám

                if (comment == "TopMain")
                {
                    color = new Autodesk.Revit.DB.Color(229, 57, 53); // Đỏ (Material Red)
                }
                else if (comment == "BottomMain")
                {
                    color = new Autodesk.Revit.DB.Color(251, 140, 0); // Cam (Material Orange)
                }
                else if (comment == "Side")
                {
                    color = new Autodesk.Revit.DB.Color(142, 36, 170); // Tím (Material Purple)
                }
                else if (comment == "Stirrup")
                {
                    color = new Autodesk.Revit.DB.Color(67, 160, 71); // Xanh lá (Material Green)
                }
                else if (comment == "TopAdd")
                {
                    color = new Autodesk.Revit.DB.Color(30, 136, 229); // Xanh dương (Material Blue)
                }
                else if (comment == "BottomAdd")
                {
                    color = new Autodesk.Revit.DB.Color(0, 150, 136); // Xanh ngọc (Teal)
                }
                else if (comment == "SpecialStirrup")
                {
                    color = new Autodesk.Revit.DB.Color(244, 63, 94); // Hồng đậm (Rose)
                }

                try
                {
                    OverrideGraphicSettings overrideSettings = new OverrideGraphicSettings();
                    
                    // Nét vẽ wireframe
                    overrideSettings.SetProjectionLineColor(color);
                    overrideSettings.SetProjectionLineWeight(1);

                    // Màu đặc bề mặt solid (cho Shaded/Realistic)
                    if (solidPatternId != ElementId.InvalidElementId)
                    {
                        overrideSettings.SetSurfaceForegroundPatternId(solidPatternId);
                        overrideSettings.SetSurfaceForegroundPatternColor(color);
                        overrideSettings.SetCutForegroundPatternId(solidPatternId);
                        overrideSettings.SetCutForegroundPatternColor(color);
                    }

                    activeView.SetElementOverrides(rebar.Id, overrideSettings);
                }
                catch {}
            }

            // 3. Tô dầm bê tông trong suốt 60% để nhìn rõ thép bên trong
            try
            {
                OverrideGraphicSettings beamOverride = new OverrideGraphicSettings();
                beamOverride.SetSurfaceTransparency(60); 
                activeView.SetElementOverrides(beam.Id, beamOverride);
            }
            catch {}
        }

        private static double MmToFt(double mm)
        {
            return mm / 304.8;
        }
    }

    public class RebarDeployHandler : IExternalEventHandler
    {
        public FamilyInstance Beam { get; set; }
        public BeamObject BeamObj { get; set; }
        public BeamRebarData CommonData { get; set; }
        public List<SupportBarItem> SupportBarItems { get; set; }
        public List<AdditionalBarItem> BottomBarItems { get; set; }
        public int HangerDia { get; set; }
        public int HangerCount { get; set; }
        public int SpecialDia { get; set; }
        public double SpecialSpacing { get; set; }
        public bool IsHook { get; set; }

        public void Execute(UIApplication app)
        {
            Document doc = app.ActiveUIDocument.Document;
            using (Transaction trans = new Transaction(doc, "Triển khai cốt thép dầm liên tục"))
            {
                trans.Start();

                // Dựng cốt thép dọc
                RebarCreateService.CreateBeamMainBars(
                    doc,
                    Beam,
                    CommonData.TopCount,
                    CommonData.TopDiameter,
                    "M_00",
                    0, 0, 0,
                    CommonData.TopLayer,
                    CommonData.BottomCount,
                    CommonData.BottomDiameter,
                    "M_00",
                    0, 0, 0,
                    CommonData.BottomLayer);

                // Dựng thép sườn (thép giá)
                RebarCreateService.CreateBeamSideBars(doc, Beam, CommonData.SideLayer, CommonData.SideDiameter);

                // Dựng thép đai
                RebarCreateService.CreateBeamStirrupsMultiSpan(doc, Beam, BeamObj);

                // Dựng thép gối
                RebarCreateService.CreateSupportTopBars(doc, Beam, BeamObj, SupportBarItems);

                // Dựng thép bụng
                RebarCreateService.CreateSpanBottomBars(doc, Beam, BeamObj, BottomBarItems);

                // Dựng đai treo
                RebarCreateService.CreateHangerStirrups(doc, Beam, BeamObj, HangerDia, HangerCount);

                // Dựng đai móc phụ
                if (SpecialSpacing > 0)
                {
                    RebarCreateService.CreateSpecialStirrups(doc, Beam, BeamObj, SpecialDia, SpecialSpacing, IsHook);
                }

                // Định dạng hiển thị màu sắc và 3D Solid
                RebarCreateService.FormatRebarsPresentation(doc, Beam);

                trans.Commit();
            }

            System.Windows.MessageBox.Show(
                $"Đã triển khai cốt thép 3D cho hệ dầm liên tục.\n\n" +
                $"Số nhịp dầm: {BeamObj.Spans.Count}\n" +
                $"Thép dọc trên: {CommonData.TopCount}Ø{CommonData.TopDiameter}\n" +
                $"Thép dọc dưới: {CommonData.BottomCount}Ø{CommonData.BottomDiameter}\n" +
                $"Thép sườn: {CommonData.SideLayer} lớp Ø{CommonData.SideDiameter}",
                "HDNBEAM");
        }

        public string GetName() => "RebarDeployHandler";
    }
}