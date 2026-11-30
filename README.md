# Payment Ledger Engine

Müşterilerin hesaplarında bakiye tuttuğu, para yatırıp çektiği ve birbirine transfer yaptığı; yüksek hacimli ve eşzamanlı kullanıma dayanıklı bir **finansal işlem ve para transferi** backend'i.

- **.NET 10 (LTS)** · ASP.NET Core Web API · **PostgreSQL 17** · EF Core 10 (Npgsql)
- Clean Architecture (Domain / Application / Infrastructure / Api), CQRS-lite okuma/yazma ayrımı
- Çift kayıtlı defter mantığı (ledger entry + işlem sonrası bakiye), silinemez ve değiştirilemez işlem geçmişi
- Deterministik satır kilitleme, idempotency, optimistic concurrency (ETag / `xmin`)
- JWT + rol bazlı yetkilendirme, rate limiting, RFC 9457 ProblemDetails, yapısal loglama
- Personel (admin/operator/auditor) ve **bireysel müşteri** girişi; müşteriler yalnızca kendi kayıtlarına erişir
- **160 test** (95 unit + 65 integration, gerçek PostgreSQL ile) · **%93,7 satır kapsamı** · k6 yük testi
- **Web paneli**: React 19 + TypeScript + Tailwind CSS, açık/koyu tema, rol bazlı ekranlar, erişilebilir grafikler

![Genel bakış](docs/images/ui-dashboard.png)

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
| Kullanıcıların kendi hesaplarına para yüklemesi, çekmesi ve başka kullanıcılara transferi | Yeni kullanıcı online kayıt olur (`POST /api/v1/auth/customers/register`: müşteri + giriş + TRY hesabı tek işlemde) ya da mevcut müşteri dijital bankacılığı etkinleştirir (`POST /api/v1/auth/customers/activate`); e-posta + şifreyle giriş yapar; yalnızca kendi kayıtlarını görür, kendi hesaplarına para yükler/çeker, başka müşterilere **hesap numarasıyla** transfer yapar |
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
| http://localhost:3000 | **Web paneli** (demo hesaplarıyla tek tıkla giriş) |
| http://localhost:8080/scalar/v1 | Etkileşimli API dokümantasyonu |
| http://localhost:8080/openapi/v1.json | OpenAPI dokümanı |
| http://localhost:8080/health/ready | Hazırlık kontrolü (veritabanı dahil) |
| `localhost:5434` | PostgreSQL (`ledger` / `ledger`, veritabanı `payment_ledger`) |

API açılışta migration'ları otomatik uygular. Gizli değerler ortam değişkenleriyle değiştirilebilir:
`POSTGRES_PASSWORD`, `JWT_SIGNING_KEY`, `RATE_LIMIT_GLOBAL`, `RATE_LIMIT_TRANSACTIONS`.

### Demo hesapları

**Personel** — token için `POST /api/v1/auth/token` (client-credentials). Yalnızca Development ve Docker ortamlarında tanımlıdır; sırların yalnızca SHA-256 özetleri yapılandırmada tutulur.

| clientId | clientSecret | Rol | Yetkiler |
|---|---|---|---|
| `admin` | `admin-dev-secret` | admin | Her şey |
| `operator` | `operator-dev-secret` | operator | Müşteri/hesap yönetimi, para hareketleri, okuma (rapor yok) |
| `auditor` | `auditor-dev-secret` | auditor | Okuma ve raporlar (para hareketi yapamaz) |

**Bireysel müşteri** — token için `POST /api/v1/auth/customers/token` (e-posta + şifre). Demo verisi yüklendiğinde (aşağıda) hazır gelir:

| E-posta | Şifre | Rol | Yetkiler |
|---|---|---|---|
| `ayse.yilmaz@example.com` | `DemoMusteri1` | customer | Kendi müşteri kaydı, hesapları, işlemleri ve ekstresi; kendi hesabını açma; kendi hesaplarına yatırma/çekme; herhangi bir hesaba transfer |

Yeni kullanıcılar `/register` sayfasından (`POST /api/v1/auth/customers/register`) kendileri müşteri olabilir: müşteri kaydı, giriş bilgisi ve TRY vadesiz hesap tek veritabanı işleminde oluşturulur ve kullanıcı doğrudan oturum açar. Personelin daha önce açtığı müşteriler ise T.C. kimlik numarası ve kayıtlı e-postalarıyla `/activate` sayfasından kendi şifrelerini belirler.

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

### Demo verisi

Grafiklerin ve raporların dolu görünmesi için 12 müşteri, ~20 hesap ve son 90 güne yayılmış yaklaşık 900 işlem (yaklaşık %6'sı başarısız) yükler:

```bash
API_URL=http://localhost:8080 node scripts/seed-demo-data.mjs > seed.sql
docker compose exec -T postgres psql -U ledger -d payment_ledger -v ON_ERROR_STOP=1 < seed.sql
```

Müşteri ve hesaplar API üzerinden açılır. API her işleme o anın zamanını yazdığı için geçmiş hareketler SQL olarak eklenir; her hesabın bakiyesi kendi defter kayıtlarının toplamına birebir eşittir.

## Web paneli

`web/` altındaki tek sayfalık uygulama iki kitleye hizmet eder: **bireysel müşteriler** (internet şubesi) ve **banka personeli** (back-office). Docker'da nginx üzerinden servis edilir ve `/api` isteklerini API konteynerine yönlendirir; tarayıcı tek bir kaynakla konuştuğu için CORS gerekmez.

**Müşteri ekranları**

| Ekran | İçerik |
|---|---|
| Giriş / kayıt / aktivasyon | "Bireysel müşteri" sekmesinde e-posta + şifre; **Müşteri olun** ile online kayıt (TRY hesabı otomatik açılır, doğrudan giriş); mevcut müşteriler için T.C. kimlik no + e-postayla şifre belirleme; canlı şifre kuralı kontrolü |
| Hesaplarım | Para birimi bazında toplam varlık, hesap kartları, yeni hesap açma |
| Hesap | Bakiye, kendi hesabına yatırma/çekme, transfer, hareketler ve ekstre |
| Transfer | Alıcı **hesap numarasıyla** seçilir; 16 hane girilince alıcının maskeli adı (`Me**** De***`), para birimi ve durumu gösterilir, uygun olmayan hesap seçilemez |

<p>
  <img src="docs/images/ui-my-accounts.png" alt="Hesaplarım" width="49%" />
  <img src="docs/images/ui-customer-transfer.png" alt="Hesap numarasıyla transfer" width="49%" />
</p>

**Personel ekranları**

| Ekran | İçerik |
|---|---|
| Giriş | "Personel" sekmesinde rol seçerek tek tıkla demo girişi; token oturum deposunda tutulur, süresi dolunca otomatik çıkış |
| Genel bakış | Hızlı işlemler, son müşteriler; admin/denetçi için son 30 günün başarı oranı, günlük hacim grafiği ve nakit akışı |
| Müşteriler | Gecikmeli arama, sayfalı liste, Türkçe istemci doğrulamalı (T.C. kimlik no kontrol basamağı, E.164 telefon) oluşturma/düzenleme; düzenlemede ETag ile eşzamanlılık koruması |
| Hesap | Bakiye kartı, para yatırma/çekme/transfer diyalogları (her açılışta yeni `Idempotency-Key`, işlem sonrası bakiye önizlemesi, alıcı hesap seçici), filtreli ve sıralanabilir hareketler, ekstre, aktif/pasif yönetimi |
| İşlem detayı | Durum, tutar, hesaplar ve borç/alacak defter kayıtları; başarısız işlemde neden ve kayıt numarası |
| Raporlar | Tek satırlık filtre (dönem, gruplama, para birimi): istatistik kutucukları, türlere göre yığılmış hacim grafiği + tablo görünümü, nakit akışı, tür bazında başarı ve hata nedenleri |

Tasarım notları:

- Renkler anlamsal token'lar olarak tanımlıdır; koyu tema ayrı seçilmiş tonlarla çalışır, sistem temasını izler ve elle değiştirilebilir.
- Grafik paleti renk körlüğü simülasyonuyla doğrulanmıştır; seriler her zaman göstergeyle etiketlenir ve her grafiğin bir tablo görünümü vardır. Durum rozetleri renk yanında ikon ve metin taşır.
- Yeniden yüklemede önceki veri düşük opaklıkla tutulur (içerik sıçraması yok); tablolar küçük ekranlarda ikincil sütunları gizler.
- Yetkiler arayüzde de uygulanır: müşteri yalnızca kendi menüsünü görür, denetçi para hareketi butonlarını görmez, operasyon rolü raporlara erişemez (asıl kontrol yine API'dedir).

<p>
  <img src="docs/images/ui-account.png" alt="Hesap ekranı" width="49%" />
  <img src="docs/images/ui-transfer-dark.png" alt="Transfer diyaloğu, koyu tema" width="49%" />
</p>
<p>
  <img src="docs/images/ui-reports-dark.png" alt="Raporlar, koyu tema" width="49%" />
  <img src="docs/images/ui-transaction-drawer.png" alt="İşlem detayı" width="49%" />
</p>
<p>
  <img src="docs/images/ui-login.png" alt="Giriş ekranı" width="74%" />
  <img src="docs/images/ui-mobile.png" alt="Mobil görünüm" width="23%" />
</p>

Frontend geliştirme:

```bash
cd web
npm install
npm run dev          # http://localhost:5173, /api isteklerini localhost:8080'e yönlendirir
npm run build        # tip kontrolü + üretim derlemesi
npm run lint && npm run format:check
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
| `PaymentLedger.UnitTests` (95) | Domain kuralları ve durum makinesi, servisler (in-memory ledger sahtesi ile), validasyon kuralları, numara üreticileri |
| `PaymentLedger.IntegrationTests` (65) | Testcontainers PostgreSQL 17 + `WebApplicationFactory`: tüm HTTP hattı, migration'lar, raporlar, yetkilendirme, rate limiting, DB tetikleyicileri ve kısıtları, **eşzamanlılık** (paralel çekim, ters yönlü transferler, aynı idempotency anahtarı, eşzamanlı güncelleme) |

Satır kapsamı (migration'lar ve kaynak üretici kodu hariç): **%93,7** — Infrastructure %97,7 · Api %95,4 · Domain %94,4 · Application %86,4.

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
web/                             React + TypeScript web paneli (Vite, Tailwind CSS, TanStack Query, Recharts)
scripts/seed-demo-data.mjs       Demo verisi üretici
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
