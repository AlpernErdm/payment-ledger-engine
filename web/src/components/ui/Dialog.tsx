import { clsx } from 'clsx';
import { X } from 'lucide-react';
import { useEffect, useRef, type ReactNode } from 'react';
import { Button } from './Button';

interface DialogProps {
  open: boolean;
  onClose: () => void;
  title: ReactNode;
  description?: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
  variant?: 'modal' | 'drawer';
  width?: 'sm' | 'md' | 'lg';
}

const widths = { sm: 'w-[min(92vw,420px)]', md: 'w-[min(92vw,520px)]', lg: 'w-[min(94vw,640px)]' };

export function Dialog({ open, onClose, title, description, children, footer, variant = 'modal', width = 'md' }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) {
      return;
    }

    if (open && !dialog.open) {
      dialog.showModal();
    } else if (!open && dialog.open) {
      dialog.close();
    }
  }, [open]);

  const isDrawer = variant === 'drawer';

  return (
    <dialog
      ref={ref}
      onClose={onClose}
      onClick={(event) => {
        if (event.target === event.currentTarget) {
          onClose();
        }
      }}
      className={clsx(
        'border border-line bg-surface-raised p-0 text-ink shadow-pop backdrop:bg-overlay backdrop:backdrop-blur-[2px]',
        isDrawer
          ? 'my-0 ml-auto mr-0 h-dvh max-h-dvh w-[min(100vw,480px)] max-w-none rounded-none open:animate-slide-in'
          : clsx('m-auto max-h-[90dvh] rounded-2xl open:animate-rise-in', widths[width]),
      )}
    >
      {open && (
        <div className={clsx('flex flex-col', isDrawer ? 'h-full' : 'max-h-[90dvh]')}>
          <header className="flex items-start justify-between gap-4 border-b border-line px-6 py-5">
            <div className="min-w-0">
              <h2 className="text-base font-semibold tracking-tight">{title}</h2>
              {description && <p className="mt-1 text-[13px] text-ink-secondary">{description}</p>}
            </div>
            <Button variant="ghost" size="icon" onClick={onClose} aria-label="Kapat" className="-mr-2 -mt-1">
              <X />
            </Button>
          </header>
          <div className="scrollbar-thin min-h-0 flex-1 overflow-y-auto px-6 py-5">{children}</div>
          {footer && (
            <footer className="flex items-center justify-end gap-2 border-t border-line bg-surface-sunken/60 px-6 py-4">
              {footer}
            </footer>
          )}
        </div>
      )}
    </dialog>
  );
}
