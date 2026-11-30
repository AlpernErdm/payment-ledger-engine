export type Role = 'admin' | 'operator' | 'auditor' | 'customer';

export interface Session {
  token: string;
  clientId: string;
  displayName: string;
  roles: Role[];
  customerId: string | null;
  expiresAt: number;
}

const storageKey = 'ledger.session';
const knownRoles: readonly Role[] = ['admin', 'operator', 'auditor', 'customer'];

interface TokenClaims {
  sub?: string;
  role?: string | string[];
  exp?: number;
  name?: string;
  customer_id?: string;
}

function decodeClaims(token: string): TokenClaims {
  const payload = token.split('.')[1] ?? '';
  const base64 = payload
    .replace(/-/g, '+')
    .replace(/_/g, '/')
    .padEnd(Math.ceil(payload.length / 4) * 4, '=');
  const bytes = Uint8Array.from(atob(base64), (character) => character.charCodeAt(0));
  return JSON.parse(new TextDecoder().decode(bytes)) as TokenClaims;
}

export function sessionFromToken(token: string): Session {
  const claims = decodeClaims(token);
  const rawRoles = Array.isArray(claims.role) ? claims.role : claims.role ? [claims.role] : [];
  const clientId = claims.sub ?? 'unknown';

  return {
    token,
    clientId,
    displayName: claims.name ?? clientId,
    roles: rawRoles.filter((role): role is Role => knownRoles.includes(role as Role)),
    customerId: claims.customer_id ?? null,
    expiresAt: (claims.exp ?? 0) * 1000,
  };
}

export function readSession(): Session | null {
  try {
    const raw = sessionStorage.getItem(storageKey);
    if (!raw) {
      return null;
    }

    const session = JSON.parse(raw) as Session;
    return session.expiresAt > Date.now() && session.displayName ? session : null;
  } catch {
    return null;
  }
}

export function persistSession(session: Session): void {
  try {
    sessionStorage.setItem(storageKey, JSON.stringify(session));
  } catch {
    return;
  }
}

export function forgetSession(): void {
  try {
    sessionStorage.removeItem(storageKey);
  } catch {
    return;
  }
}

const hasAny = (roles: readonly Role[], allowed: readonly Role[]) => roles.some((role) => allowed.includes(role));

export const permissions = {
  isCustomer: (roles: readonly Role[]) => roles.includes('customer'),
  canManageCustomers: (roles: readonly Role[]) => hasAny(roles, ['admin', 'operator']),
  canBrowseCustomers: (roles: readonly Role[]) => hasAny(roles, ['admin', 'operator', 'auditor']),
  canOpenAccounts: (roles: readonly Role[]) => hasAny(roles, ['admin', 'operator', 'customer']),
  canMoveMoney: (roles: readonly Role[]) => hasAny(roles, ['admin', 'operator', 'customer']),
  canViewStatement: (roles: readonly Role[]) => hasAny(roles, ['admin', 'auditor', 'customer']),
  canViewReports: (roles: readonly Role[]) => hasAny(roles, ['admin', 'auditor']),
};

export const roleLabels: Record<Role, string> = {
  admin: 'Yönetici',
  operator: 'Operasyon',
  auditor: 'Denetçi',
  customer: 'Bireysel müşteri',
};
