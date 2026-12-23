namespace BuildingBlocks.Application.Services
{
    public interface ICurrentUserService
    {
        /// <summary>Oturum yoksa (arka plan işi) Guid.Empty.</summary>
        Guid UserId { get; }

        /// <summary>Kullanıcının adı soyadı; oturum yoksa null.</summary>
        string? FullName { get; }

        /// <summary>Kullanıcının etkin firmadaki rolü; oturum yoksa null.</summary>
        string? Role { get; }
    }
}
