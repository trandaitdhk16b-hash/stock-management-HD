import { lazy, Suspense, type ReactNode } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AppShell } from './components/layout/AppShell';
import { ToastProvider } from './components/ui/Toast';
import { AuthProvider, useAuth } from './contexts/AuthContext';

const AdminPage = lazy(() =>
  import('./pages/AdminPage').then((m) => ({ default: m.AdminPage })),
);
const ApprovalsPage = lazy(() =>
  import('./pages/ApprovalsPage').then((m) => ({ default: m.ApprovalsPage })),
);
const DashboardPage = lazy(() =>
  import('./pages/DashboardPage').then((m) => ({ default: m.DashboardPage })),
);
const InventoryPage = lazy(() =>
  import('./pages/InventoryPage').then((m) => ({ default: m.InventoryPage })),
);
const LoginPage = lazy(() =>
  import('./pages/LoginPage').then((m) => ({ default: m.LoginPage })),
);
const MaterialsCatalogPage = lazy(() =>
  import('./pages/MaterialsCatalogPage').then((m) => ({ default: m.MaterialsCatalogPage })),
);
const MyTasksPage = lazy(() =>
  import('./pages/MyTasksPage').then((m) => ({ default: m.MyTasksPage })),
);
const OrdersPage = lazy(() =>
  import('./pages/OrdersPage').then((m) => ({ default: m.OrdersPage })),
);
const ReportsImportPage = lazy(() =>
  import('./pages/ReportsImportPage').then((m) => ({ default: m.ReportsImportPage })),
);

function PageSkeleton({ fullScreen = false }: { fullScreen?: boolean }) {
  if (fullScreen) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-[#0B1220] p-6">
        <div className="w-full max-w-md space-y-4 rounded-2xl border border-[#1E2D4A] bg-[#111B2E] p-6">
          <div className="h-6 w-2/3 animate-pulse rounded bg-[#16223A]" />
          <div className="h-4 w-1/2 animate-pulse rounded bg-[#16223A]" />
          <div className="space-y-3 pt-2">
            <div className="h-10 w-full animate-pulse rounded-lg bg-[#16223A]" />
            <div className="h-10 w-full animate-pulse rounded-lg bg-[#16223A]" />
            <div className="h-10 w-full animate-pulse rounded-lg bg-[#1E2D4A]" />
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-4 p-1" aria-busy="true" aria-label="Đang tải mô-đun">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="space-y-2">
          <div className="h-6 w-64 animate-pulse rounded-md bg-[#16223A]" />
          <div className="h-3.5 w-96 max-w-[80vw] animate-pulse rounded bg-[#16223A]/70" />
        </div>
        <div className="flex gap-2">
          <div className="h-8 w-28 animate-pulse rounded-lg bg-[#16223A]" />
          <div className="h-8 w-32 animate-pulse rounded-lg bg-[#16223A]" />
        </div>
      </div>

      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {[0, 1, 2, 3].map((idx) => (
          <div
            key={idx}
            className="h-24 animate-pulse rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4"
          >
            <div className="h-3 w-24 rounded bg-[#16223A]" />
            <div className="mt-3 h-7 w-20 rounded bg-[#1E2D4A]" />
          </div>
        ))}
      </div>

      <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4">
        <div className="mb-3 h-9 w-full animate-pulse rounded-lg bg-[#16223A]" />
        <div className="space-y-2.5">
          {[0, 1, 2, 3, 4, 5].map((idx) => (
            <div key={idx} className="h-10 w-full animate-pulse rounded bg-[#16223A]/70" />
          ))}
        </div>
      </div>
    </div>
  );
}

function ProtectedShell({ children }: { children: ReactNode }) {
  const { user, initializing } = useAuth();

  if (initializing) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-[#0B1220] text-sm text-[#94A3B8]">
        Đang kiểm tra phiên đăng nhập...
      </div>
    );
  }

  if (!user) {
    return <Navigate to="/login" replace />;
  }

  return (
    <AppShell>
      <Suspense fallback={<PageSkeleton />}>{children}</Suspense>
    </AppShell>
  );
}

function AppRoutes() {
  return (
    <Routes>
      <Route
        path="/login"
        element={
          <Suspense fallback={<PageSkeleton fullScreen />}>
            <LoginPage />
          </Suspense>
        }
      />

      {/* 8 phân hệ cốt lõi WMS */}
      <Route
        path="/dashboard"
        element={
          <ProtectedShell>
            <DashboardPage />
          </ProtectedShell>
        }
      />
      <Route
        path="/catalog"
        element={
          <ProtectedShell>
            <MaterialsCatalogPage mode="catalog" />
          </ProtectedShell>
        }
      />
      <Route
        path="/inventory"
        element={
          <ProtectedShell>
            <InventoryPage />
          </ProtectedShell>
        }
      />
      <Route
        path="/orders"
        element={
          <ProtectedShell>
            <OrdersPage />
          </ProtectedShell>
        }
      />
      <Route
        path="/reports"
        element={
          <ProtectedShell>
            <ReportsImportPage />
          </ProtectedShell>
        }
      />
      <Route
        path="/approvals"
        element={
          <ProtectedShell>
            <ApprovalsPage />
          </ProtectedShell>
        }
      />
      <Route
        path="/my-tasks"
        element={
          <ProtectedShell>
            <MyTasksPage />
          </ProtectedShell>
        }
      />
      <Route
        path="/admin"
        element={
          <ProtectedShell>
            <AdminPage />
          </ProtectedShell>
        }
      />

      {/* Giữ redirect cho link cũ */}
      <Route path="/search" element={<Navigate to="/catalog" replace />} />
      <Route path="/locations" element={<Navigate to="/inventory" replace />} />

      <Route path="/" element={<Navigate to="/dashboard" replace />} />
      <Route path="*" element={<Navigate to="/dashboard" replace />} />
    </Routes>
  );
}

export function App() {
  return (
    <ToastProvider>
      <AuthProvider>
        <BrowserRouter>
          <AppRoutes />
        </BrowserRouter>
      </AuthProvider>
    </ToastProvider>
  );
}
export default App;
