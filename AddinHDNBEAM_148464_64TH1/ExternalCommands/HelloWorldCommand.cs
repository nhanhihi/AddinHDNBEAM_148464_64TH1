using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace AddinHDNBEAM_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class CmdHDNBeam : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            Autodesk.Revit.UI.TaskDialog.Show("HDN BEAM", "Addin đã chạy thành công!");

            return Result.Succeeded;
        }
    }
}