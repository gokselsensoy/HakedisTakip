using BuildingBlocks.Application.Messaging;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.CreateSozlesme
{
    /// <param name="Profil">Hakediş hesap kuralları (özel/kamu, tevkifat, stopaj, damga, teminat, avans, gecikme cezası).</param>
    public record CreateSozlesmeCommand(
        Guid ProjeId,
        Guid TaseronId,
        string SozlesmeNo,
        string Konu,
        DateOnly SozlesmeTarihi,
        HesapProfiliDto Profil) : ICommand<Guid>;
}
