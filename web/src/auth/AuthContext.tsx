import { useQueryClient } from '@tanstack/react-query';
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { configureApiClient } from '@/api/client';
import { authApi } from '@/api/endpoints';
import type { AccessToken, CustomerRegistration } from '@/api/types';
import { forgetSession, permissions, persistSession, readSession, sessionFromToken, type Session } from './session';

interface Capabilities {
  isCustomer: boolean;
  manageCustomers: boolean;
  browseCustomers: boolean;
  openAccounts: boolean;
  moveMoney: boolean;
  viewStatement: boolean;
  viewReports: boolean;
}

interface AuthContextValue {
  session: Session | null;
  signIn: (clientId: string, clientSecret: string) => Promise<void>;
  signInCustomer: (email: string, password: string) => Promise<void>;
  registerCustomer: (input: CustomerRegistration) => Promise<void>;
  signOut: () => void;
  can: Capabilities;
}

const AuthContext = createContext<AuthContextValue | null>(null);

const tokenStore: { token: string | null; onUnauthorized: () => void } = {
  token: readSession()?.token ?? null,
  onUnauthorized: () => undefined,
};

configureApiClient({
  getToken: () => tokenStore.token,
  onUnauthorized: () => tokenStore.onUnauthorized(),
});

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [session, setSession] = useState<Session | null>(readSession);

  const signOut = useCallback(() => {
    tokenStore.token = null;
    forgetSession();
    queryClient.clear();
    setSession(null);
  }, [queryClient]);

  useEffect(() => {
    tokenStore.onUnauthorized = signOut;
  }, [signOut]);

  const start = useCallback((token: AccessToken) => {
    const next = sessionFromToken(token.accessToken);
    tokenStore.token = next.token;
    persistSession(next);
    setSession(next);
  }, []);

  const signIn = useCallback(
    async (clientId: string, clientSecret: string) => start(await authApi.issueToken(clientId, clientSecret)),
    [start],
  );

  const signInCustomer = useCallback(
    async (email: string, password: string) => start(await authApi.issueCustomerToken(email, password)),
    [start],
  );

  const registerCustomer = useCallback(
    async (input: CustomerRegistration) => start(await authApi.registerCustomer(input)),
    [start],
  );

  const value = useMemo<AuthContextValue>(() => {
    const roles = session?.roles ?? [];
    return {
      session,
      signIn,
      signInCustomer,
      registerCustomer,
      signOut,
      can: {
        isCustomer: permissions.isCustomer(roles),
        manageCustomers: permissions.canManageCustomers(roles),
        browseCustomers: permissions.canBrowseCustomers(roles),
        openAccounts: permissions.canOpenAccounts(roles),
        moveMoney: permissions.canMoveMoney(roles),
        viewStatement: permissions.canViewStatement(roles),
        viewReports: permissions.canViewReports(roles),
      },
    };
  }, [session, signIn, signInCustomer, registerCustomer, signOut]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider');
  }

  return context;
}
