using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Linq;

namespace AddinHDNBeam_148464_64TH1.Services
{
    public static class DrawingCreateService
    {
        public static void CreateBeamDrawings(UIDocument uidoc, FamilyInstance beam)
        {
            Document doc = uidoc.Document;
            LocationCurve location = beam.Location as LocationCurve;
            if (location == null) return;

            Curve beamCurve = location.Curve;
            XYZ p0 = beamCurve.GetEndPoint(0);
            XYZ p1 = beamCurve.GetEndPoint(1);
            XYZ dir = (p1 - p0).Normalize();
            XYZ up = XYZ.BasisZ;
            XYZ side = dir.CrossProduct(up).Normalize();

            // 1. Tìm ViewFamilyType cho Mặt cắt (Section)
            ViewFamilyType sectionType = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(x => x.ViewFamily == ViewFamily.Section);

            if (sectionType == null)
            {
                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Không tìm thấy kiểu View Mặt cắt trong dự án.");
                return;
            }

            // 2. Tìm Khung tên (TitleBlock) để tạo bản vẽ (Sheet)
            FamilySymbol titleBlock = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault();

            using (Transaction trans = new Transaction(doc, "Tự động xuất bản vẽ dầm"))
            {
                trans.Start();

                // 3. Tạo BoundingBox cho mặt cắt dọc dầm
                BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();
                Transform t = Transform.Identity;
                t.Origin = (p0 + p1) / 2.0;
                t.BasisX = dir;
                t.BasisY = up;
                t.BasisZ = side;
                sectionBox.Transform = t;

                double length = p0.DistanceTo(p1);
                
                // Mở rộng hộp cắt ra ngoài dầm một chút để thấy cột gối đầu dầm
                sectionBox.Min = new XYZ(-length / 2.0 - 1.5, -2.0, -1.5);
                sectionBox.Max = new XYZ(length / 2.0 + 1.5, 2.0, 1.5);

                // Tạo Mặt cắt dọc dầm (Longitudinal Section)
                ViewSection sectionView = ViewSection.CreateSection(doc, sectionType.Id, sectionBox);
                
                // Tránh lỗi trùng tên View trong Revit
                string viewName = $"Mặt cắt dọc - Dầm {beam.Name} (ID {beam.Id})";
                int count = 1;
                while (ViewNameExists(doc, viewName))
                {
                    viewName = $"Mặt cắt dọc - Dầm {beam.Name} (ID {beam.Id}) - {count++}";
                }
                sectionView.Name = viewName;
                sectionView.Scale = 50; // Tỷ lệ 1/50
                sectionView.DetailLevel = ViewDetailLevel.Fine; // Hiển thị chi tiết cao để thấy thép
                sectionView.DisplayStyle = DisplayStyle.HLR;    // Đường nét khuất nét thấy rõ ràng

                // 4. Tạo bản vẽ mới (ViewSheet)
                ViewSheet sheet = ViewSheet.Create(doc, titleBlock != null ? titleBlock.Id : ElementId.InvalidElementId);
                string sheetNum = "BD-" + beam.Id.ToString();
                int sheetCount = 1;
                while (SheetNumberExists(doc, sheetNum))
                {
                    sheetNum = "BD-" + beam.Id.ToString() + "-" + sheetCount++;
                }
                sheet.SheetNumber = sheetNum;
                sheet.Name = $"BẢN VẼ CHI TIẾT DẦM - {beam.Name}";

                // 5. Đặt View mặt cắt dọc vào giữa Sheet
                if (Viewport.CanAddViewToSheet(doc, sheet.Id, sectionView.Id))
                {
                    XYZ centerPoint = new XYZ(1.5, 1.0, 0); // Vị trí tâm bản vẽ
                    Viewport.Create(doc, sheet.Id, sectionView.Id, centerPoint);
                }

                trans.Commit();

                // Tự động chuyển màn hình Revit sang xem bản vẽ (Sheet) vừa được tạo
                try
                {
                    uidoc.ActiveView = sheet;
                }
                catch
                {
                }

                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", 
                    $"Đã xuất bản vẽ thành công và tự động mở lên màn hình!\n\n" +
                    $"- Tên bản vẽ: {sheet.Name}\n" +
                    $"- Số hiệu bản vẽ: {sheet.SheetNumber}\n" +
                    $"- Đã tạo mặt cắt dọc: {sectionView.Name} (Tỷ lệ 1/50)");
            }
        }

        private static bool ViewNameExists(Document doc, string name)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Autodesk.Revit.DB.View))
                .Cast<Autodesk.Revit.DB.View>()
                .Any(v => v.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static bool SheetNumberExists(Document doc, string number)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Any(s => s.SheetNumber.Equals(number, StringComparison.OrdinalIgnoreCase));
        }
    }
}
