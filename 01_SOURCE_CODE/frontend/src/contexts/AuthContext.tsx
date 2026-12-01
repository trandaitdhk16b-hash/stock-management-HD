import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { getStoredToken, setStoredToken } from '../api/client';
import { wmsApi } from '../api/wmsApi';
import type {
  AuthUser,
  DashboardSummaryDto,
  LoginRequest,
  TableDensity,
  WarehouseFilter,
} from '../types/wms';

interface AuthContextValue {
  user: AuthUser | null;
  deviceStatus: string | null;
  currentNodeId: string | null;
  initializing: boolean;
  selectedWarehouse: WarehouseFilter;
  setSelectedWarehouse: (wh: WarehouseFilter) => void;
  tableDensity: TableDensity;
  setTableDensity: (density: TableDensity) => void;
  dashboardSummary: DashboardSummaryDto | null;
  summaryError: string | null;
  globalRefreshNonce: number;
  refreshingGlobal: boolean;
  lastRefreshedAt: Date | null;
  refreshDashboardSummary: () => Promise<void>;
  triggerGlobalRefresh: () => Promise<void>;
  login: (req: LoginRequest) => Promise<AuthUser>;
  logout: () => void;
  isAdmin: boolean;
  isManagerOrAdmin: boolean;
  canEditH1: boolean;
  canEditH2: boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [deviceStatus, setDeviceStatus] = useState<string | null>(null);
  const [currentNodeId, setCurrentNodeId] = useState<string | null>(null);
  const [initializing, setInitializing] = useState(true);
  const [selectedWarehouse, setSelectedWarehouse] = useState<WarehouseFilter>('ALL');
  const [tableDensity, setTableDensity] = useState<TableDensity>('compact');
  const [dashboardSummary, setDashboardSummary] = useState<DashboardSummaryDto | null>(null);
  const [summaryError, setSummaryError] = useState<string | null>(null);
  const [globalRefreshNonce, setGlobalRefreshNonce] = useState(0);
  const [refreshingGlobal, setRefreshingGlobal] = useState(false);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(null);

  const refreshDashboardSummary = useCallback(async () => {
    if (!getStoredToken()) return;
    try {
      const res = await wmsApi.getDashboardSummary(selectedWarehouse);
      setDashboardSummary({
        ...res,
        pending_codes_count: res.pending_codes_count ?? 0,
        pending_minmax_count: res.pending_minmax_count ?? 0,
      });
      setSummaryError(null);
      setLastRefreshedAt(new Date());
    } catch (err) {
      setSummaryError(
        err instanceof Error ? err.message : 'Không tải được dữ liệu tổng quan kho',
      );
    }
  }, [selectedWarehouse]);

  const triggerGlobalRefresh = useCallback(async () => {
    setRefreshingGlobal(true);
    setGlobalRefreshNonce((n) => n + 1);
    try {
      await refreshDashboardSummary();
    } finally {
      window.setTimeout(() => setRefreshingGlobal(false), 300);
    }
  }, [refreshDashboardSummary]);

  useEffect(() => {
    const token = getStoredToken();
    if (!token) {
      setInitializing(false);
      return;
    }

    wmsApi
      .me()
      .then((res) => {
        const baseUser = res.user ?? {
          user_id: res.user_id ?? '',
          username: res.username ?? '',
          full_name: res.full_name,
          role: res.role ?? 'STAFF',
          home_plant_code: res.home_plant_code ?? 'ALL',
          permissions: res.permissions ?? [],
        };
        const u: AuthUser = {
          ...baseUser,
          can_edit_h1: baseUser.can_edit_h1 ?? res.can_edit_h1,
          can_edit_h2: baseUser.can_edit_h2 ?? res.can_edit_h2,
        };
        setUser(u);
        setDeviceStatus(res.device_status ?? 'APPROVED');
        setCurrentNodeId(res.node_id ?? null);
        if (u.home_plant_code === 'HTMV1') {
          setSelectedWarehouse('H1');
        } else if (u.home_plant_code === 'HTMV2') {
          setSelectedWarehouse('H2');
        } else {
          setSelectedWarehouse('ALL');
        }
      })
      .catch(() => {
        setStoredToken(null);
        setUser(null);
      })
      .finally(() => setInitializing(false));
  }, []);

  useEffect(() => {
    if (!user) {
      setDashboardSummary(null);
      setSummaryError(null);
      return;
    }
    void refreshDashboardSummary();
    const timer = window.setInterval(() => void refreshDashboardSummary(), 30000);
    return () => window.clearInterval(timer);
  }, [user, refreshDashboardSummary]);

  const login = useCallback(async (req: LoginRequest) => {
    const res = await wmsApi.login(req);
    setStoredToken(res.access_token);
    setUser(res.user);
    setDeviceStatus(res.device_status ?? 'APPROVED');
    setCurrentNodeId(res.node_id ?? req.node_id);
    if (res.user.home_plant_code === 'HTMV1') {
      setSelectedWarehouse('H1');
    } else if (res.user.home_plant_code === 'HTMV2') {
      setSelectedWarehouse('H2');
    } else {
      setSelectedWarehouse('ALL');
    }
    return res.user;
  }, []);

  const logout = useCallback(() => {
    setStoredToken(null);
    setUser(null);
    setDeviceStatus(null);
    setDashboardSummary(null);
    setSummaryError(null);
  }, []);

  const value = useMemo<AuthContextValue>(() => {
    const isAdmin = user?.role === 'ADMIN';
    const isManagerOrAdmin = user?.role === 'ADMIN' || user?.role === 'MANAGER';
    const canEditH1 =
      typeof user?.can_edit_h1 === 'boolean'
        ? user.can_edit_h1
        : isAdmin || user?.home_plant_code === 'HTMV1';
    const canEditH2 =
      typeof user?.can_edit_h2 === 'boolean'
        ? user.can_edit_h2
        : isAdmin || user?.home_plant_code === 'HTMV2';

    return {
      user,
      deviceStatus,
      currentNodeId,
      initializing,
      selectedWarehouse,
      setSelectedWarehouse,
      tableDensity,
      setTableDensity,
      dashboardSummary,
      summaryError,
      globalRefreshNonce,
      refreshingGlobal,
      lastRefreshedAt,
      refreshDashboardSummary,
      triggerGlobalRefresh,
      login,
      logout,
      isAdmin,
      isManagerOrAdmin,
      canEditH1,
      canEditH2,
    };
  }, [
    user,
    deviceStatus,
    currentNodeId,
    initializing,
    selectedWarehouse,
    tableDensity,
    dashboardSummary,
    summaryError,
    globalRefreshNonce,
    refreshingGlobal,
    lastRefreshedAt,
    refreshDashboardSummary,
    triggerGlobalRefresh,
    login,
    logout,
  ]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
