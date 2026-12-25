using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Windows.Interop;

namespace Addins.Revit;

/// <summary>Revit açılırken "Add-Ins" sekmesine düğmeyi ekler.</summary>
public class App : IExternalApplication
{
    public Result OnStartup(UIControlledApplication application)
    {
        application.CreateRibbonPanel("HakedisTakip").AddItem(
            new PushButtonData("HakedisTakip.Compare", "Cetvelle\nkarşılaştır", typeof(App).Assembly.Location, typeof(CompareCommand).FullName)
            {
                ToolTip = "Açık modelin metrajını ihale cetveliyle karşılaştırır. Modelde değişiklik yapmaz.",
                LargeImage = Icons.Compare(32), Image = Icons.Compare(16)
            });
        application.ControlledApplication.DocumentChanged += (_, _) => ModelReader.OnDocumentChanged();
        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;
}

[Transaction(TransactionMode.ReadOnly)]
public class CompareCommand : IExternalCommand
{
    private static CompareWindow? _window;

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        if (_window is null)
        {
            // Pencere kipsizdir: kullanıcı sonuçlara bakarken modelde gezebilir.
            _window = new CompareWindow(new RevitDispatcher());
            _ = new WindowInteropHelper(_window) { Owner = commandData.Application.MainWindowHandle };
            _window.Closed += (_, _) => _window = null;
            _window.Show();
        }
        _window.Activate();
        return Result.Succeeded;
    }
}
