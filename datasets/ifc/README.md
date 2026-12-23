# Örnek IFC modelleri

Üç katlı, 3×2 açıklıklı betonarme bir binanın iki revizyonu. Kendi üretimimizdir; [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/deed.tr) ile serbestçe kullanılabilir (kaynak: HakedisTakip, github.com/gokselsensoy/HakedisTakip).

| Dosya | İçerik |
|---|---|
| `bina_revA.ifc`, `bina_revB.ifc` | IFC4, 138'er yapı elemanı, `Qto_*BaseQuantities` ve beton sınıfı yazılı |
| `ornek_ifc2x3.ifc` | IFC2x3 okuma denemesi: mm birimi, `BaseQuantities`, tipten gelen malzeme, sınıflandırmada poz kodu |
| `bina_rev?.analysis.json` | `aec-worker` çıktısı. Testler ve demo, servis kurulu olmadan bunu kullanır |
| `ifcdiff_A_B.json` | IfcOpenShell `ifcdiff` sonucu; bizim farkımız testte bununla karşılaştırılır |

Rev A → Rev B:

- Zemin kat `D-Z-3` duvarı silindi.
- Zemin kat `S-Z-6` kolonu 40×40'tan 60×60'a büyüdü; ona bağlı dört kiriş kısaldı.
- 1. kat `D-1-1` duvarına `P-1-1` penceresi eklendi.
- 2. kat `K-2-1` kirişi silinip aynı yere yeniden çizildi: ölçüsü aynı, GlobalId'si farklı.

## Yeniden üretme

```bash
pip install -r workers/aec-worker/requirements-dev.txt
python datasets/ifc/uret.py              # iki revizyon; her çalıştırmada aynı dosyalar
python datasets/ifc/uret_ifc2x3.py
python workers/aec-worker/oracle.py      # analysis ve ifcdiff çıktıları
```

IFC dosyası değişirse `oracle.py` de çalıştırılmalıdır; demo, kayıtlı sonucu dosyanın özetine (SHA-256) göre bulur.
