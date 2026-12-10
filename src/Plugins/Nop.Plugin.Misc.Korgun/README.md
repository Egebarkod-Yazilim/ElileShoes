# Korgün API plugin

This nopCommerce 4.90 plugin exposes all 51 operations in the supplied YUKIMO Korgün Swagger 2.0 contract through `KorgunApiClient.ExecuteAsync`.

Configure the API base URL and account in **Admin → Configuration → Local plugins → Korgün API**. The password is encrypted with nopCommerce's `IEncryptionService`, kept out of the form after saving, and the typed `HttpClient` request logger is disabled because the Swagger login contract places credentials in query parameters.

Use **API verilerini görüntüle** on the configuration page to call all 51 Swagger operations. The explorer shows HTTP method, query parameters and required fields. For operations with a JSON body it provides a starter template based on the Swagger model. Enter query parameters one per line as `Name=Value`; results are rendered as JSON in the admin page and are not saved in the store database. POST calls and the potentially import-triggering Trendyol `PullProductions` GET require explicit confirmation in the form.

Inject `KorgunApiClient` into a plugin service and use the Swagger method and path as the operation key:

```csharp
var result = await _korgunApiClient.ExecuteAsync(
    "GET /api/StockCards/GetAll",
    new Dictionary<string, string>
    {
        ["PageNumber"] = "1",
        ["PageSize"] = "100",
        ["IsPaged"] = "true"
    },
    cancellationToken: cancellationToken);
```

For operations with a Swagger JSON body, pass a `JsonNode` as the `body` argument. The client checks operation names, query parameter names, and required parameters against the generated `KorgunEndpoints` catalog. It logs in as needed, sends the Bearer token, and retries once after a 401.

The Products list includes **Korgün'den ürünleri getir**. It queues a paged import, then reports progress and created/updated/skipped/failed totals. Products match by Korgün stock ID/SKU, so subsequent imports update existing Korgün records and do not overwrite a non-Korgün product with the same SKU. Newly created products remain unpublished drafts. Stock card details, barcodes, selectable size/color variants and per-variant quantity, Korgün price lists, special fields, and same-host/base64 images are imported; Korgün category and manufacturer names are linked or created as unpublished records. The first positive Korgün price becomes the product price; all other source fields are kept in the nopCommerce product's admin comment as JSON. Review currency and tax mappings before publishing products.
