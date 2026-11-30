# API Referansı

- Temel adres: `http://localhost:8080` (Docker) veya `http://localhost:5010` (yerel)
- Sürüm: tüm iş endpoint'leri `/api/v1` altındadır
- Format: JSON (UTF-8), enum değerleri metin (`"Deposit"`, `"TRY"`), tarih-saatler ISO 8601, tutarlar 2 ondalıklı sayı
- Makine tarafından okunabilir sözleşme: [`openapi.json`](openapi.json) · etkileşimli arayüz: `/scalar/v1` (Production dışındaki ortamlarda)

## Kimlik doğrulama ve roller

İki tür kullanıcı vardır; ikisi de `Authorization: Bearer <accessToken>` ile çağrı yapar.

**Personel (client-credentials)**

```http
POST /api/v1/auth/token
{ "clientId": "operator", "clientSecret": "operator-dev-secret" }
```

**Bireysel müşteri** — yeni kullanıcı kayıt olur (yanıt doğrudan token'dır) ya da personelin açtığı mevcut müşteri bir kez dijital bankacılığı etkinleştirir; sonra e-posta + şifreyle giriş yapılır:

```http
POST /api/v1/auth/customers/register
{ "firstName": "Zehra", "lastName": "Doğan", "email": "zehra@example.com", "phoneNumber": "+905551234567", "nationalId": "21095170904", "password": "YeniMusteri2026" }
→ 201 Created  { "accessToken": "…", "tokenType": "Bearer", "expiresIn": 3600 }
```


```http
POST /api/v1/auth/customers/activate
{ "nationalId": "10000000146", "email": "ayse.yilmaz@example.com", "password": "DemoMusteri1" }
→ 204 No Content

POST /api/v1/auth/customers/token
{ "email": "ayse.yilmaz@example.com", "password": "DemoMusteri1" }
```

```json
{ "accessToken": "eyJhbGciOi...", "tokenType": "Bearer", "expiresIn": 3600 }
```

- Aktivasyon, personelin açtığı müşteri kaydındaki T.C. kimlik no ve e-postanın eşleşmesini ister; şifre en az 10 karakter, büyük/küçük harf ve rakam içermelidir. Şifre PBKDF2 ile saklanır, personel dahil kimse göremez.
- 5 hatalı girişte giriş 15 dakika kilitlenir (`SIGN_IN_LOCKED`). Bilinmeyen e-postalar da şifre doğrulaması kadar sürer; yanıt süresinden kayıtlı adres çıkarılamaz.
- Müşteri token'ı `role=customer` ve `customer_id` talebini taşır.

| Politika | Roller | Endpoint'ler |
|---|---|---|
| `CustomerManagement` | admin, operator | Müşteri oluşturma/güncelleme, hesap durumu |
| `CustomerDirectory` | admin, operator, auditor | Müşteri arama/listeleme |
| `AccountOpening` | admin, operator, customer | Hesap açma |
| `TransactionExecution` | admin, operator, customer | Yatırma, çekme, transfer, alıcı sorgulama |
| `LedgerRead` | admin, operator, auditor, customer | Müşteri/hesap/işlem okuma, hesap geçmişi |
| `StatementRead` | admin, auditor, customer | Hesap ekstresi |
| `Reporting` | admin, auditor | Nakit akışı, dönemsel rapor, istatistikler |
| anonim | — | `/api/v1/auth/*`, `/health/*`, `/openapi/v1.json`, `/scalar/v1` |

**Müşteri için sahiplik kuralları.** Rol bir endpoint'e erişim izni verir; kaydın müşteriye ait olup olmadığı ayrıca kontrol edilir:

| İşlem | Müşteri için kural |
|---|---|
| Müşteri, hesap, hesap geçmişi, ekstre okuma | Yalnızca kendi kayıtları; başkasına ait kayıt `404` döner (varlığı sızdırılmaz) |
| İşlem detayı | Kaynak veya hedef hesabı kendisine aitse görünür; defter kayıtlarından yalnızca kendi hesaplarınınkiler döner (alıcı, göndericinin bakiyesini göremez) |
| Hesap açma | Yalnızca kendi adına |
| Para yatırma / çekme | Yalnızca kendi hesaplarına / hesaplarından |
| Transfer | Kaynak kendi hesabı olmalı; hedef herhangi bir hesap olabilir |

## Endpoint özeti

| Metot | Yol | Açıklama | Başarılı yanıt |
|---|---|---|---|
| POST | `/api/v1/customers` | Müşteri oluştur | `201` + `Location`, `ETag` |
| GET | `/api/v1/customers?search=&page=&pageSize=` | Müşteri ara / listele | `200` sayfalı liste |
| GET | `/api/v1/customers/{customerId}` | Müşteri detayı | `200` + `ETag` |
| PUT | `/api/v1/customers/{customerId}` | Müşteri güncelle (`If-Match` opsiyonel) | `200` + yeni `ETag` |
| POST | `/api/v1/customers/{customerId}/accounts` | Hesap aç | `201` + `Location` |
| GET | `/api/v1/customers/{customerId}/accounts` | Müşterinin hesapları | `200` |
| GET | `/api/v1/accounts/{accountId}` | Hesap detayı ve bakiye | `200` |
| PUT | `/api/v1/accounts/{accountId}/status` | Aktif / pasif yap | `200` |
| GET | `/api/v1/accounts/recipient?accountNumber=` | Transfer öncesi alıcı sorgusu: para birimi, durum, maskeli ad | `200` |
| POST | `/api/v1/auth/customers/register` | Yeni müşteri kaydı (müşteri + giriş + TRY hesabı), doğrudan token döner | `201` token |
| POST | `/api/v1/auth/customers/activate` | Mevcut müşteri için dijital bankacılık aktivasyonu | `204` |
| POST | `/api/v1/auth/customers/token` | Müşteri girişi | `200` token |
| GET | `/api/v1/accounts/{accountId}/transactions` | Hesap bazlı işlem geçmişi | `200` sayfalı liste |
| POST | `/api/v1/transactions/deposits` | Para yatır | `201` (replay: `200`) |
| POST | `/api/v1/transactions/withdrawals` | Para çek | `201` (replay: `200`) |
| POST | `/api/v1/transactions/transfers` | Transfer | `201` (replay: `200`) |
| GET | `/api/v1/transactions/{transactionId}` | İşlem detayı (defter kayıtlarıyla) | `200` |
| GET | `/api/v1/transactions/by-reference/{referenceNumber}` | İşlem numarasıyla detay | `200` |
| GET | `/api/v1/reports/cash-flow` | Toplam para girişi/çıkışı | `200` |
| GET | `/api/v1/reports/periodic` | Günlük/haftalık/aylık rapor | `200` |
| GET | `/api/v1/reports/statistics` | Başarılı/başarısız istatistikleri | `200` |
| GET | `/api/v1/reports/accounts/{accountId}/statement` | Hesap hareket raporu (ekstre) | `200` |
| GET | `/health/live`, `/health/ready` | Canlılık / hazırlık | `200 Healthy` |

## Özel başlıklar

| Başlık | Yön | Anlamı |
|---|---|---|
| `Idempotency-Key` | istek | Para hareketlerinde opsiyonel, 1–64 karakter `[A-Za-z0-9._:-]`. Aynı anahtar + aynı içerik → ilk sonucun aynısı; aynı anahtar + farklı içerik → `422 IDEMPOTENCY_KEY_REUSED`. |
| `Idempotent-Replayed: true` | yanıt | Yanıt daha önce işlenmiş bir isteğin tekrarıdır; para tekrar hareket etmemiştir. |
| `ETag` / `If-Match` | yanıt / istek | Müşteri sürümü. `If-Match` güncel değilse `412 CUSTOMER_VERSION_MISMATCH`. `W/"…"` ve `*` kabul edilir. |
| `X-Correlation-Id` | ikisi | İstemci gönderirse aynen döner (en fazla 64 güvenli karakter), göndermezse üretilir; tüm loglarda ve hata gövdelerinde bulunur. |
| `Retry-After` | yanıt | `429` durumunda kaç saniye sonra tekrar denenebileceği. |
| `Location` | yanıt | Oluşturulan kaynağın adresi (`201`). |

## Müşteriler

### Oluşturma

```http
POST /api/v1/customers
{
  "firstName": "Ayşe",
  "lastName": "Yılmaz",
  "email": "Ayse.Yilmaz@Example.com",
  "phoneNumber": "+905321112233",
  "nationalId": "10000000146"
}
```

```json
{
  "id": "01a22c1d-3000-7727-a1d9-85ed78b45cab",
  "firstName": "Ayşe",
  "lastName": "Yılmaz",
  "email": "ayse.yilmaz@example.com",
  "phoneNumber": "+905321112233",
  "maskedNationalId": "10*******46",
  "createdAt": "2026-11-30T11:00:40.064356+00:00",
  "updatedAt": "2026-11-30T11:00:40.064356+00:00",
  "version": 757
}
```

Kurallar: ad/soyad harf, boşluk, `'`, `.`, `-` (en fazla 100); e-posta geçerli ve tekil (büyük/küçük harf duyarsız); telefon E.164 (`+905321234567`); T.C. kimlik no 11 hane ve kontrol basamakları geçerli, tekil ve değiştirilemez.

### Arama

`GET /api/v1/customers?search=yılmaz&page=1&pageSize=20` — ad-soyad veya e-postada, büyük/küçük harf duyarsız parçalı arama. Sıralama: en yeni önce.

### Güncelleme

```http
PUT /api/v1/customers/{customerId}
If-Match: "757"
{ "firstName": "Ayşe", "lastName": "Kaya", "email": "ayse.kaya@example.com", "phoneNumber": "+905321112233" }
```

## Hesaplar

```http
POST /api/v1/customers/{customerId}/accounts
{ "currency": "TRY" }
```

```json
{
  "id": "01a22c1d-31cb-7e8d-b1c6-bd511ccf1b23",
  "accountNumber": "4083964603889816",
  "customerId": "01a22c1d-3000-7727-a1d9-85ed78b45cab",
  "currency": "TRY",
  "balance": 0.00,
  "status": "Active",
  "createdAt": "2026-11-30T11:00:40.51+00:00",
  "updatedAt": "2026-11-30T11:00:40.51+00:00"
}
```

Para birimleri: `TRY`, `USD`, `EUR`, `GBP`. Durum değişikliği:

```http
PUT /api/v1/accounts/{accountId}/status
{ "status": "Inactive" }
```

`Inactive` hesaba para yatırılamaz, çekilemez, transfer yapılamaz/alınamaz (`422 ACCOUNT_INACTIVE`); aynı duruma tekrar geçiş etkisizdir (idempotent).

## Para hareketleri

```http
POST /api/v1/transactions/deposits
Idempotency-Key: salary-2026-11
{ "accountId": "…", "amount": 1000.50, "description": "salary" }

POST /api/v1/transactions/withdrawals
{ "accountId": "…", "amount": 200.00 }

POST /api/v1/transactions/transfers
{ "sourceAccountId": "…", "destinationAccountId": "…", "amount": 250.00, "description": "rent" }

POST /api/v1/transactions/transfers
{ "sourceAccountId": "…", "destinationAccountNumber": "4013736294501222", "amount": 250.00 }
```

Transferde hedef ya `destinationAccountId` ya da `destinationAccountNumber` (16 hane, boşluklar yok sayılır) ile verilir; ikisi birden veya hiçbiri verilmezse `400`. Müşteriler başkalarının hesap kimliğini bilmediği için hesap numarasını kullanır; göndermeden önce `GET /api/v1/accounts/recipient?accountNumber=…` ile alıcının para birimi, durumu ve maskeli adı (`{"maskedHolderName":"Me**** De***", ...}`) gösterilebilir.

Tutar kuralları: `> 0`, en fazla 2 ondalık, en fazla `1.000.000.000`; açıklama en fazla 250 karakter; transferde kaynak ve hedef farklı olmalı.

Başarılı transfer yanıtı (`201`):

```json
{
  "id": "01a22c1d-363a-7533-b7c8-23d3cbd48258",
  "referenceNumber": "TX202611307S69AQT3GT",
  "type": "Transfer",
  "status": "Completed",
  "amount": 250.00,
  "currency": "TRY",
  "sourceAccountId": "01a22c1d-31cb-7e8d-b1c6-bd511ccf1b23",
  "destinationAccountId": "01a22c1d-3295-7e03-a24c-8d343cb68ee9",
  "description": null,
  "failureCode": null,
  "failureReason": null,
  "createdAt": "2026-11-30T11:00:41.6581083+00:00",
  "processedAt": "2026-11-30T11:00:41.6581083+00:00",
  "ledgerEntries": [
    { "id": 2, "accountId": "01a22c1d-31cb-…", "direction": "Debit",  "amount": 250.00, "balanceAfter": 750.50, "createdAt": "…" },
    { "id": 3, "accountId": "01a22c1d-3295-…", "direction": "Credit", "amount": 250.00, "balanceAfter": 250.00, "createdAt": "…" }
  ]
}
```

İş kuralı nedeniyle başarısız olan işlem kaydedilir ve `422` döner; işlem gövdede yer alır:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Transaction failed",
  "status": 422,
  "detail": "Account '01a22c1d-3295-…' does not have sufficient funds.",
  "instance": "POST /api/v1/transactions/withdrawals",
  "code": "INSUFFICIENT_FUNDS",
  "traceId": "00-0663e03dc79f9579aee41beec4551af4-62fa198b57a73f5f-00",
  "correlationId": "64efc095572c46ec8971ec46df11975e",
  "transaction": { "id": "01a22c1d-3690-…", "referenceNumber": "TX20261130CQQRTTHDJC", "status": "Failed", "failureCode": "INSUFFICIENT_FUNDS", "ledgerEntries": [] }
}
```

## İşlem geçmişi

`GET /api/v1/accounts/{accountId}/transactions`

| Parametre | Tip | Açıklama |
|---|---|---|
| `from`, `to` | ISO 8601 | `[from, to)` aralığı (`to` hariç). `+03:00` gibi ofsetler URL'de `%2B03:00` olarak kodlanmalı. |
| `type` | `Deposit` \| `Withdrawal` \| `Transfer` | İşlem türü |
| `status` | `Pending` \| `Completed` \| `Failed` | İşlem durumu |
| `minAmount`, `maxAmount` | sayı | Dahil sınırlar, `minAmount ≤ maxAmount` |
| `sortBy` | `CreatedAt` (varsayılan) \| `Amount` | Sıralama alanı; eşitlikte işlem kimliğiyle kararlı sıralama |
| `sortDirection` | `Desc` (varsayılan) \| `Asc` | Yön |
| `page`, `pageSize` | tam sayı | Varsayılan `1` / `20`, `pageSize` en fazla `100` |

```json
{
  "items": [
    {
      "id": "01a22c1d-363a-7533-b7c8-23d3cbd48258",
      "referenceNumber": "TX202611307S69AQT3GT",
      "type": "Transfer",
      "status": "Completed",
      "direction": "Debit",
      "amount": 250.00,
      "currency": "TRY",
      "counterpartyAccountId": "01a22c1d-3295-7e03-a24c-8d343cb68ee9",
      "description": null,
      "failureCode": null,
      "createdAt": "2026-11-30T11:00:41.658108+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1,
  "hasNextPage": false
}
```

`direction` ve `counterpartyAccountId` sorgulanan hesaba göredir: gelen transfer `Credit`, giden transfer `Debit`.

## Raporlar

Tüm raporlar `from` / `to` alır; verilmezse son 30 gün kullanılır, aralık en fazla 366 gündür. Zaman kovaları UTC'ye göredir.

| Endpoint | Ek parametreler | İçerik |
|---|---|---|
| `GET /api/v1/reports/cash-flow` | — | Para birimi bazında `totalInflow` (yatırmalar), `totalOutflow` (çekimler), `netFlow`, iç transfer hacmi ve adetler. Yalnızca başarılı işlemler. |
| `GET /api/v1/reports/periodic` | `period=Daily\|Weekly\|Monthly`, `accountId` | Kova + para birimi başına toplam/başarılı/başarısız adet ve tür bazında tutarlar. Haftalar pazartesi başlar. |
| `GET /api/v1/reports/statistics` | `accountId` | Toplam, başarılı, başarısız, bekleyen adet; başarı oranı (%); tür bazında kırılım; en sık 10 hata kodu. |
| `GET /api/v1/reports/accounts/{accountId}/statement` | `page`, `pageSize` (varsayılan 50) | Açılış bakiyesi, toplam alacak/borç, kapanış bakiyesi, kayıt sayısı ve sayfalı defter satırları (her satırda işlem sonrası bakiye). |

Örnek istatistik yanıtı:

```json
{
  "from": "2026-10-31T11:00:42.30+00:00",
  "to": "2026-11-30T11:00:42.30+00:00",
  "accountId": null,
  "totalCount": 3,
  "completedCount": 2,
  "failedCount": 1,
  "pendingCount": 0,
  "successRate": 66.67,
  "byType": [
    { "type": "Deposit", "total": 1, "completed": 1, "failed": 0 },
    { "type": "Withdrawal", "total": 1, "completed": 0, "failed": 1 },
    { "type": "Transfer", "total": 1, "completed": 1, "failed": 0 }
  ],
  "topFailureReasons": [ { "failureCode": "INSUFFICIENT_FUNDS", "count": 1 } ]
}
```

Örnek ekstre yanıtı (kısaltılmış):

```json
{
  "accountId": "01a22c1d-31cb-7e8d-b1c6-bd511ccf1b23",
  "accountNumber": "4083964603889816",
  "currency": "TRY",
  "openingBalance": 0.00,
  "totalCredits": 1000.50,
  "totalDebits": 250.00,
  "closingBalance": 750.50,
  "entryCount": 2,
  "lines": {
    "items": [
      { "entryId": 1, "referenceNumber": "TX202611300DEB16BSC5", "transactionType": "Deposit", "direction": "Credit", "amount": 1000.50, "balanceAfter": 1000.50 },
      { "entryId": 2, "referenceNumber": "TX202611307S69AQT3GT", "transactionType": "Transfer", "direction": "Debit", "amount": 250.00, "balanceAfter": 750.50 }
    ],
    "page": 1, "pageSize": 50, "totalCount": 2, "totalPages": 1, "hasNextPage": false
  }
}
```

## Hata modeli

Tüm hatalar `application/problem+json` (RFC 9457) formatındadır ve her zaman `code`, `traceId`, `correlationId` alanlarını içerir. Validasyon hatalarında alan bazlı `errors` sözlüğü bulunur:

```json
{
  "title": "Validation failed",
  "status": 400,
  "code": "VALIDATION_FAILED",
  "errors": {
    "email": ["'Email' is not a valid email address."],
    "nationalId": ["'National Id' is not a valid Turkish national identity number."]
  },
  "traceId": "00-…",
  "correlationId": "…"
}
```

| HTTP | `code` | Ne zaman |
|---|---|---|
| 400 | `VALIDATION_FAILED` | Gövde/sorgu doğrulaması, bozuk JSON, bilinmeyen enum |
| 400 | `INVALID_IF_MATCH` | `If-Match` bir sürüm değil |
| 401 | `UNAUTHORIZED` | Token yok, süresi dolmuş veya imza geçersiz |
| 401 | `INVALID_CLIENT` | Token endpoint'inde hatalı istemci bilgisi |
| 401 | `INVALID_CREDENTIALS` | Müşteri girişinde hatalı e-posta veya şifre |
| 401 | `SIGN_IN_LOCKED` | 5 hatalı denemeden sonra 15 dakikalık giriş kilidi |
| 409 | `DIGITAL_BANKING_ALREADY_ACTIVE` | Müşteri zaten etkinleştirilmiş |
| 422 | `DIGITAL_BANKING_ACTIVATION_REJECTED` | T.C. kimlik no ve e-posta bir müşteri kaydıyla eşleşmedi |
| 403 | `FORBIDDEN` | Rol yetkisi yok |
| 404 | `CUSTOMER_NOT_FOUND`, `ACCOUNT_NOT_FOUND`, `TRANSACTION_NOT_FOUND`, `NOT_FOUND` | Kaynak yok |
| 409 | `CUSTOMER_EMAIL_EXISTS`, `CUSTOMER_NATIONAL_ID_EXISTS`, `DUPLICATE_RESOURCE` | Tekillik ihlali |
| 409 | `CONCURRENCY_CONFLICT` | Eşzamanlı değişiklik veya kilit beklemesi yeniden denemelere rağmen aşıldı — istemci tekrar deneyebilir |
| 412 | `CUSTOMER_VERSION_MISMATCH` | `If-Match` güncel sürümle eşleşmiyor |
| 422 | `INSUFFICIENT_FUNDS`, `ACCOUNT_INACTIVE`, `CURRENCY_MISMATCH` | İş kuralı ihlali (işlem `Failed` olarak kaydedildi, gövdede `transaction` var) |
| 422 | `IDEMPOTENCY_KEY_REUSED` | Aynı anahtar farklı içerikle kullanıldı |
| 429 | `RATE_LIMITED` | Hız limiti aşıldı (`Retry-After`) |
| 500 | `INTERNAL_ERROR` | Beklenmeyen hata; iç ayrıntı döndürülmez, `traceId` ile loglardan izlenir |
