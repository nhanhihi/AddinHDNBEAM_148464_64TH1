using AddinHDNBeam_148464_64TH1.Views;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

using System.Collections.Generic;
using System.Text;

namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class TinhToanCotThepCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIDocument uidoc =
                commandData.Application.ActiveUIDocument;

            Document doc =
                uidoc.Document;

            try
            {
                IList<Reference> references =
                    uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        "Chọn các dầm cần tính toán cốt thép");

                if (references == null || references.Count == 0)
                {
                    return Result.Cancelled;
                }

                StringBuilder stringBuilder =
                    new StringBuilder();

                int count = 0;

                foreach (Reference reference in references)
                {
                    Element element =
                        doc.GetElement(reference);

                    FamilyInstance beam =
                        element as FamilyInstance;

                    if (beam == null)
                    {
                        continue;
                    }

                    count++;

                    stringBuilder.AppendLine(
                        $"{count}. {beam.Name} - ID: {beam.Id.Value}");
                }

                List<FamilyInstance> beams =
    new List<FamilyInstance>();

                foreach (Reference reference in references)
                {
                    Element element =
                        doc.GetElement(reference);

                    FamilyInstance beam =
                        element as FamilyInstance;

                    if (beam != null)
                    {
                        beams.Add(beam);
                    }
                }

                BeamListWindow window = new BeamListWindow(beams);
                window.ShowDialog();

                return Result.Succeeded;
            }
            catch
            {
                return Result.Cancelled;
            }
        }
    }
}