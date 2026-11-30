import { clsx } from 'clsx';
import {
  ChartColumnBig,
  LayoutDashboard,
  LogOut,
  Menu,
  Moon,
  ReceiptText,
  Sun,
  Users,
  WalletCards,
  X,
  type LucideIcon,
} from 'lucide-react';
import { useState } from 'react';
import { NavLink, Outlet } from 'react-router';
import { useAuth } from '@/auth/AuthContext';
import { roleLabels } from '@/auth/session';
import { Button } from '@/components/ui/Button';
import { useTheme } from '@/lib/theme';
import { BrandName } from './BrandMark';

interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
  end?: boolean;
}

function Sidebar({ onNavigate }: { onNavigate: () => void }) {
  const { session, signOut, can } = useAuth();
  const { theme, toggle } = useTheme();

  const items: NavItem[] = can.isCustomer
    ? [
        { to: '/', label: 'Hesaplarım', icon: WalletCards, end: true },
        { to: '/transactions', label: 'İşlem sorgula', icon: ReceiptText },
      ]
    : [
        { to: '/', label: 'Genel bakış', icon: LayoutDashboard, end: true },
        ...(can.browseCustomers ? [{ to: '/customers', label: 'Müşteriler', icon: Users }] : []),
        { to: '/transactions', label: 'İşlem sorgula', icon: ReceiptText },
        ...(can.viewReports ? [{ to: '/reports', label: 'Raporlar', icon: ChartColumnBig }] : []),
      ];

  const role = session?.roles[0];

  return (
    <div className="flex h-full flex-col">
      <div className="px-5 pb-6 pt-6">
        <BrandName />
      </div>

      <nav aria-label="Ana menü" className="flex-1 space-y-0.5 px-3">
        <p className="px-3 pb-2 text-[11px] font-semibold uppercase tracking-[0.1em] text-ink-tertiary">Menü</p>
        {items.map(({ to, label, icon: Icon, end }) => (
          <NavLink
            key={to}
            to={to}
            end={end}
            onClick={onNavigate}
            className={({ isActive }) =>
              clsx(
                'group flex h-9 items-center gap-3 rounded-lg px-3 text-sm font-medium transition-colors',
                isActive
                  ? 'bg-surface text-ink shadow-card ring-1 ring-line'
                  : 'text-ink-secondary hover:bg-surface/60 hover:text-ink',
              )
            }
          >
            {({ isActive }) => (
              <>
                <Icon
                  className={clsx('size-[18px]', isActive ? 'text-accent' : 'text-ink-tertiary group-hover:text-ink-secondary')}
                />
                {label}
              </>
            )}
          </NavLink>
        ))}
      </nav>

      <div className="m-3 rounded-xl border border-line bg-surface p-3 shadow-card">
        <div className="flex items-center gap-3">
          <span className="grid size-9 place-items-center rounded-full bg-accent-soft text-sm font-semibold uppercase text-accent-ink">
            {session?.displayName.charAt(0)}
          </span>
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-semibold text-ink">{session?.displayName}</p>
            <p className="text-xs text-ink-tertiary">{role ? roleLabels[role] : 'Rol yok'}</p>
          </div>
        </div>
        <div className="mt-3 flex gap-2">
          <Button variant="secondary" size="sm" className="flex-1" onClick={toggle} icon={theme === 'dark' ? <Sun /> : <Moon />}>
            {theme === 'dark' ? 'Açık tema' : 'Koyu tema'}
          </Button>
          <Button variant="secondary" size="sm" onClick={signOut} aria-label="Çıkış yap" title="Çıkış yap">
            <LogOut />
          </Button>
        </div>
      </div>
    </div>
  );
}

export function AppShell() {
  const [menuOpen, setMenuOpen] = useState(false);

  return (
    <div className="min-h-dvh lg:grid lg:grid-cols-[260px_1fr]">
      <aside className="sticky top-0 hidden h-dvh border-r border-line bg-surface-sunken/60 lg:block">
        <Sidebar onNavigate={() => undefined} />
      </aside>

      <div className="sticky top-0 z-30 flex items-center justify-between border-b border-line bg-canvas/85 px-4 py-3 backdrop-blur lg:hidden">
        <BrandName />
        <Button variant="ghost" size="icon" onClick={() => setMenuOpen(true)} aria-label="Menüyü aç">
          <Menu />
        </Button>
      </div>

      {menuOpen && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <button
            type="button"
            aria-label="Menüyü kapat"
            className="absolute inset-0 animate-fade-in bg-overlay"
            onClick={() => setMenuOpen(false)}
          />
          <aside className="relative h-full w-[280px] animate-slide-in border-r border-line bg-canvas">
            <Button
              variant="ghost"
              size="icon"
              className="absolute right-3 top-5"
              onClick={() => setMenuOpen(false)}
              aria-label="Menüyü kapat"
            >
              <X />
            </Button>
            <Sidebar onNavigate={() => setMenuOpen(false)} />
          </aside>
        </div>
      )}

      <main className="min-w-0">
        <div className="mx-auto w-full max-w-[1180px] px-4 py-8 sm:px-6 lg:px-10 lg:py-10">
          <Outlet />
        </div>
      </main>
    </div>
  );
}
