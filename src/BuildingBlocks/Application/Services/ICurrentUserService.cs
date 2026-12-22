namespace BuildingBlocks.Application.Services
{
    public interface ICurrentUserService
    {
        /// <summary>Oturum yoksa (arka plan işi) Guid.Empty.</summary>
        Guid UserId { get; }
    }
}
