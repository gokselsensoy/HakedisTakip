namespace Modules.ProgressPayment.Application.Services
{
    /// <summary>Vade ve belge tarihleri Türkiye takvimine göredir; sunucu saati UTC'dir.</summary>
    public static class TurkiyeSaati
    {
        private static readonly TimeZoneInfo Dilim = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        public static DateTime Simdi => Cevir(DateTime.UtcNow);
        public static DateOnly Bugun => Gun(DateTime.UtcNow);
        public static DateOnly Gun(DateTime utc) => DateOnly.FromDateTime(Cevir(utc));

        private static DateTime Cevir(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Dilim);
    }
}
