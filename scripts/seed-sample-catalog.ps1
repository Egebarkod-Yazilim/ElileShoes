# DYSHOES sample catalog seed â€” categories + products for PLP testing
$ErrorActionPreference = 'Stop'
$cs = "Data Source=localhost;Initial Catalog=Dyshose;Integrated Security=True;TrustServerCertificate=True"
$conn = New-Object System.Data.SqlClient.SqlConnection $cs
$conn.Open()

function Exec-Scalar($sql, $params) {
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $sql
    if ($params) { foreach ($k in $params.Keys) { [void]$cmd.Parameters.AddWithValue($k, $params[$k]) } }
    return $cmd.ExecuteScalar()
}

function Exec-NonQuery($sql, $params) {
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $sql
    if ($params) { foreach ($k in $params.Keys) { [void]$cmd.Parameters.AddWithValue($k, $params[$k]) } }
    [void]$cmd.ExecuteNonQuery()
}

function Ensure-Category([string]$name, [string]$slug, [int]$parentId, [int]$pictureId, [int]$order, [bool]$showOnHome = $false) {
    $id = Exec-Scalar "SELECT Id FROM Category WHERE Name=@n AND ParentCategoryId=@p AND Deleted=0" @{ n = $name; p = $parentId }
    if ($id) {
        Exec-NonQuery "UPDATE Category SET Published=1, DisplayOrder=@o, ShowOnHomepage=@h WHERE Id=@id" @{ o = $order; h = [int]$showOnHome; id = $id }
        Write-Host "category exists: $name ($id)"
    }
    else {
        $id = Exec-Scalar @"
INSERT INTO Category (
  Name, CategoryTemplateId, ParentCategoryId, PictureId, PageSize, AllowCustomersToSelectPageSize,
  ShowOnHomepage, SubjectToAcl, LimitedToStores, Published, Deleted, DisplayOrder,
  CreatedOnUtc, UpdatedOnUtc, PriceRangeFiltering, PriceFrom, PriceTo, ManuallyPriceRange,
  RestrictFromVendors, PageSizeOptions
) OUTPUT INSERTED.Id VALUES (
  @n, 1, @parent, @pic, 12, 1,
  @home, 0, 0, 1, 0, @ord,
  SYSUTCDATETIME(), SYSUTCDATETIME(), 1, 0, 10000, 1,
  0, N'6, 3, 9, 18'
)
"@ @{ n = $name; parent = $parentId; pic = $pictureId; home = [int]$showOnHome; ord = $order }
        Write-Host "category created: $name ($id)"
    }

    $slugExists = Exec-Scalar "SELECT Id FROM UrlRecord WHERE EntityName='Category' AND EntityId=@id AND IsActive=1" @{ id = $id }
    if (-not $slugExists) {
        $slugTaken = Exec-Scalar "SELECT Id FROM UrlRecord WHERE Slug=@s" @{ s = $slug }
        if ($slugTaken) { $slug = "$slug-$id" }
        Exec-NonQuery "INSERT INTO UrlRecord (EntityName, Slug, EntityId, IsActive, LanguageId) VALUES ('Category', @s, @id, 1, 0)" @{ s = $slug; id = $id }
    }
    else {
        Exec-NonQuery "UPDATE UrlRecord SET Slug=@s WHERE Id=@ur" @{ s = $slug; ur = $slugExists }
    }

    $trLang = Exec-Scalar "SELECT Id FROM Language WHERE UniqueSeoCode='tr' OR Published=1 ORDER BY CASE WHEN UniqueSeoCode='tr' THEN 0 ELSE 1 END"
    if ($trLang) {
        $loc = Exec-Scalar "SELECT Id FROM LocalizedProperty WHERE LocaleKeyGroup='Category' AND LocaleKey='Name' AND LanguageId=@l AND EntityId=@id" @{ l = $trLang; id = $id }
        if (-not $loc) {
            Exec-NonQuery "INSERT INTO LocalizedProperty (LocaleKeyGroup, LocaleKey, LocaleValue, LanguageId, EntityId) VALUES ('Category','Name',@v,@l,@id)" @{ v = $name; l = $trLang; id = $id }
        }
    }

    return [int]$id
}

function Ensure-ProductMapping([int]$categoryId, [int]$productId, [int]$order = 1, [bool]$featured = $false) {
    $exists = Exec-Scalar "SELECT Id FROM Product_Category_Mapping WHERE CategoryId=@c AND ProductId=@p" @{ c = $categoryId; p = $productId }
    if (-not $exists) {
        Exec-NonQuery "INSERT INTO Product_Category_Mapping (CategoryId, ProductId, IsFeaturedProduct, DisplayOrder) VALUES (@c,@p,@f,@o)" @{ c = $categoryId; p = $productId; f = [int]$featured; o = $order }
    }
    elseif ($featured) {
        Exec-NonQuery "UPDATE Product_Category_Mapping SET IsFeaturedProduct=1 WHERE CategoryId=@c AND ProductId=@p" @{ c = $categoryId; p = $productId }
    }
}

function Insert-Product(
    [string]$name, [string]$sku, [string]$short, [decimal]$price, [decimal]$oldPrice,
    [int]$pictureId, [string]$slug, [int[]]$categoryIds, [bool]$onHome = $false
) {
    $id = Exec-Scalar "SELECT Id FROM Product WHERE Sku=@sku AND Deleted=0" @{ sku = $sku }
    if ($id) {
        Write-Host "product exists: $sku ($id)"
    }
    else {
        $id = Exec-Scalar @"
INSERT INTO Product (
  Name, Sku, ShortDescription, FullDescription,
  ProductTypeId, ParentGroupedProductId, VisibleIndividually, ProductTemplateId, VendorId,
  ShowOnHomepage, AllowCustomerReviews, ApprovedRatingSum, NotApprovedRatingSum, ApprovedTotalReviews, NotApprovedTotalReviews,
  SubjectToAcl, LimitedToStores, IsGiftCard, GiftCardTypeId, RequireOtherProducts, AutomaticallyAddRequiredProducts,
  IsDownload, DownloadId, UnlimitedDownloads, MaxNumberOfDownloads, DownloadActivationTypeId, HasSampleDownload, SampleDownloadId, HasUserAgreement,
  IsRecurring, RecurringCycleLength, RecurringCyclePeriodId, RecurringTotalCycles, IsRental, RentalPriceLength, RentalPricePeriodId,
  IsShipEnabled, IsFreeShipping, ShipSeparately, AdditionalShippingCharge, DeliveryDateId, IsTaxExempt, TaxCategoryId,
  ManageInventoryMethodId, ProductAvailabilityRangeId, UseMultipleWarehouses, WarehouseId, StockQuantity,
  DisplayStockAvailability, DisplayStockQuantity, MinStockQuantity, LowStockActivityId, NotifyAdminForQuantityBelow, BackorderModeId, AllowBackInStockSubscriptions,
  OrderMinimumQuantity, OrderMaximumQuantity, AllowAddingOnlyExistingAttributeCombinations, DisplayAttributeCombinationImagesOnly,
  NotReturnable, DisableBuyButton, DisableWishlistButton, AvailableForPreOrder, CallForPrice,
  Price, OldPrice, ProductCost, CustomerEntersPrice, MinimumCustomerEnteredPrice, MaximumCustomerEnteredPrice,
  BasepriceEnabled, BasepriceAmount, BasepriceUnitId, BasepriceBaseAmount, BasepriceBaseUnitId, MarkAsNew,
  Weight, Length, Width, Height, DisplayOrder, Published, Deleted, CreatedOnUtc, UpdatedOnUtc, AgeVerification, MinimumAgeToPurchase
) OUTPUT INSERTED.Id VALUES (
  @name, @sku, @short, @full,
  5, 0, 1, 1, 0,
  @home, 1, 0, 0, 0, 0,
  0, 0, 0, 0, 0, 0,
  0, 0, 1, 0, 0, 0, 0, 0,
  0, 0, 0, 0, 0, 0, 0,
  1, 0, 0, 0, 0, 0, 5,
  1, 0, 0, 0, 80,
  1, 0, 0, 1, 1, 0, 0,
  1, 10000, 0, 0,
  0, 0, 0, 0, 0,
  @price, @old, 0, 0, 0, 0,
  0, 0, 0, 0, 0, 0,
  1, 30, 12, 10, 0, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME(), 0, 0
)
"@ @{
            name = $name; sku = $sku; short = $short; full = "<p>$short</p>"
            home = [int]$onHome; price = $price; old = $oldPrice
        }

        Exec-NonQuery "INSERT INTO Product_Picture_Mapping (ProductId, PictureId, DisplayOrder) VALUES (@p,@pic,1)" @{ p = $id; pic = $pictureId }

        $slugExists = Exec-Scalar "SELECT Id FROM UrlRecord WHERE Slug=@s" @{ s = $slug }
        if (-not $slugExists) {
            Exec-NonQuery "INSERT INTO UrlRecord (EntityName, Slug, EntityId, IsActive, LanguageId) VALUES ('Product', @s, @p, 1, 0)" @{ s = $slug; p = $id }
        }

        $trLang = Exec-Scalar "SELECT Id FROM Language WHERE UniqueSeoCode='tr' OR Published=1 ORDER BY CASE WHEN UniqueSeoCode='tr' THEN 0 ELSE 1 END"
        if ($trLang) {
            Exec-NonQuery "INSERT INTO LocalizedProperty (LocaleKeyGroup, LocaleKey, LocaleValue, LanguageId, EntityId) VALUES ('Product','Name',@v,@l,@p)" @{ v = $name; l = $trLang; p = $id }
            Exec-NonQuery "INSERT INTO LocalizedProperty (LocaleKeyGroup, LocaleKey, LocaleValue, LanguageId, EntityId) VALUES ('Product','ShortDescription',@v,@l,@p)" @{ v = $short; l = $trLang; p = $id }
        }

        Write-Host "product created: $sku ($id)"
    }

    $order = 1
    foreach ($catId in $categoryIds) {
        Ensure-ProductMapping -categoryId $catId -productId $id -order $order
        $order++
    }

    return [int]$id
}

# Reuse existing pictures
$picHeel1 = 3
$picHeel2 = 4
$picHeel3 = 5
$picSneaker1 = 6
$picSneaker2 = 7
$picSneaker3 = 8
$picSneaker4 = 9
$picFloral = 10
$picCat = 11

Write-Host "=== Creating categories ==="

# Rename legacy sneakers category
Exec-NonQuery "UPDATE Category SET Name=N'Sneaker', DisplayOrder=20, Published=1 WHERE Id=1" @{}
Exec-NonQuery "UPDATE UrlRecord SET Slug='sneaker' WHERE EntityName='Category' AND EntityId=1" @{}

$topuklu = Ensure-Category "Topuklu AyakkabÄ±" "topuklu" 0 $picCat 1 $true
$stiletto = Ensure-Category "Stiletto" "stiletto" $topuklu $picHeel1 1
$kisaTopuk = Ensure-Category "KÄ±sa Topuklu" "kisa-topuklu" $topuklu $picHeel2 2
$yuksekTopuk = Ensure-Category "YÃ¼ksek Topuklu" "yuksek-topuklu" $topuklu $picHeel3 3
$platform = Ensure-Category "Platform Topuklu" "platform-topuklu" $topuklu $picHeel1 4
$kalinTopuk = Ensure-Category "KalÄ±n Topuklu" "kalin-topuklu" $topuklu $picHeel2 5
$topukluSandalet = Ensure-Category "Topuklu Sandalet" "topuklu-sandalet" $topuklu $picHeel3 6

$loafer = Ensure-Category "Loafer & Babet" "loafer-babet" 0 $picHeel1 10 $true
$bot = Ensure-Category "Bot & Ã‡izme" "bot-cizme" 0 $picHeel2 11 $true
$kadin = Ensure-Category "KadÄ±n" "kadin" 0 $picHeel3 2 $true
$erkek = Ensure-Category "Erkek" "erkek" 0 $picSneaker1 3 $true

Write-Host "=== Creating products ==="

$heelProducts = @(
    @{ Name = "353 Siyah Cilt Topuklu KadÄ±n AyakkabÄ±"; Sku = "INR-353-BLK"; Short = "Siyah cilt, ince stiletto topuk."; Price = 1399; Old = 1749; Pic = $picHeel1; Slug = "353-siyah-cilt-topuklu"; Cats = @($topuklu, $stiletto, $kadin) },
    @{ Name = "361 Krem Deri Stiletto"; Sku = "INR-361-CRM"; Short = "Krem deri, zarif stiletto siluet."; Price = 1599; Old = 1999; Pic = $picHeel2; Slug = "361-krem-deri-stiletto"; Cats = @($topuklu, $stiletto, $kadin) },
    @{ Name = "402 Bordo Kadife Stiletto"; Sku = "INR-402-BRD"; Short = "Bordo kadife, gece stiletto modeli."; Price = 1499; Old = 0; Pic = $picHeel3; Slug = "402-bordo-kadife-stiletto"; Cats = @($topuklu, $stiletto, $kadin) },
    @{ Name = "418 Bej KÄ±sa Topuklu AyakkabÄ±"; Sku = "INR-418-BEJ"; Short = "GÃ¼nlÃ¼k kullanÄ±m iÃ§in kÄ±sa topuk."; Price = 1299; Old = 1599; Pic = $picHeel1; Slug = "418-bej-kisa-topuklu"; Cats = @($topuklu, $kisaTopuk, $kadin) },
    @{ Name = "425 Lacivert SÃ¼et KÄ±sa Topuk"; Sku = "INR-425-NVY"; Short = "Lacivert sÃ¼et, konforlu kÄ±sa topuk."; Price = 1349; Old = 0; Pic = $picHeel2; Slug = "425-lacivert-suet-kisa-topuk"; Cats = @($topuklu, $kisaTopuk, $kadin) },
    @{ Name = "430 Siyah Rugan KÄ±sa Topuk"; Sku = "INR-430-BLK"; Short = "Siyah rugan, ofis stili kÄ±sa topuk."; Price = 1249; Old = 1549; Pic = $picHeel3; Slug = "430-siyah-rugan-kisa-topuk"; Cats = @($topuklu, $kisaTopuk, $kadin) },
    @{ Name = "512 KÄ±rmÄ±zÄ± YÃ¼ksek Topuk"; Sku = "INR-512-RED"; Short = "KÄ±rmÄ±zÄ± deri, yÃ¼ksek topuklu model."; Price = 1699; Old = 2099; Pic = $picHeel1; Slug = "512-kirmizi-yuksek-topuk"; Cats = @($topuklu, $yuksekTopuk, $kadin) },
    @{ Name = "518 Siyah Saten YÃ¼ksek Topuk"; Sku = "INR-518-BLK"; Short = "Siyah saten, gece koleksiyonu."; Price = 1799; Old = 0; Pic = $picHeel2; Slug = "518-siyah-saten-yuksek-topuk"; Cats = @($topuklu, $yuksekTopuk, $kadin) },
    @{ Name = "520 AltÄ±n Platform Topuk"; Sku = "INR-520-GLD"; Short = "AltÄ±n detaylÄ± platform topuk."; Price = 1899; Old = 2299; Pic = $picHeel3; Slug = "520-altin-platform-topuk"; Cats = @($topuklu, $platform, $kadin) },
    @{ Name = "524 Beyaz Platform Sandalet"; Sku = "INR-524-WHT"; Short = "YazlÄ±k beyaz platform sandalet."; Price = 1199; Old = 0; Pic = $picHeel1; Slug = "524-beyaz-platform-sandalet"; Cats = @($topuklu, $platform, $kadin) },
    @{ Name = "601 Kahve KalÄ±n Topuk"; Sku = "INR-601-BRN"; Short = "Kahve deri, kalÄ±n topuklu model."; Price = 1449; Old = 1799; Pic = $picHeel2; Slug = "601-kahve-kalin-topuk"; Cats = @($topuklu, $kalinTopuk, $kadin) },
    @{ Name = "608 Gri KalÄ±n Topuk"; Sku = "INR-608-GRY"; Short = "Gri sÃ¼et, stabil kalÄ±n topuk."; Price = 1399; Old = 0; Pic = $picHeel3; Slug = "608-gri-kalin-topuk"; Cats = @($topuklu, $kalinTopuk, $kadin) },
    @{ Name = "615 Nude Topuklu Sandalet"; Sku = "INR-615-NUD"; Short = "Nude deri, ince bantlÄ± sandalet."; Price = 1099; Old = 1349; Pic = $picHeel1; Slug = "615-nude-topuklu-sandalet"; Cats = @($topuklu, $topukluSandalet, $kadin) },
    @{ Name = "622 Siyah Topuklu Sandalet"; Sku = "INR-622-BLK"; Short = "Siyah deri, topuklu sandalet."; Price = 1149; Old = 0; Pic = $picHeel2; Slug = "622-siyah-topuklu-sandalet"; Cats = @($topuklu, $topukluSandalet, $kadin) },
    @{ Name = "701 Krem Loafer"; Sku = "INR-701-CRM"; Short = "Krem deri kadÄ±n loafer."; Price = 1499; Old = 1799; Pic = $picHeel3; Slug = "701-krem-loafer"; Cats = @($loafer, $kadin) },
    @{ Name = "708 Siyah Babet"; Sku = "INR-708-BLK"; Short = "Siyah deri babet modeli."; Price = 999; Old = 0; Pic = $picHeel1; Slug = "708-siyah-babet"; Cats = @($loafer, $kadin) },
    @{ Name = "715 Bej Babet"; Sku = "INR-715-BEJ"; Short = "Bej deri, gÃ¼nlÃ¼k babet."; Price = 949; Old = 1199; Pic = $picHeel2; Slug = "715-bej-babet"; Cats = @($loafer, $kadin) },
    @{ Name = "801 Siyah Chelsea Bot"; Sku = "INR-801-BLK"; Short = "Siyah deri chelsea bot."; Price = 2199; Old = 2599; Pic = $picHeel3; Slug = "801-siyah-chelsea-bot"; Cats = @($bot, $kadin) },
    @{ Name = "808 Kahve Diz AltÄ± Ã‡izme"; Sku = "INR-808-BRN"; Short = "Kahve sÃ¼et diz altÄ± Ã§izme."; Price = 2499; Old = 0; Pic = $picHeel1; Slug = "808-kahve-diz-alti-cizme"; Cats = @($bot, $kadin) },
    @{ Name = "815 Gri Combat Bot"; Sku = "INR-815-GRY"; Short = "Gri deri combat bot."; Price = 1999; Old = 2399; Pic = $picHeel2; Slug = "815-gri-combat-bot"; Cats = @($bot, $kadin) }
)

foreach ($p in $heelProducts) {
    Insert-Product -name $p.Name -sku $p.Sku -short $p.Short -price $p.Price -oldPrice $p.Old `
        -pictureId $p.Pic -slug $p.Slug -categoryIds $p.Cats -onHome ($p.Sku -in @('INR-353-BLK', 'INR-361-CRM', 'INR-512-RED', 'INR-520-GLD'))
}

# Map existing sneaker products to sneaker + gender categories
$sneakerSkus = @(
    @{ Sku = 'INR-AUR-01'; Cats = @(1, $kadin, $loafer) },
    @{ Sku = 'INR-NOC-01'; Cats = @(1, $erkek, $loafer) },
    @{ Sku = 'INR-STU-01'; Cats = @(1, $kadin, $erkek) },
    @{ Sku = 'INR-MNT-01'; Cats = @(1, $kadin) },
    @{ Sku = 'INR-MRN-01'; Cats = @(1, $erkek) },
    @{ Sku = 'INR-NVY-01'; Cats = @(1, $erkek) },
    @{ Sku = 'INR-ARG-01'; Cats = @(1, $kadin) },
    @{ Sku = 'INR-BOT-01'; Cats = @(1, $kadin) }
)

foreach ($s in $sneakerSkus) {
    $productId = Exec-Scalar "SELECT Id FROM Product WHERE Sku=@sku AND Deleted=0" @{ sku = $s.Sku }
    if ($productId) {
        foreach ($catId in $s.Cats) {
            Ensure-ProductMapping -categoryId $catId -productId $productId
        }
    }
}

# Extra sneaker products for fuller grid
$sneakerProducts = @(
    @{ Name = "Urban Runner Beyaz"; Sku = "INR-SNK-01"; Short = "Beyaz gÃ¼nlÃ¼k sneaker."; Price = 1899; Old = 2299; Pic = $picSneaker1; Slug = "urban-runner-beyaz"; Cats = @(1, $kadin) },
    @{ Name = "City Knit Lacivert"; Sku = "INR-SNK-02"; Short = "Lacivert Ã¶rgÃ¼ sneaker."; Price = 1799; Old = 0; Pic = $picSneaker2; Slug = "city-knit-lacivert"; Cats = @(1, $erkek) },
    @{ Name = "Retro Court Krem"; Sku = "INR-SNK-03"; Short = "Krem deri court sneaker."; Price = 1999; Old = 2399; Pic = $picSneaker3; Slug = "retro-court-krem"; Cats = @(1, $kadin, $erkek) },
    @{ Name = "Active Mesh Gri"; Sku = "INR-SNK-04"; Short = "Gri mesh spor sneaker."; Price = 1699; Old = 0; Pic = $picSneaker4; Slug = "active-mesh-gri"; Cats = @(1, $erkek) },
    @{ Name = "Floral Step YeÅŸil"; Sku = "INR-SNK-05"; Short = "Botanik baskÄ±lÄ± sneaker."; Price = 1599; Old = 1899; Pic = $picFloral; Slug = "floral-step-yesil"; Cats = @(1, $kadin) },
    @{ Name = "Lite Walk Siyah"; Sku = "INR-SNK-06"; Short = "Hafif tabanlÄ± siyah sneaker."; Price = 1749; Old = 0; Pic = $picSneaker1; Slug = "lite-walk-siyah"; Cats = @(1, $kadin, $erkek) }
)

foreach ($p in $sneakerProducts) {
    Insert-Product -name $p.Name -sku $p.Sku -short $p.Short -price $p.Price -oldPrice $p.Old `
        -pictureId $p.Pic -slug $p.Slug -categoryIds $p.Cats
}

$catCount = Exec-Scalar "SELECT COUNT(*) FROM Category WHERE Deleted=0 AND Published=1" @{}
$prodCount = Exec-Scalar "SELECT COUNT(*) FROM Product WHERE Deleted=0 AND Published=1" @{}
Write-Host "=== Done ==="
Write-Host "Categories: $catCount"
Write-Host "Products: $prodCount"
Write-Host "Test URLs:"
Write-Host "  /topuklu"
Write-Host "  /stiletto"
Write-Host "  /kisa-topuklu"
Write-Host "  /sneaker"
Write-Host "  /loafer-babet"
Write-Host "  /bot-cizme"
Write-Host "  /kadin"

$conn.Close()

