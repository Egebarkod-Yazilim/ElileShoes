/* Korgun aktarimini nopCommerce SQL Server veritabaninda salt-okunur kontrol eder. */
DECLARE @Sku nvarchar(400) = N'241435'; -- İncelenecek Korgün StockId / nopCommerce SKU
DECLARE @ProductId int;

SELECT TOP (1) @ProductId = Id
FROM dbo.Product
WHERE Sku = @Sku;

IF @ProductId IS NULL
BEGIN
    SELECT N'Ürün bulunamadı' AS Sonuc, @Sku AS ArananSku;
    RETURN;
END;

-- 1) Ürünün nopCommerce ürün tablosunda kayıtlı temel alanları
SELECT
    Id, Name, Sku, Gtin, ManufacturerPartNumber, Price, StockQuantity,
    ManageInventoryMethodId, ShortDescription, FullDescription, MetaTitle,
    Published, AdminComment
FROM dbo.Product
WHERE Id = @ProductId;

-- 2) İçe aktarılan Korgün ürün detay JSON'u (fiyatlar, barkodlar, varyant detayları vb.)
;WITH ProductData AS
(
    SELECT AdminComment,
           CASE
               WHEN CHARINDEX(CHAR(10), AdminComment) > 0
                   THEN LTRIM(RTRIM(SUBSTRING(AdminComment, CHARINDEX(CHAR(10), AdminComment) + 1, LEN(AdminComment))))
               ELSE N''
           END AS RawJson
    FROM dbo.Product
    WHERE Id = @ProductId
)
SELECT
    CASE WHEN AdminComment LIKE N'[[]Korgun API import]%' THEN 1 ELSE 0 END AS KorgunImportIsareti,
    ISJSON(RawJson) AS JsonGecerliMi,
    JSON_VALUE(RawJson, '$.stockId') AS KorgunStockId,
    JSON_VALUE(RawJson, '$.productName') AS KorgunUrunAdi,
    JSON_VALUE(RawJson, '$.description') AS KorgunAciklama,
    JSON_VALUE(RawJson, '$.categoryName') AS KorgunKategori,
    JSON_VALUE(RawJson, '$.maniifactureBrand') AS KorgunMarka,
    JSON_VALUE(RawJson, '$.eanID') AS KorgunEan,
    JSON_VALUE(RawJson, '$.genderId') AS Cinsiyet,
    JSON_VALUE(RawJson, '$.stockTypeName') AS UrunTipi,
    JSON_VALUE(RawJson, '$.rayon') AS Raf,
    JSON_QUERY(RawJson, '$.salesPricesList') AS KorgunFiyatListesi,
    JSON_QUERY(RawJson, '$.stockBarcodeList') AS KorgunBarkodVeVaryantlar,
    RawJson AS KorgunHamDetayJson
FROM ProductData;

-- 3) nopCommerce'e kaydedilmiş ürün görselleri ve binary boyutları
SELECT
    ppm.DisplayOrder,
    p.Id AS PictureId,
    p.MimeType,
    p.SeoFilename,
    p.VirtualPath,
    DATALENGTH(pb.BinaryData) AS ResimByteSayisi
FROM dbo.Product_Picture_Mapping AS ppm
JOIN dbo.Picture AS p ON p.Id = ppm.PictureId
LEFT JOIN dbo.PictureBinary AS pb ON pb.PictureId = p.Id
WHERE ppm.ProductId = @ProductId
ORDER BY ppm.DisplayOrder, p.Id;

-- 4) Ürüne bağlı kategori ve markalar
SELECT N'Kategori' AS Tur, c.Id, c.Name
FROM dbo.Product_Category_Mapping AS pcm
JOIN dbo.Category AS c ON c.Id = pcm.CategoryId
WHERE pcm.ProductId = @ProductId
UNION ALL
SELECT N'Marka' AS Tur, m.Id, m.Name
FROM dbo.Product_Manufacturer_Mapping AS pmm
JOIN dbo.Manufacturer AS m ON m.Id = pmm.ManufacturerId
WHERE pmm.ProductId = @ProductId;

-- 5) Beden/renk varyant barkodu ve stokları
SELECT Id, ProductId, Sku, Gtin, StockQuantity, AttributesXml
FROM dbo.ProductAttributeCombination
WHERE ProductId = @ProductId
ORDER BY Id;
