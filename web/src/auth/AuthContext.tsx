import { useQueryClient } from '@tanstack/react-query';
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { configureApiClient } from '@/api/client';
import { authApi } from '@/api/endpoints';
import { forgetSession, permissions, persistSession, readSession, sessionFromToken, type Session } from './session';

interface AuthContextValue {
  session: Session | null;
  signIn: (clientId: string, clientSecret: string) => Promise<void>;
  signOut: () => void;
  can: {
    manageCustomers: boolean;
    moveMoney: boolean;
    viewReports: boolean;
  };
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

  const signIn = useCallback(async (clientId: string, clientSecret: string) => {
    const token = await authApi.issueToken(clientId, clientSecret);
    const next = sessionFromToken(token.accessToken);
    tokenStore.token = next.token;
    persistSession(next);
    setSession(next);
  }, []);

  const value = useMemo<AuthContextValue>(() => {
    const roles = session?.roles ?? [];
    return {
      session,
      signIn,
      signOut,
      can: {
        manageCustomers: permissions.canManageCustomers(roles),
        moveMoney: permissions.canMoveMoney(roles),
        viewReports: permissions.canViewReports(roles),
      },
    };
  }, [session, signIn, signOut]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider');
  }

  return context;
}
