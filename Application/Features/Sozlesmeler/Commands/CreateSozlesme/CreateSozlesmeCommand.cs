using Application.Abstractions.Messaging;

namespace Application.Features.Sozlesmeler.Commands.CreateSozlesme
{
    /// <param name="TeminatOrani">Ondalık oran: %5 => 0.05</param>
    /// <param name="KdvOrani">Ondalık oran: %20 => 0.20</param>
    /// <param name="KdvTevkifatOrani">KDV'nin tevkif edilen kısmı: 4/10 => 0.40, tevkifat yoksa 0</param>
    public record CreateSozlesmeCommand(
        Guid ProjeId,
        Guid TaseronId,
        string SozlesmeNo,
        string Konu,
        DateOnly SozlesmeTarihi,
        decimal TeminatOrani,
        decimal KdvOrani,
        decimal KdvTevkifatOrani) : ICommand<Guid>;
}
