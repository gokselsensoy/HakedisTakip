// Spike A: Xbim geometri motoru Linux'ta bir duvarın hacmini hesaplayabiliyor mu?
// Bellekte 5 m × 0,20 m kesitli, 3 m yüksekliğinde ekstrüde bir IfcWall oluşturur (beklenen hacim 3,000 m³),
// önce IFC dosyasına yazar, sonra geometri motoruyla katıyı üretip hacmini ölçer.
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Xbim.Common;
using Xbim.Common.Configuration;
using Xbim.Common.Step21;
using Xbim.Geometry.Engine.Interop;
using Xbim.Ifc;
using Xbim.Ifc4.GeometricModelResource;
using Xbim.Ifc4.GeometryResource;
using Xbim.Ifc4.Interfaces;
using Xbim.Ifc4.ProfileResource;
using Xbim.Ifc4.SharedBldgElements;
using Xbim.IO;

Console.WriteLine($"OS: {RuntimeInformation.OSDescription} / {RuntimeInformation.ProcessArchitecture}");
using var loggerFactory = LoggerFactory.Create(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));
XbimServices.Current.ConfigureServices(s => s.AddXbimToolkit(c => c.AddLoggerFactory(loggerFactory).AddMemoryModel()));

var credentials = new XbimEditorCredentials
{
    ApplicationDevelopersName = "spike", ApplicationFullName = "XbimLinuxSpike", ApplicationIdentifier = "spike",
    ApplicationVersion = "1.0", EditorsFamilyName = "Spike", EditorsGivenName = "A", EditorsOrganisationName = "spike"
};

var dosya = Path.Combine(AppContext.BaseDirectory, "duvar.ifc");
using (var model = IfcStore.Create(credentials, XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel))
{
    using var txn = model.BeginTransaction("duvar");
    var profil = model.Instances.New<IfcRectangleProfileDef>(p =>
    {
        p.ProfileType = IfcProfileTypeEnum.AREA;
        p.XDim = 5.0; p.YDim = 0.2;
        p.Position = model.Instances.New<IfcAxis2Placement2D>(a =>
            a.Location = model.Instances.New<IfcCartesianPoint>(c => c.SetXY(0, 0)));
    });
    var katı = model.Instances.New<IfcExtrudedAreaSolid>(e =>
    {
        e.SweptArea = profil; e.Depth = 3.0;
        e.ExtrudedDirection = model.Instances.New<IfcDirection>(d => d.SetXYZ(0, 0, 1));
        e.Position = model.Instances.New<IfcAxis2Placement3D>(a =>
            a.Location = model.Instances.New<IfcCartesianPoint>(c => c.SetXYZ(0, 0, 0)));
    });
    model.Instances.New<IfcWall>(w => w.Name = "Spike duvarı");
    txn.Commit();
    model.SaveAs(dosya, StorageType.Ifc);
}
Console.WriteLine($"IFC yazıldı: {new FileInfo(dosya).Length} bayt");

using var okunan = IfcStore.Open(dosya);
var solid = okunan.Instances.FirstOrDefault<IIfcExtrudedAreaSolid>()!;
var sw = Stopwatch.StartNew();
var engine = new XbimGeometryEngine(okunan, loggerFactory);
var xsolid = engine.CreateSolid(solid, null);
sw.Stop();
Console.WriteLine($"Geometri motoru: {engine.GetType().Assembly.GetName().Version}");
Console.WriteLine($"Hacim: {xsolid.Volume:F4} m³ (beklenen 3,0000) — {sw.ElapsedMilliseconds} ms");
Console.WriteLine(Math.Abs(xsolid.Volume - 3.0) < 1e-6 ? "SONUÇ: ÇALIŞTI" : "SONUÇ: HACİM YANLIŞ");
