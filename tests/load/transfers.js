import http from 'k6/http';
import { check } from 'k6';

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';
const ACCOUNT_COUNT = Number(__ENV.ACCOUNTS || 20);
const INITIAL_BALANCE = 1000000;

export const options = {
  scenarios: {
    transfers: {
      executor: 'constant-vus',
      vus: Number(__ENV.VUS || 50),
      duration: __ENV.DURATION || '30s',
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{name:transfer}': [`p(95)<${__ENV.P95_MS || 300}`],
    checks: ['rate>0.99'],
  },
};

function nationalId() {
  const digits = [1 + Math.floor(Math.random() * 9)];
  for (let index = 1; index < 9; index++) {
    digits.push(Math.floor(Math.random() * 10));
  }
  const odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
  const even = digits[1] + digits[3] + digits[5] + digits[7];
  digits.push((((odd * 7) - even) % 10 + 10) % 10);
  digits.push(digits.reduce((sum, digit) => sum + digit, 0) % 10);
  return digits.join('');
}

function post(url, body, headers, name) {
  return http.post(`${BASE_URL}${url}`, JSON.stringify(body), { headers, tags: { name } });
}

export function setup() {
  const jsonHeaders = { 'Content-Type': 'application/json' };
  const token = post('/api/v1/auth/token', { clientId: 'admin', clientSecret: 'admin-dev-secret' }, jsonHeaders, 'token')
    .json('accessToken');
  const headers = { ...jsonHeaders, Authorization: `Bearer ${token}` };

  const accounts = [];
  for (let index = 0; index < ACCOUNT_COUNT; index++) {
    const customer = post('/api/v1/customers', {
      firstName: 'Load',
      lastName: 'Tester',
      email: `load.${Date.now()}.${index}.${Math.floor(Math.random() * 1e9)}@example.com`,
      phoneNumber: '+905321112233',
      nationalId: nationalId(),
    }, headers, 'setup').json();
    const account = post(`/api/v1/customers/${customer.id}/accounts`, { currency: 'TRY' }, headers, 'setup').json();
    post('/api/v1/transactions/deposits', { accountId: account.id, amount: INITIAL_BALANCE }, headers, 'setup');
    accounts.push(account.id);
  }

  return { headers, accounts };
}

export default function (data) {
  const source = Math.floor(Math.random() * data.accounts.length);
  const offset = 1 + Math.floor(Math.random() * (data.accounts.length - 1));
  const destination = (source + offset) % data.accounts.length;

  const response = post('/api/v1/transactions/transfers', {
    sourceAccountId: data.accounts[source],
    destinationAccountId: data.accounts[destination],
    amount: 1.25,
  }, data.headers, 'transfer');

  check(response, { 'transfer completed': (result) => result.status === 201 });
}

export function teardown(data) {
  let total = 0;
  for (const accountId of data.accounts) {
    total += http.get(`${BASE_URL}/api/v1/accounts/${accountId}`, { headers: data.headers }).json('balance');
  }

  const expected = data.accounts.length * INITIAL_BALANCE;
  check(total, { 'money is conserved across all accounts': (sum) => Math.abs(sum - expected) < 0.001 });
  console.log(`total balance ${total.toFixed(2)} / expected ${expected.toFixed(2)}`);
}
