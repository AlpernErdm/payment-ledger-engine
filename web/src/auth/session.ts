export type Role = 'admin' | 'operator' | 'auditor';

export interface Session {
  token: string;
  clientId: string;
  roles: Role[];
  expiresAt: number;
}

const storageKey = 'ledger.session';
const knownRoles: readonly Role[] = ['admin', 'operator', 'auditor'];

interface TokenClaims {
  sub?: string;
  role?: string | string[];
  exp?: number;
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

  return {
    token,
    clientId: claims.sub ?? 'unknown',
    roles: rawRoles.filter((role): role is Role => knownRoles.includes(role as Role)),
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
    return session.expiresAt > Date.now() ? session : null;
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

export const permissions = {
  canManageCustomers: (roles: readonly Role[]) => roles.includes('admin') || roles.includes('operator'),
  canMoveMoney: (roles: readonly Role[]) => roles.includes('admin') || roles.includes('operator'),
  canViewReports: (roles: readonly Role[]) => roles.includes('admin') || roles.includes('auditor'),
};

export const roleLabels: Record<Role, string> = {
  admin: 'Yönetici',
  operator: 'Operasyon',
  auditor: 'Denetçi',
};
