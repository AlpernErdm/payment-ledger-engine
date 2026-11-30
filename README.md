# Payment Ledger Engine

Müşterilerin hesaplarında bakiye tuttuğu, para yatırıp çektiği ve birbirine transfer yaptığı; yüksek hacimli ve eşzamanlı kullanıma dayanıklı bir **finansal işlem ve para transferi** backend'i.

- **.NET 10 (LTS)** · ASP.NET Core Web API · **PostgreSQL 17** · EF Core 10 (Npgsql)
- Clean Architecture (Domain / Application / Infrastructure / Api), CQRS-lite okuma/yazma ayrımı
- Çift kayıtlı defter mantığı (ledger entry + işlem sonrası bakiye), silinemez ve değiştirilemez işlem geçmişi
- Deterministik satır kilitleme, idempotency, optimistic concurrency (ETag / `xmin`)
- JWT + rol bazlı yetkilendirme, rate limiting, RFC 9457 ProblemDetails, yapısal loglama
- **135 test** (77 unit + 58 integration, gerçek PostgreSQL ile) · **%93,4 satır kapsamı** · k6 yük testi

| Doküman | İçerik |
|---|---|
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Mimari, katmanlar, eşzamanlılık stratejisi, teknik tercihler ve gerekçeleri, performans ölçümleri |
| [docs/DATABASE.md](docs/DATABASE.md) | Veri modeli (ER), kısıtlar, indeksler, değiştirilemezlik tetikleyicileri, migration'lar, sorgu planları |
| [docs/API.md](docs/API.md) | Endpoint referansı, örnek istek/yanıtlar, hata kodları, başlıklar |
| [docs/openapi.json](docs/openapi.json) | OpenAPI 3 dokümanı (çalışan uygulamada `/openapi/v1.json`, arayüz `/scalar/v1`) |
| [database/schema.sql](database/schema.sql) | Tüm migration'lardan üretilmiş idempotent SQL betiği |

## Gereksinim karşılama tablosu

| Gereksinim | Karşılığı |
|---|---|
| Müşteri oluşturma, güncelleme, listeleme | `POST/PUT/GET /api/v1/customers` — arama, sayfalama, ETag ile eşzamanlı güncelleme koruması |
| Müşteriye ait birden fazla hesap | `POST /api/v1/customers/{id}/accounts` (TRY/USD/EUR/GBP), `GET .../accounts` |
| Hesap detayı ve bakiye | `GET /api/v1/accounts/{id}` |
| Aktif/pasif yönetimi | `PUT /api/v1/accounts/{id}/status` — pasif hesaba para giremez/çıkamaz |
| Para yükleme / çekme / transfer | `POST /api/v1/transactions/deposits`, `/withdrawals`, `/transfers` |
| Tutar ve bakiye kontrolleri | > 0, en fazla 2 ondalık, üst limit; yetersiz bakiye, para birimi uyuşmazlığı, pasif hesap |
| Benzersiz işlem numarası | `TX` + `yyyyMMdd` + 10 karakter Crockford base32 (ör. `TX20261130K7M2Q9XA4B`), unique indeks |
| İşlem durumları | `Pending → Completed / Failed`; başarısız işlemler hata kodu ve nedeniyle kalıcı olarak saklanır |
| Hesap bazlı geçmiş + filtreler | `GET /api/v1/accounts/{id}/transactions` — tarih aralığı, tür, durum, min/max tutar, sayfalama, sıralama |
| İşlem detayı | `GET /api/v1/transactions/{id}` ve `/by-reference/{referenceNumber}` (defter kayıtlarıyla birlikte) |
| Toplam giriş / çıkış | `GET /api/v1/reports/cash-flow` (para birimi bazında) |
| Günlük / haftalık / aylık rapor | `GET /api/v1/reports/periodic?period=Daily\|Weekly\|Monthly` |
| Hesap bazlı hareket raporu | `GET /api/v1/reports/accounts/{id}/statement` — açılış/kapanış bakiyesi, borç/alacak toplamları |
| Başarılı/başarısız istatistikleri | `GET /api/v1/reports/statistics` — tür bazında kırılım, başarı oranı, en sık hata nedenleri |
| Hassasiyet kaybı olmayan para tipi | C# `decimal`, PostgreSQL `numeric(19,4)`, JSON'da sabit 2 ondalık |
| Silinmeyen işlem geçmişi | Silme endpoint'i yok; DB tetikleyicileri `DELETE/TRUNCATE` ve kesinleşmiş işlemi değiştirmeyi engeller |
| Validasyon ve hata yönetimi | FluentValidation + `Result` deseni + global exception handler → tutarlı ProblemDetails |
| Unit & integration testleri | `tests/` — Testcontainers ile gerçek PostgreSQL, eşzamanlılık senaryoları dahil |
| Dockerfile & Compose | Çok aşamalı, root olmayan kullanıcıyla çalışan imaj; PostgreSQL + API compose yığını |

## Hızlı başlangıç (Docker)

Gereksinim: Docker Desktop / Docker Engine + Compose v2.

```bash
docker compose up -d --build
```

| Adres | Açıklama |
|---|---|
| http://localhost:8080/scalar/v1 | Etkileşimli API dokümantasyonu |
| http://localhost:8080/openapi/v1.json | OpenAPI dokümanı |
| http://localhost:8080/health/ready | Hazırlık kontrolü (veritabanı dahil) |
| `localhost:5434` | PostgreSQL (`ledger` / `ledger`, veritabanı `payment_ledger`) |

API açılışta migration'ları otomatik uygular. Gizli değerler ortam değişkenleriyle değiştirilebilir:
`POSTGRES_PASSWORD`, `JWT_SIGNING_KEY`, `RATE_LIMIT_GLOBAL`, `RATE_LIMIT_TRANSACTIONS`.

### Demo istemcileri

Token almak için `POST /api/v1/auth/token` (client-credentials). Yalnızca Development ve Docker ortamlarında tanımlıdır; sırların yalnızca SHA-256 özetleri yapılandırmada tutulur.

| clientId | clientSecret | Rol | Yetkiler |
|---|---|---|---|
| `admin` | `admin-dev-secret` | admin | Her şey |
| `operator` | `operator-dev-secret` | operator | Müşteri/hesap yönetimi, para hareketleri, okuma |
| `auditor` | `auditor-dev-secret` | auditor | Okuma ve raporlar (para hareketi yapamaz) |

### Uçtan uca örnek

```bash
BASE=http://localhost:8080/api/v1
TOKEN=$(curl -s -X POST $BASE/auth/token -H 'Content-Type: application/json' \
  -d '{"clientId":"operator","clientSecret":"operator-dev-secret"}' | jq -r .accessToken)
AUTH="Authorization: Bearer $TOKEN"

CUSTOMER=$(curl -s -X POST $BASE/customers -H "$AUTH" -H 'Content-Type: application/json' \
  -d '{"firstName":"Ayse","lastName":"Yilmaz","email":"ayse@example.com","phoneNumber":"+905321112233","nationalId":"10000000146"}' | jq -r .id)

A1=$(curl -s -X POST $BASE/customers/$CUSTOMER/accounts -H "$AUTH" -H 'Content-Type: application/json' -d '{"currency":"TRY"}' | jq -r .id)
A2=$(curl -s -X POST $BASE/customers/$CUSTOMER/accounts -H "$AUTH" -H 'Content-Type: application/json' -d '{"currency":"TRY"}' | jq -r .id)

curl -s -X POST $BASE/transactions/deposits -H "$AUTH" -H 'Content-Type: application/json' \
  -H 'Idempotency-Key: salary-2026-11' -d "{\"accountId\":\"$A1\",\"amount\":1000.50,\"description\":\"salary\"}"

curl -s -X POST $BASE/transactions/transfers -H "$AUTH" -H 'Content-Type: application/json' \
  -d "{\"sourceAccountId\":\"$A1\",\"destinationAccountId\":\"$A2\",\"amount\":250}"

curl -s "$BASE/accounts/$A1/transactions?type=Transfer&sortBy=Amount&sortDirection=Desc" -H "$AUTH"
```

## Yerel geliştirme

Gereksinim: .NET SDK 10.0.100+ ve Docker (veritabanı ve integration testleri için).

```bash
docker compose up -d postgres
dotnet run --project src/PaymentLedger.Api
```

`Development` ortamı `localhost:5434`'teki veritabanına bağlanır, migration'ları uygular ve `http://localhost:5010` üzerinde dinler.

Migration komutları (yerel araç manifesti ile):

```bash
dotnet tool restore
dotnet ef migrations add <Ad> --project src/PaymentLedger.Infrastructure --output-dir Persistence/Migrations
dotnet ef database update --project src/PaymentLedger.Infrastructure
dotnet ef migrations script --idempotent --project src/PaymentLedger.Infrastructure -o database/schema.sql
```

## Testler

```bash
dotnet test                                              # tümü (integration testleri Docker gerektirir)
dotnet test tests/PaymentLedger.UnitTests                # yalnızca unit
dotnet test --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

| Proje | Kapsam |
|---|---|
| `PaymentLedger.UnitTests` (77) | Domain kuralları ve durum makinesi, servisler (in-memory ledger sahtesi ile), validasyon kuralları, numara üreticileri |
| `PaymentLedger.IntegrationTests` (58) | Testcontainers PostgreSQL 17 + `WebApplicationFactory`: tüm HTTP hattı, migration'lar, raporlar, yetkilendirme, rate limiting, DB tetikleyicileri ve kısıtları, **eşzamanlılık** (paralel çekim, ters yönlü transferler, aynı idempotency anahtarı, eşzamanlı güncelleme) |

Satır kapsamı (migration'lar ve kaynak üretici kodu hariç): **%93,4** — Infrastructure %97,5 · Domain %96,0 · Api %93,6 · Application %85,5.

### Yük testi (k6)

```bash
RATE_LIMIT_GLOBAL=1000000 RATE_LIMIT_TRANSACTIONS=1000000 docker compose up -d
docker run --rm -i --network payment-ledger_default -e BASE_URL=http://api:8080 \
  -e ACCOUNTS=200 -e VUS=50 -e DURATION=20s grafana/k6:0.54.0 run - < tests/load/transfers.js
```

Betik fonlanmış bir hesap havuzu oluşturur, rastgele eşzamanlı transferler yapar ve sonunda **tüm hesapların toplam bakiyesinin değişmediğini** doğrular. Ölçüm sonuçları için bkz. [ARCHITECTURE.md › Performans](docs/ARCHITECTURE.md#performans-ve-ölçeklenebilirlik).

## Proje yapısı

```
src/
  PaymentLedger.Domain/          Varlıklar, iş kuralları, Result/Error (dış bağımlılık yok)
  PaymentLedger.Application/     Kullanım senaryoları, DTO'lar, validasyon, port arayüzleri
  PaymentLedger.Infrastructure/  EF Core + PostgreSQL, repository'ler, okuma sorguları, raporlar, migration'lar
  PaymentLedger.Api/             Controller'lar, kimlik doğrulama, hata yönetimi, middleware, OpenAPI
tests/
  PaymentLedger.UnitTests/
  PaymentLedger.IntegrationTests/
  load/transfers.js              k6 yük testi
database/schema.sql              İdempotent şema betiği
docs/                            Mimari, veritabanı ve API dokümantasyonu
```

## Yapılandırma

| Anahtar | Varsayılan | Açıklama |
|---|---|---|
| `ConnectionStrings:Ledger` | — | PostgreSQL bağlantı cümlesi |
| `Database:ApplyMigrationsOnStartup` | `false` (Dev/Docker: `true`) | Açılışta migration uygula |
| `Database:LockTimeoutSeconds` | `5` | Satır kilidi bekleme üst sınırı (`lock_timeout`) |
| `Database:MaxRetryCount` | `3` | Deadlock / serialization / lock-timeout hatalarında yeniden deneme |
| `Authentication:Jwt:SigningKey` | — | En az 32 karakter; boşsa uygulama açılmaz |
| `Authentication:Jwt:AccessTokenLifetimeMinutes` | `60` | Token ömrü |
| `Authentication:Clients` | `[]` | İstemciler (`ClientId`, `ClientSecretHash` = SHA-256 hex, `Roles`) |
| `RateLimiting:GlobalPermitLimit` | `600` | İstemci başına dakikalık genel limit |
| `RateLimiting:TransactionPermitLimit` | `120` | İstemci başına dakikalık para hareketi limiti |
| `RateLimiting:TokenPermitLimit` | `10` | IP başına dakikalık token isteği limiti |

Tüm seçenekler açılışta doğrulanır (`ValidateOnStart`); eksik veya hatalı yapılandırmada uygulama hiç başlamaz.
