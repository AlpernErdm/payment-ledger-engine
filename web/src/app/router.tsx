import { createBrowserRouter } from 'react-router';
import { useAuth } from '@/auth/AuthContext';
import { AppShell } from '@/components/layout/AppShell';
import { AccountPage } from '@/pages/accounts/AccountPage';
import { ActivatePage } from '@/pages/ActivatePage';
import { CustomerDetailPage } from '@/pages/customers/CustomerDetailPage';
import { CustomersPage } from '@/pages/customers/CustomersPage';
import { DashboardPage } from '@/pages/DashboardPage';
import { LoginPage } from '@/pages/LoginPage';
import { MyAccountsPage } from '@/pages/MyAccountsPage';
import { NotFoundPage } from '@/pages/NotFoundPage';
import { RegisterPage } from '@/pages/RegisterPage';
import { ReportsPage } from '@/pages/ReportsPage';
import { TransactionLookupPage } from '@/pages/TransactionLookupPage';
import { RequireAuth, RequireCustomerDirectory, RequireReports } from './RequireAuth';

function HomePage() {
  const { can } = useAuth();
  return can.isCustomer ? <MyAccountsPage /> : <DashboardPage />;
}

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  { path: '/activate', element: <ActivatePage /> },
  { path: '/register', element: <RegisterPage /> },
  {
    element: (
      <RequireAuth>
        <AppShell />
      </RequireAuth>
    ),
    children: [
      { index: true, element: <HomePage /> },
      {
        path: 'customers',
        element: (
          <RequireCustomerDirectory>
            <CustomersPage />
          </RequireCustomerDirectory>
        ),
      },
      { path: 'customers/:customerId', element: <CustomerDetailPage /> },
      { path: 'accounts/:accountId', element: <AccountPage /> },
      { path: 'transactions', element: <TransactionLookupPage /> },
      {
        path: 'reports',
        element: (
          <RequireReports>
            <ReportsPage />
          </RequireReports>
        ),
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]);
