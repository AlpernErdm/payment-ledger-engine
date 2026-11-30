import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { useAuth } from '@/auth/AuthContext';

export function RequireAuth({ children }: { children: ReactNode }) {
  const { session } = useAuth();
  const location = useLocation();

  if (!session) {
    return <Navigate to="/login" replace state={{ from: `${location.pathname}${location.search}` }} />;
  }

  return children;
}

export function RequireReports({ children }: { children: ReactNode }) {
  const { can } = useAuth();
  return can.viewReports ? children : <Navigate to="/" replace />;
}

export function RequireCustomerDirectory({ children }: { children: ReactNode }) {
  const { can } = useAuth();
  return can.browseCustomers ? children : <Navigate to="/" replace />;
}
