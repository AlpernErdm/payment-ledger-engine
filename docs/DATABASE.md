# Veritabanı Tasarımı

PostgreSQL 17. Şema EF Core migration'larıyla yönetilir; tüm migration'ların idempotent SQL çıktısı [`database/schema.sql`](../database/schema.sql) dosyasındadır. İsimlendirme `snake_case`, kısıt/indeks adları öneklidir (`pk_`, `fk_`, `ix_`, `ck_`).

## ER diyagramı

```mermaid
erDiagram
    customers ||--o{ accounts : "sahibi"
    customers ||--o| customer_logins : "dijital bankacılık"
    accounts ||--o{ transactions : "kaynak (source_account_id)"
    accounts ||--o{ transactions : "hedef (destination_account_id)"
    transactions ||--o{ ledger_entries : "üretir"
    accounts ||--o{ ledger_entries : "hareket"

    customers {
        uuid id PK
        varchar first_name
        varchar last_name
        varchar email UK "küçük harf"
        varchar phone_number
        char national_id UK "11 hane"
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token"
    }
    customer_logins {
        uuid customer_id PK "FK customers"
        varchar password_hash "PBKDF2"
        int failed_attempts
        timestamptz locked_until
        timestamptz created_at
        timestamptz last_signed_in_at
        xid xmin "concurrency token"
    }
    accounts {
        uuid id PK
        uuid customer_id FK
        varchar account_number UK "16 hane, Luhn"
        varchar currency "TRY USD EUR GBP"
        numeric balance "19,4 ve >= 0"
        varchar status "Active Inactive"
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token"
    }
    transactions {
        uuid id PK "UUIDv7"
        varchar reference_number UK
        varchar type "Deposit Withdrawal Transfer"
        varchar status "Pending Completed Failed"
        numeric amount "19,4 ve > 0"
        varchar currency
        uuid source_account_id FK "nullable"
        uuid destination_account_id FK "nullable"
        varchar description
        varchar failure_code
        varchar failure_reason
        varchar idempotency_key UK "kısmi"
        timestamptz created_at
        timestamptz processed_at
    }
    ledger_entries {
        bigint id PK "identity"
        uuid transaction_id FK
        uuid account_id FK
        varchar direction "Debit Credit"
        numeric amount "19,4 ve > 0"
        numeric balance_after "19,4 ve >= 0"
        timestamptz created_at
    }
```

## Tablolar

| Tablo | Amaç | Yazma deseni |
|---|---|---|
| `customers` | Müşteri profili | Ekle / güncelle (optimistic concurrency) |
| `customer_logins` | Müşterinin dijital bankacılık şifre hash'i, hatalı deneme sayacı ve kilit süresi (müşteri başına en fazla bir satır) | Aktivasyonda eklenir; girişlerde sayaç güncellenir |
| `accounts` | Hesap, para birimi, **anlık bakiye** | Bakiye yalnızca kilit altında güncellenir |
| `transactions` | Her para hareketi talebi ve sonucu (başarısızlar dahil) | Yalnızca ekleme (sonuçlanmış kayıt değişmez) |
| `ledger_entries` | Başarılı hareketlerin borç/alacak satırları ve işlem sonrası bakiye | Yalnızca ekleme |

Anlık bakiye `accounts.balance` üzerinde tutulur (okuma O(1)); defter (`ledger_entries`) ise denetim izi ve mutabakat kaynağıdır. İkisinin tutarlılığı aynı veritabanı transaction'ı ile garanti edilir ve testlerde doğrulanır.

## Veri tipleri

| Veri | Tip | Gerekçe |
|---|---|---|
| Tutar, bakiye | `numeric(19,4)` | Tam ondalık, yuvarlama hatası yok; 15 tam basamak. İş kuralı 2 ondalık, 4 basamak ileride faiz/kur için pay. |
| Para birimi, durum, tür | `varchar` + `CHECK` | Okunabilir SQL ve raporlar; izin verilen değerler C# enum'larından üretilen CHECK kısıtlarıyla korunur. Native PG enum'larına göre migration'ı daha esnek. |
| Zaman | `timestamptz` | Tüm zamanlar UTC saklanır, istemci saat dilimiyle sorgulayabilir. |
| Kimlikler | `uuid` (v7) / `bigint identity` | Zaman sıralı UUID indeks yerelliği sağlar; yüksek hacimli defter tablosunda 8 baytlık anahtar. |
| Satır sürümü | `xmin` sistem kolonu | Ek kolon gerektirmeyen optimistic concurrency token. |

## Kısıtlar (veri bütünlüğünün son savunma hattı)

| Kısıt | Kural |
|---|---|
| `ck_accounts_balance_non_negative` | `balance >= 0` — uygulama hatası olsa bile eksi bakiye yazılamaz |
| `ck_transactions_amount_positive`, `ck_ledger_entries_amount_positive` | `amount > 0` |
| `ck_ledger_entries_balance_after_non_negative` | `balance_after >= 0` |
| `ck_transactions_accounts_match_type` | Yatırma: yalnızca hedef; çekme: yalnızca kaynak; transfer: ikisi de dolu ve farklı |
| `ck_transactions_failure_code_only_when_failed` | `(status = 'Failed') = (failure_code IS NOT NULL)` |
| `ck_*_currency`, `ck_*_status`, `ck_transactions_type`, `ck_ledger_entries_direction` | İzin verilen değer listeleri |
| `ck_customers_email_lowercase` | E-posta küçük harfle saklanır → unique indeks büyük/küçük harf duyarsız çalışır |
| `ck_customers_national_id_format` | `^[1-9][0-9]{10}$` |
| Tüm FK'lar | `ON DELETE RESTRICT` — geçmişi olan hesap/müşteri silinemez |

## Değiştirilemezlik tetikleyicileri

`AddLedgerImmutabilityGuards` migration'ı:

| Tetikleyici | Etki |
|---|---|
| `trg_ledger_entries_append_only` | `ledger_entries` üzerinde her `UPDATE` / `DELETE` reddedilir |
| `trg_ledger_entries_no_truncate` | `TRUNCATE ledger_entries` reddedilir |
| `trg_transactions_guard_history` | `DELETE` reddedilir; `Pending` olmayan kayıt değiştirilemez; `Pending` kayıtta bile tutar, tür, hesaplar, referans ve oluşturulma zamanı değiştirilemez |
| `trg_transactions_no_truncate` | `TRUNCATE transactions` reddedilir |

Hatalar `integrity_constraint_violation` (SQLSTATE `23000`) ile döner ve `DatabaseIntegrityTests` ile doğrulanır.

## İndeksler

| İndeks | Tanım | Hizmet ettiği sorgu |
|---|---|---|
| `ix_customers_email` | unique `(email)` | E-posta tekilliği |
| `ix_customers_national_id` | unique `(national_id)` | T.C. kimlik no tekilliği |
| `ix_customers_created_at` | `(created_at)` | Müşteri listesinin varsayılan sıralaması |
| `ix_customers_full_name_trgm` | GIN `((first_name \|\| ' ' \|\| last_name) gin_trgm_ops)` | İsimde `ILIKE '%...%'` araması |
| `ix_customers_email_trgm` | GIN `(email gin_trgm_ops)` | E-postada parçalı arama |
| `ix_accounts_account_number` | unique `(account_number)` | Hesap numarası tekilliği |
| `ix_accounts_customer_id` | `(customer_id)` | Müşterinin hesapları, FK |
| `ix_transactions_reference_number` | unique `(reference_number)` | İşlem numarasıyla sorgu, tekillik |
| `ix_transactions_idempotency_key` | unique `(idempotency_key) WHERE idempotency_key IS NOT NULL` | Idempotency; anahtarsız istekler indeks yer kaplamaz |
| `ix_transactions_source_account_id_created_at` | `(source_account_id, created_at DESC) WHERE source_account_id IS NOT NULL` | Hesap geçmişi (giden), FK |
| `ix_transactions_destination_account_id_created_at` | `(destination_account_id, created_at DESC) WHERE destination_account_id IS NOT NULL` | Hesap geçmişi (gelen), FK |
| `ix_transactions_created_at` | `(created_at) INCLUDE (type, status, currency, amount)` | Zaman aralıklı raporlar — kapsayan (index-only) tarama |
| `ix_ledger_entries_account_id_created_at_id` | `(account_id, created_at, id) INCLUDE (direction, amount, balance_after)` | Ekstre satırları, toplamlar ve açılış bakiyesi |
| `ix_ledger_entries_transaction_id` | `(transaction_id)` | İşlem detayındaki defter kayıtları, FK |

Kısmi indeksler `NULL` değerli satırları (ör. yatırmada kaynak hesap) dışarıda bırakarak boyutu küçültür. Her FK kolonunun bir indeksi vardır (PostgreSQL bunu otomatik yapmaz); böylece FK kontrolleri ve join'ler tablo taraması gerektirmez. Yazma maliyeti bilinçli tutulmuştur: `transactions` üzerinde PK dahil 6 indeks vardır ve her biri belirli bir sorguya hizmet eder.

## Sorgu planları

Yük testi sonrası (~30 bin işlem, ~59 bin defter kaydı) `EXPLAIN ANALYZE` çıktıları:

**Ekstre açılış bakiyesi** — tek satırlık index-only tarama:

```
Limit (actual time=0.351..0.352 rows=1 loops=1)
  ->  Index Only Scan Backward using ix_ledger_entries_account_id_created_at_id on ledger_entries
        Index Cond: ((account_id = '…'::uuid) AND (created_at < now()))
        Heap Fetches: 1
```

**Müşteri araması** — iki trigram indeksinin birleşimi:

```
Bitmap Heap Scan on customers
  ->  BitmapOr
        ->  Bitmap Index Scan on ix_customers_full_name_trgm
        ->  Bitmap Index Scan on ix_customers_email_trgm
```

**Hesap geçmişi (yoğun hesap, ilk sayfa)** — planlayıcı en yeni kayıtlardan geriye doğru indeks taraması yapıp 20 satır bulunca duruyor (0,36 ms):

```
Limit (actual time=0.358..0.360 rows=20 loops=1)
  ->  Incremental Sort  (Presorted Key: created_at)
        ->  Index Scan Backward using ix_transactions_created_at on transactions
              Filter: ((source_account_id = '…') OR (destination_account_id = '…'))
```

Az hareketli hesaplarda aynı sorgu iki kısmi indeks üzerinde `BitmapOr` ile çalışır; planlayıcı seçiciliğe göre karar verir.

## Migration'lar

| Migration | İçerik |
|---|---|
| `InitialCreate` | Tablolar, PK/FK, CHECK kısıtları, indeksler |
| `AddCustomerSearchIndexes` | `pg_trgm` eklentisi ve trigram GIN indeksleri |
| `AddLedgerImmutabilityGuards` | Defter ve işlem geçmişini koruyan tetikleyiciler |
| `AddCustomerLogins` | Müşteri girişi için `customer_logins` tablosu (PK = FK `customer_id`, `RESTRICT`) |

Uygulama yolları:

- `Database:ApplyMigrationsOnStartup=true` ile açılışta (Development / Docker). EF Core'un migration kilidi sayesinde birden çok kopya aynı anda açılsa da migration bir kez uygulanır.
- Üretim için önerilen yol: CI/CD'de `database/schema.sql` (idempotent) veya `dotnet ef database update`; uygulama kopyaları migration yetkisi olmayan kullanıcıyla çalışır.
- Geri alma: her migration'ın `Down` metodu tetikleyicileri, indeksleri ve tabloları ters sırada kaldırır.
