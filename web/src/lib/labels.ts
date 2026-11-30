import type { AccountStatus, Currency, ReportPeriod, TransactionStatus, TransactionType } from '@/api/types';

export const transactionTypeLabels: Record<TransactionType, string> = {
  Deposit: 'Para yatırma',
  Withdrawal: 'Para çekme',
  Transfer: 'Transfer',
};

export const transactionStatusLabels: Record<TransactionStatus, string> = {
  Completed: 'Başarılı',
  Failed: 'Başarısız',
  Pending: 'Beklemede',
};

export const accountStatusLabels: Record<AccountStatus, string> = {
  Active: 'Aktif',
  Inactive: 'Pasif',
};

export const currencyNames: Record<Currency, string> = {
  TRY: 'Türk lirası',
  USD: 'ABD doları',
  EUR: 'Euro',
  GBP: 'İngiliz sterlini',
};

export const currencySymbols: Record<Currency, string> = { TRY: '₺', USD: '$', EUR: '€', GBP: '£' };

export const periodLabels: Record<ReportPeriod, string> = {
  Daily: 'Günlük',
  Weekly: 'Haftalık',
  Monthly: 'Aylık',
};

const errorMessages: Record<string, string> = {
  INSUFFICIENT_FUNDS: 'Hesapta yeterli bakiye yok.',
  ACCOUNT_INACTIVE: 'Hesap pasif durumda; para girişi ve çıkışı yapılamaz.',
  CURRENCY_MISMATCH: 'Hesapların para birimleri uyuşmuyor.',
  IDEMPOTENCY_KEY_REUSED: 'Bu istek anahtarı farklı bir işlem için kullanılmış.',
  ACCOUNT_NOT_FOUND: 'Hesap bulunamadı.',
  CUSTOMER_NOT_FOUND: 'Müşteri bulunamadı.',
  TRANSACTION_NOT_FOUND: 'İşlem bulunamadı.',
  CUSTOMER_EMAIL_EXISTS: 'Bu e-posta adresiyle kayıtlı bir müşteri zaten var.',
  CUSTOMER_NATIONAL_ID_EXISTS: 'Bu T.C. kimlik numarasıyla kayıtlı bir müşteri zaten var.',
  DUPLICATE_RESOURCE: 'Aynı bilgilerle kayıtlı bir kayıt zaten var.',
  CUSTOMER_VERSION_MISMATCH: 'Müşteri bu sırada başka biri tarafından güncellendi. Güncel bilgilerle tekrar deneyin.',
  CONCURRENCY_CONFLICT: 'Kayıt eşzamanlı olarak değişti, lütfen tekrar deneyin.',
  VALIDATION_FAILED: 'Girilen bilgileri kontrol edin.',
  INVALID_CLIENT: 'İstemci kimliği veya parolası hatalı.',
  INVALID_CREDENTIALS: 'E-posta adresi veya şifre hatalı.',
  SIGN_IN_LOCKED: 'Çok sayıda hatalı deneme yapıldı. Girişiniz 15 dakika süreyle kilitlendi.',
  DIGITAL_BANKING_ACTIVATION_REJECTED: 'Kimlik numarası ve e-posta bankada kayıtlı bir müşteriyle eşleşmedi.',
  DIGITAL_BANKING_ALREADY_ACTIVE: 'Dijital bankacılığınız zaten etkin. Şifrenizle giriş yapabilirsiniz.',
  RATE_LIMITED: 'Çok fazla istek gönderildi. Biraz bekleyip tekrar deneyin.',
  FORBIDDEN: 'Bu işlem için yetkiniz yok.',
  UNAUTHORIZED: 'Oturumunuzun süresi doldu, lütfen tekrar giriş yapın.',
  NETWORK_ERROR: 'Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.',
  INTERNAL_ERROR: 'Beklenmeyen bir hata oluştu.',
};

export function errorMessageFor(code: string | null | undefined, fallback?: string): string {
  return (code ? errorMessages[code] : undefined) ?? fallback ?? 'İşlem tamamlanamadı.';
}
