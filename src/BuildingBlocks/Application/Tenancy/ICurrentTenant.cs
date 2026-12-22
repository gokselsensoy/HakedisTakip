namespace BuildingBlocks.Application.Tenancy
{
    /// <summary>Geçerli işlemin firması. HTTP isteğinde kullanıcının oturumundan, arka plan işinde Use ile belirlenir.</summary>
    public interface ICurrentTenant
    {
        Guid? Id { get; }

        /// <summary>Yalnız arka plan işleri için: bu DI scope'unu bir firmaya bağlar.</summary>
        void Use(Guid tenantId);
    }

    public static class WellKnownTenants
    {
        /// <summary>Demo firması. Faz 2 öncesi (firmasız) kayıtlar da migration ile buna bağlanır.</summary>
        public static readonly Guid Demo = Guid.Parse("00000000-0000-0000-0000-0000000de300");
    }

    /// <summary>Bir modülün verilen firmaya ait tüm verisini siler (gecelik demo sıfırlaması).</summary>
    public interface ITenantDataCleaner
    {
        /// <summary>Küçük olan önce çalışır; başka modülün kaydına atıf yapan modül önce temizlenir.</summary>
        int Order { get; }
        Task ClearAsync(Guid tenantId, CancellationToken cancellationToken);
    }
}
