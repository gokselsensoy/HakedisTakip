namespace Modules.ProgressPayment.Domain.Enums
{
    /// <summary>Hakediş hesabının hangi kural setine göre yapılacağı.</summary>
    public enum HesapModu
    {
        /// <summary>Özel sektör: ana yüklenici ile taşeron arasındaki hakediş.</summary>
        Ozel = 1,

        /// <summary>Kamu: 4734/4735 sayılı kanunlara tabi yapım işi hakedişi.</summary>
        Kamu = 2
    }

    /// <summary>
    /// Hakedişi ödeyen tarafın KDV tevkifatı açısından durumu.
    /// Kaynak ve ayrıntı: docs/hesap-kurallari.md, kural 1.
    /// </summary>
    public enum AliciTuru
    {
        /// <summary>Belirlenmiş alıcı (kamu idareleri vb.): tevkifat tutardan bağımsız uygulanır.</summary>
        BelirlenmisAlici = 1,

        /// <summary>Diğer KDV mükellefi (ör. özel ana yüklenici): tevkifat yalnız KDV dahil sözleşme bedeli eşiği geçerse.</summary>
        DigerKdvMukellefi = 2
    }
}
