using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using AddinHDNBeam_148464_64TH1.Services;
using System;

namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class TaoBanVe2DCommand : IExternalCommand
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
                // Cho người dùng chọn dầm trực tiếp trên màn hình Revit
                Reference reference = uidoc.Selection.PickObject(
                    Autodesk.Revit.UI.Selection.ObjectType.Element,
                    new StructuralFramingFilter(),
                    "Hãy click chọn dầm bê tông cốt thép để xuất bản vẽ.");

                if (reference == null) return Result.Cancelled;

                FamilyInstance beam = doc.GetElement(reference) as FamilyInstance;
                if (beam == null)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Không tìm thấy dầm được chọn.");
                    return Result.Failed;
                }

                // Xuất bản vẽ tự động
                DrawingCreateService.CreateBeamDrawings(uidoc, beam);

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Lỗi tạo bản vẽ: " + ex.Message);
                return Result.Failed;
            }
        }
    }

    // Bộ lọc chỉ cho chọn dầm kết cấu
    public class StructuralFramingFilter : Autodesk.Revit.UI.Selection.ISelectionFilter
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
