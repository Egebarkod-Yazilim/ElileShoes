# Elile Shoes E-ticaret

Proje, resmi nopCommerce **5.00.2** kaynakları ve **.NET 10** üzerinde çalışır.
DYSHOES teması ve mağazaya özel ödeme/entegrasyon eklentileri korunmuştur.

Gereksinimler: .NET 10 SDK (global.json: 10.0.401 veya aynı özellik bandının daha yeni yaması),
Visual Studio kullanılıyorsa Visual Studio 2026 (18.0+) ve SQL Server.
Sunucuda ASP.NET Core 10 Hosting Bundle kurulmalıdır.

```powershell
.\scripts\dotnet.ps1 build src/NopCommerce.sln -m:2
.\scripts\dotnet.ps1 test src/Tests/Nop.Tests/Nop.Tests.csproj --no-build
```

Yardımcı komut, kullanıcı dizinine kurulan .NET 10 SDK'sını da bulur ve alt derleme
işlemlerinin aynı dotnet sürümünü kullanmasını sağlar.

Veritabanı geçişi uygulamanın ilk açılışında resmi 5.00 migration'larıyla yapılır.
4.90 veritabanını açmadan önce doğrulanmış bir SQL yedeği alınmalıdır.
Eski uygulama sürümü yükseltilmiş veritabanıyla çalıştırılmamalıdır; geri dönüşte
uygulama dosyaları ve veritabanı birlikte önceki yedekten geri yüklenmelidir.

Kaynak: https://github.com/nopSolutions/nopCommerce/releases/tag/release-5.00.2


