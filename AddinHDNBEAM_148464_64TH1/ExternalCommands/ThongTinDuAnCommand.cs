using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class ThongTinDuAnCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Autodesk.Revit.UI.TaskDialog.Show("HDN Beam", "Chức năng: Thông tin dự án");
            return Result.Succeeded;
        }
    }
}