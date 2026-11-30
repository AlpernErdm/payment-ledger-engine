import { createBrowserRouter } from 'react-router';
import { AppShell } from '@/components/layout/AppShell';
import { AccountPage } from '@/pages/accounts/AccountPage';
import { CustomerDetailPage } from '@/pages/customers/CustomerDetailPage';
import { CustomersPage } from '@/pages/customers/CustomersPage';
import { DashboardPage } from '@/pages/DashboardPage';
import { LoginPage } from '@/pages/LoginPage';
import { NotFoundPage } from '@/pages/NotFoundPage';
import { ReportsPage } from '@/pages/ReportsPage';
import { TransactionLookupPage } from '@/pages/TransactionLookupPage';
import { RequireAuth, RequireReports } from './RequireAuth';

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  {
    element: (
      <RequireAuth>
        <AppShell />
      </RequireAuth>
    ),
    children: [
      { index: true, element: <DashboardPage /> },
      { path: 'customers', element: <CustomersPage /> },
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
