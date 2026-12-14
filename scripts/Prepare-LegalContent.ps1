param(
    [Parameter(Mandatory)][string]$PrivacyPath,
    [Parameter(Mandatory)][string]$SalePath
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$contentDir = Join-Path $repoRoot 'src/Presentation/Nop.Web/Themes/DYSHOES/Content/legal'
New-Item -ItemType Directory -Path $contentDir -Force | Out-Null

function ConvertTo-LegalHtml($Sections) {
    $toc = [Text.StringBuilder]::new()
    $cards = [Text.StringBuilder]::new()
    for ($i = 0; $i -lt $Sections.Count; $i++) {
        $section = $Sections[$i]
        $title = [Net.WebUtility]::HtmlEncode($section.Title)
        $id = 'bolum-' + ($i + 1)
        [void]$toc.Append("<a href=`"#$id`">$title</a>")
        [void]$cards.Append("<section class=`"DYSHOES-legal-section`" id=`"$id`" aria-labelledby=`"$id-title`"><span class=`"DYSHOES-legal-number`" aria-hidden=`"true`">$('{0:00}' -f ($i + 1))</span><div><h2 id=`"$id-title`">$title</h2>")
        foreach ($paragraph in $section.Paragraphs) {
            if (-not [string]::IsNullOrWhiteSpace($paragraph)) {
                $encoded = [Net.WebUtility]::HtmlEncode($paragraph.Trim())
                [void]$cards.Append("<p>$encoded</p>")
            }
        }
        [void]$cards.Append('</div></section>')
    }
    return '<div class="DYSHOES-legal-layout"><nav class="DYSHOES-legal-toc" aria-label="Bu sayfadaki bölümler"><span>BU SAYFADA</span>' + $toc.ToString() + '</nav><div class="DYSHOES-legal-sections">' + $cards.ToString() + '</div></div>'
}

function Read-LegalSections($Path, $HeadingPattern) {
    $lines = Get-Content -LiteralPath $Path
    $sections = [Collections.Generic.List[object]]::new()
    $current = $null
    foreach ($line in ($lines | Select-Object -Skip 1)) {
        $text = $line.Trim()
        if (-not $text) { continue }
        if ($text -match $HeadingPattern) {
            $current = [pscustomobject]@{ Title = $text; Paragraphs = [Collections.Generic.List[string]]::new() }
            $sections.Add($current)
        } elseif ($null -ne $current) {
            $current.Paragraphs.Add($text)
        } else { throw "İlk içerik başlığı bulunamadı: $Path" }
    }
    return $sections.ToArray()
}

$privacyHeads = @(
 'Kanun Hakkında Genel Bilgilendirme', 'Veri Sorumlusu Bilgilendirmesi',
 'Kişisel Verileriniz ne şekilde işlenebilecektir?',
 'Kişisel verilerinizin işlenme amaçları ve hukuki sebepleri nelerdir?',
 'Kişisel verilerinizi aktarabileceğimiz kişi veya kuruluşlar hakkında bilgilendirme',
 'Kişisel verileriniz nasıl toplanmaktadır?',
 '6698 sayılı Kişisel Verilerin Korunması Kanunu uyarınca haklarınız nelerdir?',
 'Değerli üyemiz / ziyaretçimiz,'
)
$privacyPattern = '^(' + (($privacyHeads | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')$'
$privacy = @(Read-LegalSections $privacyPath $privacyPattern)
$sale = @(Read-LegalSections $salePath '^\d+\.\s+[A-ZÇĞİÖŞÜ]')
if ($privacy.Count -ne 8 -or $sale.Count -ne 10) { throw 'Kaynak metinlerin bölüm sayıları beklenenle eşleşmedi.' }

$cookies = @(
 [pscustomobject]@{ Title = 'Çerez Politikası'; Paragraphs = @('İnternet sitemizden en verimli şekilde faydalanabilmeniz ve kullanıcı deneyiminizi geliştirebilmek için Cookie kullanıyoruz. Cookie kullanılmasını tercih etmezseniz tarayıcınızın ayarlarından Cookieleri silebilir ya da engelleyebilirsiniz. Ancak bunun internet sitemizi kullanımınızı etkileyebileceğini hatırlatmak isteriz. Tarayıcınızdan Cookie ayarlarınızı değiştirmediğiniz sürece bu sitede Cookie kullanımını kabul ettiğinizi varsayacağız.') },
 [pscustomobject]@{ Title = 'Cookie Nedir ve Neden Kullanılmaktadır?'; Paragraphs = @(
 'Cookieler, ziyaret ettiğiniz internet siteleri tarafından tarayıcılar aracılığıyla cihazınıza veya ağ sunucusuna depolanan küçük metin dosyalarıdır.',
 'İnternet Sitemizde Cookie kullanılmasının başlıca amaçları aşağıda sıralanmaktadır:',
 '– İnternet sitesinin işlevselliğini ve performansını arttırmak yoluyla sizlere sunulan hizmetleri geliştirmek,',
 '– İnternet sitesini iyileştirmek ve internet sitesi üzerinden yeni özellikler sunmak ve sunulan özellikleri sizlerin tercihlerine göre kişiselleştirmek;',
 '– İnternet sitesinin, sizin ve şirketimizin hukuki ve ticari güvenliğinin teminini sağlamak.') },
 [pscustomobject]@{ Title = 'İnternet Sitemizde Kullanılan Cookieler'; Paragraphs = @(
 'Teknik Cookieler: Teknik Cookieler ile internet sitesinin çalışmasının sağlanmakta, internet sitesinin çalışmayan sayfaları ve alanları tespit edilmektedir.',
 'Otantikasyon Cookieleri: Ziyaretçiler, şifrelerini kullanarak internet sitesine giriş yapmaları durumunda, bu tür Cookieler ile ziyaretçinin internet sitesinde ziyaret ettiği her bir sayfada site kullanıcısı olduğu belirlenerek, kullanıcının her sayfada şifresini yeniden girmesi önlenir.',
 'Flash Cookieler: İnternet sitesinde yer alan görüntü veya ses içeriklerini etkinleştirmek için kullanılan Cookie türleridir.',
 'Kişiselleştirme Cookieleri: Kullanıcıların tercihlerini farklı internet sitelerinin farklı sayfalarını ziyarette de hatırlamak için kullanılan Cookielerdir. Örneğin, seçmiş olduğunuz dil tercihinizin hatırlanması.',
 'Analitik Cookieler: Internet sitesini ziyaret edenlerin sayıları, internet sitesinde görüntülenen sayfaların tespiti, internet sitesi ziyaret saatleri, internet sitesi sayfaları kaydırma hareketleri gibi analitik sonuçların üretimini sağlayan Cookielerdir.') }
)
foreach ($entry in @(@{ Name='privacy'; Sections=$privacy }, @{ Name='sales'; Sections=$sale }, @{ Name='cookies'; Sections=$cookies })) {
    $html = ConvertTo-LegalHtml $entry.Sections
    [IO.File]::WriteAllText((Join-Path $contentDir ($entry.Name + '.html')), $html)
    Write-Output "$($entry.Name): $($entry.Sections.Count) bölüm"
}
