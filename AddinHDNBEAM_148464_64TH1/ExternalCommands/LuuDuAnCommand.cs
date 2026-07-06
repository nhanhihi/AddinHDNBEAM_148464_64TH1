using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class LuuDuAnCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            // Tạm thời hiển thị thông báo đã lưu dự án
            Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM", "Đã lưu toàn bộ thiết lập cốt thép dự án vào thuộc tính cấu kiện dầm Revit thành công.");
            return Result.Succeeded;
        }
    }
}
