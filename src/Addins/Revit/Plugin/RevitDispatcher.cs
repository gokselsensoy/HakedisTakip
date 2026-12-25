using Autodesk.Revit.UI;
using System.Collections.Concurrent;

namespace Addins.Revit;

/// <summary>
/// Kipsiz pencereden Revit API'si doğrudan çağrılamaz. İş kuyruğa konur, Revit uygun olduğunda çalıştırır;
/// kullanıcı bir komutun ortasındaysa komut bitene kadar bekler.
/// </summary>
public sealed class RevitDispatcher : IExternalEventHandler, IDisposable
{
    private readonly ConcurrentQueue<Action<UIApplication>> _work = new();
    private readonly ExternalEvent _event;

    /// <summary>Yalnız Revit API bağlamında (komut içinde) oluşturulabilir.</summary>
    public RevitDispatcher() => _event = ExternalEvent.Create(this);

    public Task<T> RunAsync<T>(Func<UIApplication, T> action)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _work.Enqueue(app =>
        {
            try
            {
                result.SetResult(action(app));
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });
        _event.Raise();
        return result.Task;
    }

    public void Execute(UIApplication app)
    {
        while (_work.TryDequeue(out var action)) action(app);
    }

    public string GetName() => "HakedisTakip";

    public void Dispose() => _event.Dispose();
}
