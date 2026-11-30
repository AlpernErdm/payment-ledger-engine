import { randomBytes, randomInt } from 'node:crypto';

const apiUrl = process.env.API_URL ?? 'http://localhost:8080';
const clientId = process.env.CLIENT_ID ?? 'admin';
const clientSecret = process.env.CLIENT_SECRET ?? 'admin-dev-secret';
const historyDays = Number(process.env.DAYS ?? 90);
const demoEmail = process.env.DEMO_EMAIL ?? 'ayse.yilmaz@example.com';
const demoPassword = process.env.DEMO_PASSWORD ?? 'DemoMusteri1';

const people = [
  ['Ayşe', 'Yılmaz'],
  ['Mehmet', 'Demir'],
  ['Elif', 'Kaya'],
  ['Can', 'Öztürk'],
  ['Zeynep', 'Şahin'],
  ['Burak', 'Arslan'],
  ['Selin', 'Aydın'],
  ['Emre', 'Koç'],
  ['Deniz', 'Çelik'],
  ['Ceren', 'Yıldız'],
  ['Kerem', 'Aksoy'],
  ['Ece', 'Güneş'],
];

const descriptions = {
  Deposit: ['Maaş', 'Kira geliri', 'Serbest çalışma ödemesi', 'Nakit yatırma', 'Prim ödemesi'],
  Withdrawal: ['ATM çekimi', 'Fatura ödemesi', 'Market', 'Kredi kartı ödemesi', 'Akaryakıt'],
  Transfer: ['Kira', 'Borç ödemesi', 'Aile desteği', 'Ortak hesap', 'Hediye'],
};

const crockford = '0123456789ABCDEFGHJKMNPQRSTVWXYZ';

function log(message) {
  process.stderr.write(`${message}\n`);
}

function pick(items) {
  return items[randomInt(items.length)];
}

function asciiSlug(value) {
  return value
    .toLocaleLowerCase('tr-TR')
    .replace(/ı/g, 'i')
    .replace(/ğ/g, 'g')
    .replace(/ü/g, 'u')
    .replace(/ş/g, 's')
    .replace(/ö/g, 'o')
    .replace(/ç/g, 'c');
}

function nationalId() {
  const digits = [randomInt(1, 10)];
  for (let index = 1; index < 9; index++) {
    digits.push(randomInt(10));
  }
  const odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
  const even = digits[1] + digits[3] + digits[5] + digits[7];
  digits.push((((odd * 7 - even) % 10) + 10) % 10);
  digits.push(digits.reduce((sum, digit) => sum + digit, 0) % 10);
  return digits.join('');
}

function uuidV7(timestamp) {
  const bytes = randomBytes(16);
  const time = BigInt(timestamp);
  for (let index = 0; index < 6; index++) {
    bytes[index] = Number((time >> BigInt(8 * (5 - index))) & 0xffn);
  }
  bytes[6] = (bytes[6] & 0x0f) | 0x70;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  const hex = bytes.toString('hex');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}

function referenceNumber(date) {
  const day = date.toISOString().slice(0, 10).replace(/-/g, '');
  let suffix = '';
  for (let index = 0; index < 10; index++) {
    suffix += crockford[randomInt(crockford.length)];
  }
  return `TX${day}${suffix}`;
}

function money(min, max, factor = 1) {
  return Math.max(0.01, Math.round((min + Math.random() * (max - min)) * factor * 100) / 100);
}

function sql(value) {
  if (value === null || value === undefined) {
    return 'NULL';
  }
  if (typeof value === 'number') {
    return value.toFixed(2);
  }
  return `'${String(value).replace(/'/g, "''")}'`;
}

async function api(path, options = {}, token) {
  const response = await fetch(`${apiUrl}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
  });
  const body = await response.json().catch(() => ({}));
  if (!response.ok) {
    throw new Error(`${options.method ?? 'GET'} ${path} -> ${response.status} ${JSON.stringify(body)}`);
  }
  return body;
}

async function createAccounts(token) {
  const accounts = [];
  const suffix = randomInt(1000, 9999);

  const existingDemo = await api(`/api/v1/customers?search=${encodeURIComponent(demoEmail)}`, {}, token);
  const createDemo = existingDemo.totalCount === 0;

  for (const [index, [firstName, lastName]] of people.entries()) {
    const isDemo = index === 0 && createDemo;
    const email = isDemo ? demoEmail : `${asciiSlug(firstName)}.${asciiSlug(lastName)}.${suffix}@example.com`;
    const identityNumber = nationalId();
    const customer = await api(
      '/api/v1/customers',
      {
        method: 'POST',
        body: JSON.stringify({
          firstName,
          lastName,
          email,
          phoneNumber: `+90532${randomInt(1000000, 9999999)}`,
          nationalId: identityNumber,
        }),
      },
      token,
    );

    if (isDemo) {
      await api('/api/v1/auth/customers/activate', {
        method: 'POST',
        body: JSON.stringify({ nationalId: identityNumber, email, password: demoPassword }),
      });
      log(`Demo customer ready: ${email} / ${demoPassword}`);
    }

    const currencies = ['TRY', ...(Math.random() < 0.45 ? [pick(['USD', 'EUR'])] : []), ...(Math.random() < 0.25 ? ['TRY'] : [])];
    for (const currency of currencies) {
      const account = await api(
        `/api/v1/customers/${customer.id}/accounts`,
        { method: 'POST', body: JSON.stringify({ currency }) },
        token,
      );
      accounts.push({ ...account, balance: 0 });
    }
  }

  return accounts;
}

function insufficientFunds(accountId) {
  return ['INSUFFICIENT_FUNDS', `Account '${accountId}' does not have sufficient funds.`];
}

function currencyMismatch(account, transactionCurrency) {
  return [
    'CURRENCY_MISMATCH',
    `Account '${account.id}' holds ${account.currency} and cannot be used for a ${transactionCurrency} transaction.`,
  ];
}

function attemptedAmount(account, amount, factor) {
  return Math.random() < 0.06 ? Math.round((account.balance + money(100, 3_000, factor)) * 100) / 100 : amount;
}

function generateHistory(accounts) {
  const transactions = [];
  const entries = [];
  const now = Date.now();
  const start = now - historyDays * 86_400_000;

  const record = (type, at, amount, currency, source, destination, failure) => {
    const createdAt = new Date(at);
    const id = uuidV7(at);
    transactions.push({
      id,
      reference: referenceNumber(createdAt),
      type,
      status: failure ? 'Failed' : 'Completed',
      amount,
      currency,
      source: source?.id ?? null,
      destination: destination?.id ?? null,
      description: pick(descriptions[type]),
      failureCode: failure?.[0] ?? null,
      failureReason: failure?.[1] ?? null,
      createdAt: createdAt.toISOString(),
    });

    if (failure) {
      return;
    }

    if (source) {
      source.balance = Math.round((source.balance - amount) * 100) / 100;
      entries.push({
        transactionId: id,
        accountId: source.id,
        direction: 'Debit',
        amount,
        balanceAfter: source.balance,
        createdAt: createdAt.toISOString(),
      });
    }
    if (destination) {
      destination.balance = Math.round((destination.balance + amount) * 100) / 100;
      entries.push({
        transactionId: id,
        accountId: destination.id,
        direction: 'Credit',
        amount,
        balanceAfter: destination.balance,
        createdAt: createdAt.toISOString(),
      });
    }
  };

  const scale = { TRY: 1, USD: 0.04, EUR: 0.035 };

  for (const account of accounts) {
    const factor = scale[account.currency] ?? 1;
    record(
      'Deposit',
      start + randomInt(3_600_000, 20 * 3_600_000),
      money(15_000, 60_000, factor),
      account.currency,
      null,
      account,
    );
  }

  for (let day = 1; day <= historyDays; day++) {
    const dayStart = start + day * 86_400_000;
    const eventsToday = randomInt(6, 16) + (new Date(dayStart).getUTCDay() % 6 === 0 ? -3 : 0);

    for (let index = 0; index < eventsToday; index++) {
      const at = Math.min(dayStart + randomInt(7 * 3_600_000, 22 * 3_600_000), now - 60_000);
      const account = pick(accounts);
      const factor = scale[account.currency] ?? 1;
      const roll = Math.random();

      if (roll < 0.3) {
        record('Deposit', at, money(500, 18_000, factor), account.currency, null, account);
      } else if (roll < 0.62) {
        const amount = attemptedAmount(account, money(100, 6_500, factor), factor);
        record(
          'Withdrawal',
          at,
          amount,
          account.currency,
          account,
          null,
          amount > account.balance ? insufficientFunds(account.id) : null,
        );
      } else {
        const candidates = accounts.filter((candidate) => candidate.id !== account.id && candidate.currency === account.currency);
        const foreign = accounts.filter((candidate) => candidate.currency !== account.currency);
        if (foreign.length > 0 && Math.random() < 0.03) {
          const target = pick(foreign);
          record(
            'Transfer',
            at,
            money(150, 9_000, factor),
            account.currency,
            account,
            target,
            currencyMismatch(target, account.currency),
          );
          continue;
        }
        if (candidates.length === 0) {
          continue;
        }
        const destination = pick(candidates);
        const amount = attemptedAmount(account, money(150, 9_000, factor), factor);
        record(
          'Transfer',
          at,
          amount,
          account.currency,
          account,
          destination,
          amount > account.balance ? insufficientFunds(account.id) : null,
        );
      }
    }
  }

  transactions.sort((left, right) => left.createdAt.localeCompare(right.createdAt));
  entries.sort((left, right) => left.createdAt.localeCompare(right.createdAt));
  return { transactions, entries };
}

function toSql(accounts, { transactions, entries }) {
  const lines = ['BEGIN;'];

  for (const t of transactions) {
    lines.push(
      `INSERT INTO transactions (id, reference_number, type, status, amount, currency, source_account_id, destination_account_id, description, failure_code, failure_reason, created_at, processed_at) VALUES (${sql(t.id)}, ${sql(t.reference)}, ${sql(t.type)}, ${sql(t.status)}, ${sql(t.amount)}, ${sql(t.currency)}, ${sql(t.source)}, ${sql(t.destination)}, ${sql(t.description)}, ${sql(t.failureCode)}, ${sql(t.failureReason)}, ${sql(t.createdAt)}, ${sql(t.createdAt)});`,
    );
  }

  for (const e of entries) {
    lines.push(
      `INSERT INTO ledger_entries (transaction_id, account_id, direction, amount, balance_after, created_at) VALUES (${sql(e.transactionId)}, ${sql(e.accountId)}, ${sql(e.direction)}, ${sql(e.amount)}, ${sql(e.balanceAfter)}, ${sql(e.createdAt)});`,
    );
  }

  for (const account of accounts) {
    lines.push(`UPDATE accounts SET balance = ${sql(account.balance)}, updated_at = now() WHERE id = ${sql(account.id)};`);
  }

  lines.push('COMMIT;');
  return lines.join('\n');
}

const { accessToken } = await api('/api/v1/auth/token', {
  method: 'POST',
  body: JSON.stringify({ clientId, clientSecret }),
});

log(`Creating ${people.length} customers through ${apiUrl} ...`);
const accounts = await createAccounts(accessToken);
const history = generateHistory(accounts);
const failed = history.transactions.filter((transaction) => transaction.status === 'Failed').length;
log(
  `${accounts.length} accounts, ${history.transactions.length} transactions (${failed} failed), ${history.entries.length} ledger entries over ${historyDays} days.`,
);

process.stdout.write(`${toSql(accounts, history)}\n`);
