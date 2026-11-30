# Mimari ve Teknik Tercihler

Bu doküman sistemin nasıl kurgulandığını ve her önemli kararın **neden** alındığını anlatır. Değerlendirme kriterleriyle eşleştirmek için bölümler kod kalitesi, mimari, veritabanı, eşzamanlılık, performans, hata yönetimi/güvenlik ve test başlıklarını izler.

## 1. Genel bakış

```mermaid
flowchart LR
    Client([İstemci]) -->|HTTPS + JWT| Api
    subgraph Api[PaymentLedger.Api]
        MW[Middleware<br/>correlation id · security headers ·<br/>exception handler · auth · rate limit]
        C[Controllers]
        MW --> C
    end
    subgraph App[PaymentLedger.Application]
        S[Use case servisleri]
        V[FluentValidation]
        P[[Portlar<br/>IUnitOfWork · I*Repository · I*Queries]]
        S --> V
        S --> P
    end
    subgraph Dom[PaymentLedger.Domain]
        E[Customer · Account · Transaction · LedgerEntry<br/>Result / Error]
    end
    subgraph Infra[PaymentLedger.Infrastructure]
        EF[EF Core DbContext<br/>repository'ler · UnitOfWork]
        Q[Okuma sorguları<br/>LINQ projeksiyon + rapor SQL]
    end
    C --> S
    S --> E
    EF -.implements.-> P
    Q -.implements.-> P
    EF --> DB[(PostgreSQL 17)]
    Q --> DB
```

Bağımlılık yönü daima içe doğrudur: `Api → Application → Domain`, `Infrastructure → Application`. Domain hiçbir pakete bağımlı değildir; Application yalnızca FluentValidation ve `Microsoft.Extensions.*` soyutlamalarını kullanır. Composition root `Program.cs`'tir (`AddApplication()`, `AddInfrastructure()`, `AddApiServices()`).

## 2. Katmanlar ve sorumluluklar

| Katman | Sorumluluk | Örnek |
|---|---|---|
| **Domain** | İş kuralları ve değişmezler. Bakiye yalnızca `Transaction` üzerinden değişebilir (`Account.Debit/Credit` `internal`). | `Transaction.Transfer(...)` uygunluğu kontrol eder, ya iki defter kaydı üretip `Completed` olur ya da hiçbir bakiyeye dokunmadan `Failed` olur. |
| **Application** | Kullanım senaryoları, validasyon, transaction sınırı, idempotency. Altyapıyı arayüzlerle (port) kullanır. | `TransactionService`, `ReportService`, `MoneyMovement` alt tipleri |
| **Infrastructure** | Kalıcılık, kilitleme, SQL raporları, numara üreticiler. | `AccountRepository.LockForUpdateAsync`, `ReportQueries`, migration'lar |
| **Api** | HTTP sözleşmesi, kimlik doğrulama/yetkilendirme, hata çevirisi, gözlemlenebilirlik. | `ApiControllerBase.ToProblem`, `GlobalExceptionHandler`, rate limiter |

### Okuma / yazma ayrımı (CQRS-lite)

- **Yazma tarafı** aggregate'leri repository ile yükler, domain metodlarını çağırır, `IUnitOfWork` ile kaydeder.
- **Okuma tarafı** (`ICustomerQueries`, `ITransactionQueries`, `IReportQueries`) entity yüklemeden doğrudan DTO'ya projekte eder (`AsNoTracking` + `Select`), raporlarda ise toplama işini PostgreSQL'e bırakır. Böylece okuma sorguları change tracker maliyeti taşımaz ve yalnızca gereken kolonları çeker.
- Domain → DTO eşlemesi tek bir `Expression` olarak tanımlanır (`CustomerMappings.Projection` vb.); aynı ifade hem SQL projeksiyonunda hem de derlenmiş hâliyle bellekteki nesnelerde kullanılır. Eşleme tekrarı yoktur.

## 3. Bir transferin yaşam döngüsü

```mermaid
sequenceDiagram
    autonumber
    participant C as İstemci
    participant API as TransactionsController
    participant S as TransactionService
    participant U as UnitOfWork (execution strategy)
    participant DB as PostgreSQL
    C->>API: POST /transactions/transfers (Idempotency-Key)
    API->>S: TransferAsync(request, key)
    S->>S: FluentValidation + anahtar formatı
    S->>U: ExecuteInTransactionAsync
    U->>DB: BEGIN (READ COMMITTED)
    S->>DB: SELECT ... WHERE id = ANY(@ids) ORDER BY id FOR NO KEY UPDATE
    S->>DB: SELECT ... WHERE idempotency_key = @key
    alt anahtar daha önce kullanılmış
        S-->>API: aynı sonuç (replay) veya IDEMPOTENCY_KEY_REUSED
    else yeni istek
        S->>S: Transaction.Transfer(source, destination) → Completed | Failed
        S->>DB: INSERT transaction + ledger_entries, UPDATE accounts (tek batch)
        U->>DB: COMMIT
        S-->>API: TransactionOutcome
    end
    API-->>C: 201 Created | 200 (replay) | 422 (Failed, işlem gövdede)
```

Önemli noktalar:

1. **Tek veritabanı transaction'ı**: hesap güncellemeleri, işlem kaydı ve defter kayıtları ya birlikte yazılır ya da hiç yazılmaz.
2. **Önce kilit, sonra kontrol**: bakiye kontrolü kilit alındıktan sonra yapılır; "kontrol et, sonra yaz" yarış koşulu yoktur.
3. **İş kuralı ihlalleri kayıt altına alınır**: yetersiz bakiye, pasif hesap ve para birimi uyuşmazlığı `Failed` statüsüyle saklanır ve `422` döner (gövdede işlem numarası vardır). Bu kayıtlar başarısız işlem istatistiklerini besler. Var olmayan hesap ise kaydedilmez (`404`), çünkü referans bütünlüğü kurulamaz.
4. **Durum makinesi**: `Pending` başlangıç durumudur; `Completed` veya `Failed` son durumlardır ve domain tarafından tek yönlü geçiş olarak korunur. İşlem aynı DB transaction'ı içinde sonuçlandığı için `Pending` dışarıya hiç görünmez; model, ileride asenkron işleme (ör. outbox + kuyruk) geçilmesine hazırdır ve DB tetikleyicisi yalnızca `Pending` kaydın sonucunun değişmesine izin verir.

## 4. Eşzamanlılık ve veri tutarlılığı

| Risk | Önlem | Doğrulayan test |
|---|---|---|
| Aynı hesaptan paralel çekimlerle eksi bakiye (lost update) | `SELECT ... FOR NO KEY UPDATE` ile pesimistik satır kilidi; kontrol kilit altında | `ParallelWithdrawals_NeverOverdrawTheAccount` (100 TL, 40×5 TL → tam 20 başarılı, bakiye 0) |
| A→B ve B→A transferlerinde deadlock | Kilitler tek sorguda `ORDER BY id` ile **deterministik sırada** alınır | `OpposingTransfers_DoNotDeadlockAndConserveMoney` (60 ters yönlü transfer) |
| Ağ tekrarı / çift tıklama ile mükerrer işlem | `Idempotency-Key` + kısmi unique indeks; kilit sonrası kontrol + unique ihlalinde kazanan kaydın döndürülmesi | `ConcurrentRequestsWithSameIdempotencyKey_MoveMoneyExactlyOnce` (15 paralel istek → 1 işlem) |
| Aynı anahtarla farklı içerik | Gövde karşılaştırması → `422 IDEMPOTENCY_KEY_REUSED` (IETF idempotency-key taslağına uygun) | `IdempotencyKey_ReplaysOriginalResultAndRejectsDifferentPayload` |
| Müşteri kaydında kayıp güncelleme | `xmin` concurrency token + `ETag` / `If-Match` → `412` ya da `409` | `ConcurrentCustomerUpdatesWithSameVersion_OnlyOneWins` |
| Aynı e-postayla eşzamanlı müşteri oluşturma | Ön kontrol + unique indeks; ihlal `409 DUPLICATE_RESOURCE`'a çevrilir | `ConcurrentCustomerCreationWithSameEmail_OnlyOneSucceeds` |
| Uygulama hatası ya da elle SQL ile bozulma | `CHECK (balance >= 0)`, tür/hesap tutarlılığı kontrolü, değiştirilemez defter tetikleyicileri | `DatabaseIntegrityTests` |
| Kilitte süresiz bekleme | Sunucu tarafında `lock_timeout` (varsayılan 5 sn); deadlock, serialization ve lock-timeout hataları execution strategy ile geri çekilerek yeniden denenir, tükenirse `409 CONCURRENCY_CONFLICT` | — |

**Neden `SERIALIZABLE` değil?** Sıcak hesaplarda serializable izolasyon yoğun serialization failure ve yeniden deneme fırtınası üretir. Para hareketinde hangi satırların kilitleneceği önceden bilindiği için `READ COMMITTED` + açık satır kilidi hem doğru hem de daha öngörülebilir. **Neden `FOR NO KEY UPDATE`?** Anahtar kolonlar değişmediği için `FOR UPDATE`'ten daha zayıf kilit yeterlidir ve hesaplara FK ile bağlanan satır eklemeleriyle (`FOR KEY SHARE`) çakışmaz.

**Neden uygulama içi kilit (`SemaphoreSlim`, `lock`) yok?** Uygulama içi kilit yalnızca tek instance'ta çalışır. Tüm koordinasyon veritabanında olduğu için API yatayda sınırsız sayıda kopya ile çalıştırılabilir; idempotency kaydı da veritabanında tutulur.

Bakiyenin defterle tutarlılığı her yük testinde ve `ConcurrentLedgerActivity_KeepsBalanceEqualToSumOfEntries` testinde doğrulanır: her hesabın ekstreden hesaplanan kapanış bakiyesi gerçek bakiyesine eşittir ve toplam para korunur.

## 5. Para ve kimlik tasarımı

- **Tutar tipi**: C# `decimal` (ikili kayan nokta yok), PostgreSQL `numeric(19,4)`. İş kuralı en fazla 2 ondalık basamak; veritabanı 4 basamakla faiz/kur hesapları için pay bırakır. JSON çıktısında tüm tutarlar sabit 2 ondalıkla yazılır (`250.00`).
- **Para birimi**: her hesap tek para birimi tutar; transfer yalnızca aynı para birimindeki hesaplar arasında yapılır (kur dönüşümü kapsam dışı, `CURRENCY_MISMATCH`). Raporlar para birimi bazında gruplanır; farklı para birimleri asla toplanmaz.
- **Birincil anahtarlar**: `Guid.CreateVersion7` — zaman sıralı UUID'ler B-tree indekslerde rastgele UUID'lere göre çok daha az sayfa bölünmesi üretir ve dağıtık üretime uygundur. `ledger_entries` ise yüksek hacimli bir ek tablo olduğu için `bigint identity` kullanır.
- **İşlem numarası**: `TX` + UTC tarih + 10 karakter Crockford base32 (karıştırılan `I, L, O, U` yok), kriptografik rastgele; unique indeksle garanti altında.
- **Hesap numarası**: `40` önekli 16 hane, son hane Luhn kontrol basamağı (yazım hatalarını yakalar), unique indeks.

## 6. Çift kayıtlı defter ve değiştirilemez geçmiş

Her başarılı para hareketi `ledger_entries` tablosuna borç/alacak satırları ve **işlem sonrası bakiye** (`balance_after`) yazar. Transferde borç ve alacak toplamı eşittir. Bu tasarım:

- Hesap ekstresinde açılış bakiyesini tek bir indeks taramasıyla bulmayı sağlar (bkz. DATABASE.md).
- Bakiyeyi defterden yeniden üretilebilir kılar (mutabakat).
- Değiştirilemezlik veritabanı seviyesinde zorlanır: `ledger_entries` yalnızca ekleme kabul eder; kesinleşmiş `transactions` satırları değiştirilemez; iki tabloda da `DELETE` ve `TRUNCATE` reddedilir. Düzeltmeler (iade vb.) ters kayıtla yapılmalıdır.

## 7. Hata yönetimi

- **Beklenen hatalar** `Result<T>` + `Error(Code, Message, Type)` ile akar; istisna kontrol akışı için kullanılmaz. `ErrorType` HTTP koduna tek yerde (`ApiControllerBase`) çevrilir: `Validation→400`, `NotFound→404`, `Conflict→409`, `PreconditionFailed→412`, `BusinessRule→422`.
- **Validasyon** FluentValidation ile Application katmanında yapılır; alan bazlı hatalar camelCase anahtarlarla `ValidationProblemDetails` olarak döner. Her kural zinciri ilk hatada durur (aynı alan için çelişen mesaj yok).
- **Beklenmeyen hatalar** `GlobalExceptionHandler`'da yakalanır: veritabanı unique/concurrency istisnaları Infrastructure'da uygulama istisnalarına çevrilir ve `409` olur; diğer her şey iç detay sızdırmadan `500 INTERNAL_ERROR` döner ve loglanır.
- **Tüm hata yanıtları** RFC 9457 `application/problem+json` formatındadır ve `code`, `traceId`, `correlationId`, `instance` alanlarını taşır. 401/403/404/429 gibi framework kaynaklı yanıtlar da aynı formata sokulur.

## 8. Güvenlik

| Konu | Uygulama |
|---|---|
| Kimlik doğrulama | JWT Bearer (HS256), issuer/audience/ömür/imza doğrulaması, 30 sn saat kayması toleransı. **Personel** client-credentials ile token alır; sırlar SHA-256 özet olarak saklanır ve sabit zamanlı karşılaştırılır. **Bireysel müşteriler** T.C. kimlik no + kayıtlı e-postayla dijital bankacılığı etkinleştirip kendi şifrelerini belirler; şifreler ASP.NET Core Identity'nin PBKDF2 hash'iyle `customer_logins` tablosunda tutulur, 5 hatalı denemede giriş 15 dk kilitlenir, bilinmeyen e-postada da hash doğrulaması yapılarak zamanlama farkıyla e-posta keşfi önlenir. Üretimde harici bir IdP'ye (Keycloak, Entra ID) geçiş yapılandırma değişikliğidir. |
| Yetkilendirme | Varsayılan politika "kimliği doğrulanmış kullanıcı" (yeni endpoint'ler unutularak açık kalamaz). Roller: `admin`, `operator` (para hareketi yapabilir, rapor göremez), `auditor` (salt okuma + rapor), `customer`. Rol tabanlı politikaların üzerine Application katmanındaki `AccessGuard` **kaynak sahipliğini** uygular: müşteri yalnızca kendi müşteri kaydını, hesaplarını, işlemlerini ve ekstresini görür (başkasınınki `404`, varlığı sızdırılmaz), yalnızca kendi hesabından para çıkarır; işlem detayında karşı tarafın defter kaydı (bakiye) gizlenir. Kural servis katmanında olduğu için her giriş noktası (HTTP, ileride kuyruk tüketicisi) aynı korumayı alır. |
| Girdi doğrulama | Tüm istek gövdeleri ve sorgu parametreleri doğrulanır; enum'lar yalnızca isimle kabul edilir; T.C. kimlik no kontrol basamakları doğrulanır; LIKE desenleri kaçışlanır; tüm SQL parametreli. |
| Kişisel veri | T.C. kimlik no yanıtlarda maskelenir (`10*******46`), loglara kişisel veri yazılmaz. |
| Kötüye kullanım | İstemci bazlı sabit pencereli rate limiting (genel, para hareketi, token endpoint'i IP bazlı), `429` + `Retry-After`; istek gövdesi 64 KB ile sınırlı. |
| Başlıklar | `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Cache-Control: no-store`, HSTS (Development dışı). Korelasyon kimliği log enjeksiyonuna karşı doğrulanır. |
| Yapılandırma | İmza anahtarı ve bağlantı cümlesi koda gömülü değildir; eksikse uygulama açılmaz (`ValidateOnStart`). Konteyner root olmayan kullanıcıyla çalışır. |

## 9. Gözlemlenebilirlik

- Serilog ile yapısal loglama; konteynerde JSON (compact) format. Her log satırı `CorrelationId` taşır; istek logları `ClientId`, süre ve durum kodunu içerir.
- İş olayları kaynak üreticili `LoggerMessage` ile düşük maliyetle loglanır: işlem tamamlandı, başarısız oldu (hata koduyla), idempotent replay.
- `X-Correlation-Id` gelen istekten alınır ya da üretilir, yanıtta ve ProblemDetails'ta döner.
- `/health/live` (süreç ayakta) ve `/health/ready` (veritabanı erişilebilir) ayrımı orkestratörler için hazırdır.

## 10. Performans ve ölçeklenebilirlik

Uygulanan yaklaşımlar:

- **Kısa kilit süresi**: kilit altında yalnızca üç gidiş-dönüş vardır (kilitleyen `SELECT`, tek batch hâlinde `INSERT/UPDATE`, `COMMIT`). EF Core işlem, iki defter kaydı ve iki hesap güncellemesini tek komut grubunda gönderir.
- **Okumalar**: `AsNoTracking` + DTO projeksiyonu, sayfa boyutu üst sınırı (100), kararlı sıralama (`created_at, id`).
- **Raporlar**: tüm toplama `FILTER` ve `date_trunc` ile veritabanında yapılır; satırlar belleğe çekilmez. Rapor aralığı en fazla 366 gün. Ekstrede toplam satır sayısı ayrı bir `COUNT` sorgusu yerine özet sorgusundan alınır.
- **Bağlantılar**: `DbContext` pooling, Npgsql bağlantı havuzu; tüm I/O asenkron, her katmanda `CancellationToken`.
- **Durumsuz API**: oturum, bellek içi kilit veya önbellek yok; yatay ölçeklenebilir.

### Ölçüm sonuçları

Ortam: Docker Desktop (Windows, 8 vCPU / 8 GB VM), API ve PostgreSQL aynı makinede tek kopya, `synchronous_commit` açık (tam dayanıklılık), k6 compose ağı içinden, 50 sanal kullanıcı, 20 sn, her iterasyon bir transfer.

| Senaryo | Transfer/sn | Medyan | p95 | p99 | Hata | Toplam para korunumu |
|---|---|---|---|---|---|---|
| 200 hesap (düşük çekişme) | ~645 | 66 ms | 160 ms | 236 ms | %0 | ✔ |
| 20 hesap (sıcak hesaplar, yüksek çekişme) | ~270 | 47 ms | 842 ms | 2,85 sn | %0 | ✔ |

Yorum: düşük çekişmede gecikme düşük ve dağılım dardır. 20 satır üzerinde 50 eşzamanlı yazıcı olduğunda doğruluk korunur (hata yok, para korunur, deadlock yok) ancak aynı satırı bekleyen istekler kuyruğa girdiği için kuyruk gecikmesi (p95/p99) artar; bu, satır seviyesinde seri hâle getirmenin bilinçli bedelidir.

### Ölçek büyüdüğünde yol haritası

| İhtiyaç | Yaklaşım |
|---|---|
| Çok sıcak hesaplar (ör. üye işyeri, sistem hesabı) | Hesabı alt-bakiyelere bölme (sharded balance) veya alacakları kuyruklayıp toplu mahsuplaştırma; böylece tek satır kilidi darboğaz olmaz. |
| Yüksek yazma hacmi | `transactions` ve `ledger_entries` tablolarını `created_at` ile aylık bölümleme (declarative partitioning); eski bölümleri ucuz depolamaya taşıma. |
| Rapor yükü | Raporları okuma replikasına yönlendirme, günlük özetleri materialized view veya özet tabloda tutma. |
| Olay yayını | Transactional outbox ile `TransactionCompleted` olaylarını mesaj kuyruğuna güvenli biçimde aktarma. |
| Asenkron işleme | `Pending` durumu ve tetikleyici kuralı hazır; işleme kuyruğa alınıp 202 Accepted ile yanıtlanabilir. |

## 11. Kod kalitesi kararları

- `Directory.Build.props`: nullable açık, **uyarılar hata**, en güncel .NET analizörleri, derlemede kod stili zorlaması. `Directory.Packages.props` ile merkezi paket sürümü yönetimi.
- `.editorconfig` ile isimlendirme ve stil kuralları; dosya kapsamlı namespace'ler; birincil kurucular.
- SOLID: her servis tek bir kullanım alanına odaklı; controller'lar soyutlamalara bağımlı; yeni bir para hareketi türü (`MoneyMovement` alt tipi) mevcut kodu değiştirmeden eklenebilir; repository ve sorgu arayüzleri küçük ve amaca özel.
- Kod, yorum satırı yerine açıklayıcı isimlendirme ve küçük metotlarla kendini anlatır; tasarım gerekçeleri bu dokümanda toplanmıştır.
- Sihirli string yok: hata kodları, politika adları, başlık adları sabitlerde; CHECK kısıtlarındaki enum değerleri C# enum'larından üretilir.

## 12. Bilinçli kapsam dışı bırakılanlar

- Kur dönüşümlü (çapraz para birimli) transfer.
- Müşteri şifre sıfırlama ve iki adımlı doğrulama (OTP): aktivasyon akışı hazırdır; e-posta/SMS sağlayıcısı eklendiğinde tek kullanımlık kod adımı bu akışa eklenebilir.
- İşlem iptali / iade: geçmiş değiştirilemez olduğundan, ters kayıt üreten ayrı bir işlem türü olarak eklenmelidir.
