using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Linq;

namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class TaoMatCatCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            try
            {
                // Cho người dùng chọn dầm để tạo mặt cắt ngang
                Reference reference = uidoc.Selection.PickObject(
                    Autodesk.Revit.UI.Selection.ObjectType.Element,
                    new StructuralFramingFilterForSection(),
                    "Hãy click chọn dầm bê tông cốt thép để tạo mặt cắt ngang.");

                if (reference == null) return Result.Cancelled;

                FamilyInstance beam = doc.GetElement(reference) as FamilyInstance;
                if (beam == null)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Không tìm thấy dầm được chọn.");
                    return Result.Failed;
                }

                // Tiến hành tạo các mặt cắt ngang
                CreateCrossSections(uidoc, beam);

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Lỗi tạo mặt cắt: " + ex.Message);
                return Result.Failed;
            }
        }

        private static void CreateCrossSections(UIDocument uidoc, FamilyInstance beam)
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

            // Lấy kiểu mặt cắt
            ViewFamilyType sectionType = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(x => x.ViewFamily == ViewFamily.Section);

            if (sectionType == null)
            {
                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Không tìm thấy kiểu View Mặt cắt trong dự án.");
                return;
            }

            using (Transaction trans = new Transaction(doc, "Tạo mặt cắt ngang dầm"))
            {
                trans.Start();

                // 1. Tạo mặt cắt ngang tại Gối dầm (cách điểm đầu 0.5m)
                XYZ centerGoi = p0 + dir * (0.5 / 0.3048);
                BoundingBoxXYZ boxGoi = CreateSectionBoxGeometry(centerGoi, dir, up, side);
                ViewSection sectionGoi = ViewSection.CreateSection(doc, sectionType.Id, boxGoi);
                sectionGoi.Name = GetUniqueViewName(doc, $"Mặt cắt Gối - {beam.Name} (ID {beam.Id})");
                sectionGoi.Scale = 20; // Tỷ lệ 1/20 cho mặt cắt chi tiết
                sectionGoi.DetailLevel = ViewDetailLevel.Fine;

                // 2. Tạo mặt cắt ngang tại Bụng dầm (giữa dầm)
                XYZ centerNhip = (p0 + p1) / 2.0;
                BoundingBoxXYZ boxNhip = CreateSectionBoxGeometry(centerNhip, dir, up, side);
                ViewSection sectionNhip = ViewSection.CreateSection(doc, sectionType.Id, boxNhip);
                sectionNhip.Name = GetUniqueViewName(doc, $"Mặt cắt Bụng - {beam.Name} (ID {beam.Id})");
                sectionNhip.Scale = 20;
                sectionNhip.DetailLevel = ViewDetailLevel.Fine;

                trans.Commit();

                // Tự động mở mặt cắt gối lên màn hình
                try
                {
                    uidoc.ActiveView = sectionGoi;
                }
                catch
                {
                }

                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM",
                    $"Đã tạo thành công và tự động mở mặt cắt ngang gối dầm lên màn hình!\n\n" +
                    $"- Mặt cắt tại Gối: {sectionGoi.Name}\n" +
                    $"- Mặt cắt tại Bụng: {sectionNhip.Name}");
            }
        }

        private static BoundingBoxXYZ CreateSectionBoxGeometry(XYZ center, XYZ dir, XYZ up, XYZ side)
        {
            BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();
            Transform t = Transform.Identity;
            t.Origin = center;
            // Hướng nhìn dọc theo trục dầm (Z là dir), ngang là side (X), đứng là up (Y)
            t.BasisX = side;
            t.BasisY = up;
            t.BasisZ = dir;
            sectionBox.Transform = t;

            // Bọc xung quanh tiết diện dầm: rộng tầm 1.2m, cao 1.8m, sâu 0.2m
            sectionBox.Min = new XYZ(-2.0, -3.0, -0.3);
            sectionBox.Max = new XYZ(2.0, 3.0, 0.3);

            return sectionBox;
        }

        private static string GetUniqueViewName(Document doc, string name)
        {
            string uniqueName = name;
            int count = 1;
            while (new FilteredElementCollector(doc).OfClass(typeof(Autodesk.Revit.DB.View)).Cast<Autodesk.Revit.DB.View>().Any(v => v.Name.Equals(uniqueName, StringComparison.OrdinalIgnoreCase)))
            {
                uniqueName = name + " - " + count++;
            }
            return uniqueName;
        }
    }

    public class StructuralFramingFilterForSection : Autodesk.Revit.UI.Selection.ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem.Category != null && elem.Category.Id == new ElementId(BuiltInCategory.OST_StructuralFraming);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
}
