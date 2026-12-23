using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Enums;

namespace Modules.ProgressPayment.Application.Services
{
    /// <summary>Oturumdaki kullanıcıyı onay zincirindeki yerine çevirir.</summary>
    public static class OnaylayanBulucu
    {
        /// <summary>Oturum yoksa (demo verisi, arka plan işi) işlem sistem adına yapılır.</summary>
        public static Onaylayan Onaylayan(this ICurrentUserService user) => user.UserId == Guid.Empty
            ? Domain.Entities.Hakedisler.Onaylayan.Sistem
            : new(user.UserId, user.FullName ?? "Kullanıcı", Asamalar(user.Role));

        public static IReadOnlyCollection<OnayAsamasi> Asamalar(string? rol) => rol switch
        {
            Roles.Admin => Enum.GetValues<OnayAsamasi>(),
            Roles.ProjectManager => [OnayAsamasi.ProjeMuduru],
            Roles.TechnicalOffice => [OnayAsamasi.TeknikOfis],
            Roles.Site => [OnayAsamasi.Saha],
            Roles.Finance => [OnayAsamasi.Finans],
            _ => []
        };
    }
}
