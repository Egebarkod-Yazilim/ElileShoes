# Admin Modern Skin — başka nopCommerce projesine aktarım

Bu eklenti AdminLTE / Bootstrap / jQuery / DataTables mimarisini **bozmadan** admin paneline modern CSS skin + ayarlanabilir renkler ekler. Core view fork’lanmaz; upgrade-safe’dir.

- **SystemName:** `Misc.AdminModernSkin`
- **Desteklenen sürüm:** nopCommerce **4.90** (`.NET 9`)
- **Kaynak proje:** `src/Plugins/Nop.Plugin.Misc.AdminModernSkin/`
- **Çıktı klasörü:** `src/Presentation/Nop.Web/Plugins/Misc.AdminModernSkin/`

---

## 1) Ne aktarılacak?

Hedef projede şu klasörün tamamı olmalı:

```text
Plugins/Misc.AdminModernSkin/
├── plugin.json
├── Nop.Plugin.Misc.AdminModernSkin.dll
├── Content/
│   ├── css/admin-modern.css
│   └── js/admin-modern.js
└── Views/
    ├── _ViewImports.cshtml
    ├── Configure.cshtml
    └── Shared/Components/AdminModernSkin/Default.cshtml
```

> Sadece DLL yetmez. `Views` + `Content` olmadan skin ve ayar ekranı çalışmaz.

---

## 2) Aktarım yöntemleri

### A) Hızlı yol (hazır paket kopyala)

1. Bu projedeki çıktıyı al:
   - `src/Presentation/Nop.Web/Plugins/Misc.AdminModernSkin/`
2. Hedef sitenin kökündeki aynı yola yapıştır:
   - `{site}/Plugins/Misc.AdminModernSkin/`
3. Siteyi restart et (IIS / Kestrel / app pool).
4. Admin’den eklentiyi yükle (aşağıdaki adım 3).

Canlıya publish ediyorsan: publish profilinin `Plugins/Misc.AdminModernSkin` klasörünü de götürdüğünden emin ol.

### B) Kaynak kod + solution (geliştirme projeleri)

1. Klasörü kopyala:
   - `src/Plugins/Nop.Plugin.Misc.AdminModernSkin/`
2. Solution’a ekle:
   ```bash
   dotnet sln NopCommerce.sln add src/Plugins/Nop.Plugin.Misc.AdminModernSkin/Nop.Plugin.Misc.AdminModernSkin.csproj
   ```
3. Build (çıktı otomatik `Nop.Web/Plugins/Misc.AdminModernSkin` altına gider):
   ```bash
   dotnet build src/Plugins/Nop.Plugin.Misc.AdminModernSkin/Nop.Plugin.Misc.AdminModernSkin.csproj -c Debug
   ```
4. Siteyi çalıştır / restart et.
5. Admin’den yükle.

> Hedef proje 4.80 / 4.70 ise `SupportedVersions` ve csproj `TargetFramework` uyarlanmalı. Bu paket 4.90 içindir.

---

## 3) Kurulum (tek sefer)

1. Admin paneline gir.
2. **Yapılandırma → Yerel eklentiler**
3. **Admin Modern Skin** satırında **Yükle**
4. Yükleme sonrası:
   - Widget otomatik aktif olur (`admin_header_before`)
   - Varsayılan tema: **Elile deri** (`#9a6b3c`)
   - Skin açık gelir

Ayar ekranı:

```text
/Admin/AdminModernSkin/Configure
```

veya Yerel eklentiler → **Yapılandır**

---

## 4) Ayarlar (kullanıcı tekrar uğraşmasın)

| Alan | Ne değiştirir |
|------|----------------|
| Modern skin aktif | Aç/kapa (kapa = klasik AdminLTE) |
| Hazır tema | Elile / Slate / Ocean / Ink / Wine — menü + panel + dashboard birlikte |
| Vurgu rengi | Buton, aktif menü, link |
| Menü arka planı / yazı | Sol sidebar |
| Üst bar / sayfa zemini | Header + content background |
| Dashboard bilgi/başarı/uyarı/tehlike | Ana sayfa `small-box` / KPI renkleri |

**Öneri:** Marka rengine uygun bir **Hazır tema** seç → Kaydet. Tek tek renklerle uğraşma.

Manuel renk değiştirince tema **Özel** olur; kaydedince tüm admin sayfalarına uygulanır.

---

## 5) Nasıl çalışıyor? (kısa)

1. `IWidgetPlugin` → zone: `admin_header_before` (`AdminWidgetZones.HeaderBefore`)
2. ViewComponent ayarları okur; skin kapalıysa boş döner
3. CSS/JS, HTML minification body `<link>` silebildiği için **JS ile `head`’e inject** edilir
4. Renkler CSS değişkeni olarak inline `<style>` ile basılır (`--ams-accent`, `--ams-sidebar`, `--ams-kpi-*` …)
5. Core `_AdminScripts` / AdminLTE zincirine dokunulmaz

Disable plugin veya “Modern skin aktif = hayır” → eski görünüm anında geri gelir.

---

## 6) Başka projeye taşıma kontrol listesi

- [ ] `Plugins/Misc.AdminModernSkin` klasörü hedefte var (dll + Views + Content + plugin.json)
- [ ] nopCommerce sürümü 4.90 (veya SupportedVersions güncellendi)
- [ ] Site restart edildi
- [ ] Yerel eklentilerde **Yükle** yapıldı
- [ ] `/Admin/AdminModernSkin/Configure` açılıyor
- [ ] Dashboard / ürün listesi / edit’te yeni görünüm var
- [ ] Skin kapatılınca klasik admin geri geliyor

---

## 7) Sık sorunlar

| Belirti | Çözüm |
|---------|--------|
| Eklenti listede yok | Klasör adı `Misc.AdminModernSkin` olmalı; `plugin.json` + dll site kökündeki `Plugins` altında |
| Yüklü ama görünüm yok | Widget aktif mi kontrol et; Configure’da skin açık mı; hard refresh (`Ctrl+F5`) |
| CSS gelmiyor / eski CSS | `Default.cshtml` içindeki `assetVersion` query string cache kırar; yine de hard refresh dene |
| Publish’te DLL kilit hatası | Çalışan `Nop.Web` / IIS Express’i kapat, sonra build/publish |
| `rpswa.dswa.cache.json` IOException | Stuck MSBuild node’ları kapat, `obj` cache dosyasını sil, tekrar build |

---

## 8) Canlıya alma (özet)

1. Publish veya FTP ile `Plugins/Misc.AdminModernSkin` yükle  
2. App pool / site restart  
3. Canlı admin → Yerel eklentiler → **Yükle**  
4. Configure → hazır tema seç → Kaydet  

Tekrar tekrar CSS elle düzenlemeye gerek yok; renkler ayar ekranından yönetilir.

---

## 9) Versiyon notu

- Mevcut paket sürümü: **4.90.02**
- Güncellemede `UpdateAsync` locale + eksik setting alanlarını tamamlar
- Kaynak güncellenince hedefe klasörü tekrar kopyala; admin’de eklenti **yeniden yükle / güncelle** gerekebilir

---

## 10) Dokunulmaması gerekenler

Bu skin için hedef projede şunları fork etme:

- `Areas/Admin` Razor view’ları
- `_AdminScripts.cshtml` AdminLTE zinciri
- Storefront teması (ayrı yüzey)

Sadece plugin klasörünü taşıman yeterli.
