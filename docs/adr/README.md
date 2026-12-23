# Mimari karar kayıtları (ADR)

Her önemli teknik karar bağlamı, seçenekleri ve sonuçlarıyla burada tutulur. Bir karar değişirse eski kayıt silinmez; "Yerini aldı: ADR-xxx" olarak işaretlenir.

| No | Karar | Durum |
|---|---|---|
| [001](001-moduler-monolit.md) | Tek platform, modüler monolit | Kabul |
| [002](002-cok-firmali-yapi.md) | Çok firmalı yapı: TenantId + global sorgu filtresi | Kabul |
| [003](003-ifc-geometri-python-sidecar.md) | IFC geometrisi için Python/IfcOpenShell yardımcı servisi | Kabul |
| [004](004-kod-dili-ve-sozluk.md) | Kod İngilizce, arayüz Türkçe, alan sözlüğü | Kabul |
| [005](005-ihale-denetcisi-cikarim-hatti.md) | İhale denetçisi: deterministik çıkarım, sınırlı LLM | Kabul |
| [006](006-ifc-eleman-eslemesi.md) | Revizyonlar arası eleman eşlemesi: GlobalId + yedek eşleme | Kabul |
| [007](007-para-yuvarlama.md) | Para yuvarlama: kuruşa, sıfırdan uzağa; yayılan tutarlarda kümülatif fark | Kabul |
| [008](008-moduler-yapi-uygulama.md) | Modüler yapının uygulanışı: kimlik, outbox, dağıtım | Kabul |
| [009](009-modelden-metraj-uygulama.md) | Modelden metrajın uygulanışı: okuma sırası, isteğe bağlı geometri, hakedişe geçiş | Kabul |
| [010](010-ihale-denetcisi-uygulama.md) | İhale denetçisinin uygulanışı: ilk sürümde LLM yok | Kabul |
| [011](011-odeme-ve-kapanis.md) | Ödeme takibi, sözleşme kapanışı ve e-fatura taslağı | Kabul |
| [012](012-revit-eklentisi.md) | Revit eklentisi: ince istemci, hesap sunucuda | Kabul |
