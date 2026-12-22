namespace Modules.ProgressPayment.Domain.Enums
{
    public enum SozlesmeDurumu
    {
        /// <summary>Kalemler eklenip düzenlenebilir, henüz hakediş yapılamaz.</summary>
        Taslak = 1,

        /// <summary>Kalemler kilitlenmiştir, hakediş yapılabilir.</summary>
        Aktif = 2
    }
}
