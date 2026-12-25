using System.Globalization;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Document = Autodesk.Revit.DB.Document;
using ElementId = Autodesk.Revit.DB.ElementId;

namespace Addins.Revit;

public partial class CompareWindow : Window
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly Brush Normal = Frozen("#1A1A18"), Error = Frozen("#B3261E");
    // Yalnız Revit açıkken hatırlanır; diske bir şey yazılmaz.
    private static string _address = string.Empty, _email = string.Empty;

    private readonly RevitDispatcher _revit;
    private readonly CancellationTokenSource _closed = new();
    private HakedisClient? _client;
    private Document? _document;
    private ComparisonSelection? _selection;

    public CompareWindow(RevitDispatcher revit)
    {
        _revit = revit;
        InitializeComponent();
        Language = XmlLanguage.GetLanguage(Turkish.Name);
        TenderBox.DisplayMemberPath = nameof(TenderChoice.Text);
        (AddressBox.Text, EmailBox.Text) = (_address, _email);
        Closed += (_, _) =>
        {
            _closed.Cancel();
            _client?.Dispose();
            _revit.Dispose();
        };
    }

    private async void Login_Click(object sender, RoutedEventArgs e) => await RunAsync("Giriş yapılıyor…", async () =>
    {
        (_address, _email) = (AddressBox.Text.Trim(), EmailBox.Text.Trim());
        _client?.Dispose();
        _client = HakedisClient.Connect(_address);
        await _client.LoginAsync(_email, PasswordBox.Password, _closed.Token);
        var tenders = await _client.GetTendersAsync(_closed.Token);
        PasswordBox.Clear();
        TenderBox.ItemsSource = tenders.Select(t => new TenderChoice(t.Id, $"{t.ProjectName} / {t.Name}")).ToList();
        TenderBox.SelectedIndex = tenders.Count > 0 ? 0 : -1;
        ShowPanel(loggedIn: true);
        return tenders.Count > 0 ? "İhaleyi seçip açık modeli karşılaştırın." : "Bu hesapta ihale yok. Önce web arayüzünden ihale ekleyip cetveli yükleyin.";
    });

    private async void Compare_Click(object sender, RoutedEventArgs e) => await RunAsync("Model okunuyor…", async () =>
    {
        if (TenderBox.SelectedItem is not TenderChoice tender) return "Önce ihaleyi seçin.";
        if (!decimal.TryParse(ToleranceBox.Text.Replace('.', ','), NumberStyles.AllowDecimalPoint, Turkish, out var tolerance) || tolerance > 100)
            throw new HakedisApiException("Tolerans 0 ile 100 arasında bir sayı olmalı.");

        ClearResult();
        var reader = await _revit.RunAsync(app =>
            app.ActiveUIDocument?.Document is { IsFamilyDocument: false } d ? new ModelReader(d)
                : throw new HakedisApiException("Açık bir Revit projesi yok."));
        while (!reader.Done)
        {
            _closed.Token.ThrowIfCancellationRequested();
            Show($"Model okunuyor… %{reader.Percent}");
            await _revit.RunAsync(_ => { reader.ReadStep(); return true; });
        }
        var (document, title) = (reader.Document, reader.Title);
        var model = ElementConverter.Convert(reader.Elements);
        Show($"{model.Elements.Count:N0} eleman karşılaştırılıyor…");
        var result = await _client!.CompareAsync(tender.Id, title.Length > 200 ? title[..200] : title, model.Elements, tolerance, _closed.Token);

        (_document, _selection) = (document, new ComparisonSelection(result, model.ElementIds));
        Rows.ItemsSource = result.Comparison.Rows.Select(r => new RowView(r)).ToList();
        UnmappedButton.Content = $"Poza bağlı olmayan {_selection.Unmapped.Count:N0} elemanı seç";
        UnmappedButton.Visibility = _selection.Unmapped.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var skipped = model.Skipped.Values.Sum();
        NoteText.Text = "Satıra tıklayınca elemanları Revit'te seçilir."
            + (skipped > 0 ? $" {skipped:N0} eleman sayılmadı (geometrisi yok veya IFC'ye aktarılmayacak işaretli)." : null);
        return $"{title}: {model.Elements.Count:N0} eleman, {result.Comparison.Rows.Count:N0} poz karşılaştırıldı.";
    });

    private async void Rows_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Rows.SelectedItem is RowView view && _selection is not null) await SelectAsync(_selection.ElementsOf(view.Row), view.Row.Label);
    }

    private async void Unmapped_Click(object sender, RoutedEventArgs e)
    {
        if (_selection is not null) await SelectAsync(_selection.Unmapped, "Poza bağlı olmayanlar");
    }

    private Task SelectAsync(IReadOnlyList<long> elements, string label) => RunAsync("Revit'te seçiliyor…", async () =>
    {
        if (elements.Count == 0) return $"{label}: modelde bu satıra bağlı eleman yok.";
        var selected = await _revit.RunAsync(app =>
        {
            if (_document is not { IsValidObject: true } || app.ActiveUIDocument is not { } active || !active.Document.Equals(_document))
                throw new HakedisApiException("Karşılaştırılan model şu an önde değil. O modele geçin veya karşılaştırmayı yenileyin.");
            // Karşılaştırmadan sonra silinmiş elemanlar atlanır.
            var ids = elements.Select(id => new ElementId(id)).Where(id => active.Document.GetElement(id) is not null).ToList();
            active.Selection.SetElementIds(ids);
            return ids.Count;
        });
        return $"{label}: {selected:N0} eleman Revit'te seçildi.";
    }, blocking: false);

    /// <summary>Yakalanmayan hata Revit'i kapatabileceği için bütün olaylar buradan geçer.</summary>
    private async Task RunAsync(string progress, Func<Task<string>> action, bool blocking = true)
    {
        Show(progress);
        if (blocking) LoginPanel.IsEnabled = ComparePanel.IsEnabled = false;
        try
        {
            Show(await action());
        }
        catch (OperationCanceledException) when (_closed.IsCancellationRequested)
        {
            // Pencere kapatıldı.
        }
        catch (HakedisApiException ex)
        {
            if (ex.Status == HttpStatusCode.Unauthorized) ShowPanel(loggedIn: false);
            Show(ex.Message, Error);
        }
        catch (Exception ex)
        {
            Show($"Beklenmeyen hata: {ex.Message}", Error);
        }
        finally
        {
            if (blocking) LoginPanel.IsEnabled = ComparePanel.IsEnabled = true;
        }
    }

    private void ClearResult()
    {
        (_document, _selection, Rows.ItemsSource) = (null, null, null);
        NoteText.Text = string.Empty;
        UnmappedButton.Visibility = Visibility.Collapsed;
    }

    private void ShowPanel(bool loggedIn)
    {
        LoginPanel.Visibility = loggedIn ? Visibility.Collapsed : Visibility.Visible;
        ComparePanel.Visibility = loggedIn ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Show(string text, Brush? color = null) => (StatusText.Text, StatusText.Foreground) = (text, color ?? Normal);

    private static Brush Frozen(string color)
    {
        var brush = (Brush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }

    private sealed record TenderChoice(Guid Id, string Text);

    private sealed record RowView(ComparisonRow Row)
    {
        private static readonly Brush Muted = Frozen("#6B6B63"), Warning = Frozen("#8A7029"), Good = Frozen("#3D4F2A");

        public int Order => (int)Row.Status;
        public string? Tip => string.IsNullOrEmpty(Row.Note) ? null : Row.Note;
        // Adlar web arayüzündekiyle aynıdır (ModelKarsilastirma.tsx).
        public string Status => Row.Status switch
        {
            ComparisonStatus.TenderLower => "Cetvelde az",
            ComparisonStatus.TenderHigher => "Cetvelde fazla",
            ComparisonStatus.OnlyModel => "Cetvelde yok",
            ComparisonStatus.NotComparable => "Karşılaştırılamadı",
            ComparisonStatus.Match => "Uyumlu",
            _ => "Modelde yok"
        };
        public Brush StatusColor => Row.Status switch
        {
            ComparisonStatus.TenderLower or ComparisonStatus.OnlyModel => Error,
            ComparisonStatus.TenderHigher => Warning,
            ComparisonStatus.Match => Good,
            _ => Muted
        };
    }
}
