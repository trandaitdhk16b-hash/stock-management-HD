import {
  createContext,
  useCallback,
  useContext,
  useState,
  type ReactNode,
} from 'react';
import { AlertTriangle, CheckCircle2, Info, X, XCircle } from 'lucide-react';

type ToastKind = 'success' | 'error' | 'warning' | 'info';

interface ToastItem {
  id: string;
  kind: ToastKind;
  title: string;
  description?: string;
}

interface ToastContextValue {
  pushToast: (kind: ToastKind, title: string, description?: string) => void;
}

const ToastContext = createContext<ToastContextValue | null>(null);

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([]);

  const removeToast = useCallback((id: string) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  const pushToast = useCallback(
    (kind: ToastKind, title: string, description?: string) => {
      const id = `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`;
      setToasts((prev) => [...prev.slice(-4), { id, kind, title, description }]);
      window.setTimeout(() => removeToast(id), 4500);
    },
    [removeToast],
  );

  const iconFor = (kind: ToastKind) => {
    switch (kind) {
      case 'success':
        return <CheckCircle2 className="h-4 w-4 text-[#10B981]" />;
      case 'error':
        return <XCircle className="h-4 w-4 text-[#EF4444]" />;
      case 'warning':
        return <AlertTriangle className="h-4 w-4 text-[#F59E0B]" />;
      default:
        return <Info className="h-4 w-4 text-[#3B82F6]" />;
    }
  };

  return (
    <ToastContext.Provider value={{ pushToast }}>
      {children}
      <div className="fixed bottom-4 right-4 z-50 flex w-80 max-w-[calc(100vw-2rem)] flex-col gap-2">
        {toasts.map((t) => (
          <div
            key={t.id}
            className="flex items-start gap-2.5 rounded-xl border border-[#1E2D4A] bg-[#16223A] p-3 text-xs shadow-card"
          >
            <span className="mt-0.5 shrink-0">{iconFor(t.kind)}</span>
            <div className="min-w-0 flex-1">
              <p className="font-semibold text-[#F1F5F9]">{t.title}</p>
              {t.description && <p className="mt-0.5 text-[#94A3B8]">{t.description}</p>}
            </div>
            <button
              type="button"
              onClick={() => removeToast(t.id)}
              className="rounded p-0.5 text-[#94A3B8] hover:text-[#F1F5F9]"
            >
              <X className="h-3.5 w-3.5" />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() {
  const ctx = useContext(ToastContext);
  if (!ctx) throw new Error('useToast must be used within ToastProvider');
  return ctx;
}
