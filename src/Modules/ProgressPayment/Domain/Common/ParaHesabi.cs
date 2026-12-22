namespace Modules.ProgressPayment.Domain.Common
{
    /// <summary>
    /// Tüm parasal tutarlar kuruş hassasiyetinde (2 hane), "yarım yukarı" kuralıyla yuvarlanır.
    /// Yuvarlamanın tek bir yerde yapılması, hakediş toplamlarının her yerde aynı çıkmasını sağlar.
    /// </summary>
    public static class ParaHesabi
    {
        public static decimal Yuvarla(decimal tutar) =>
            Math.Round(tutar, 2, MidpointRounding.AwayFromZero);
    }
}
