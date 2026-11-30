export type NavGroupKey = 'overview' | 'control' | 'system';

export interface SidebarNavItem {
  id: number;
  key: string;
  label: string;
  path: string;
  group: NavGroupKey;
  iconName:
    | 'LayoutDashboard'
    | 'Package'
    | 'Boxes'
    | 'ShoppingCart'
    | 'FileSpreadsheet'
    | 'CheckSquare'
    | 'ClipboardList'
    | 'ShieldCheck';
  badgeKey?: 'duplicates' | 'below_min' | 'open_orders';
}

export const NAV_GROUP_LABELS: Record<NavGroupKey, string> = {
  overview: 'Vận hành kho',
  control: 'Nhập liệu & Kiểm soát',
  system: 'Hệ thống',
};

export const SIDEBAR_NAV_ITEMS: SidebarNavItem[] = [
  { id: 1, key: 'dashboard', label: 'Tổng quan', path: '/dashboard', group: 'overview', iconName: 'LayoutDashboard' },
  { id: 2, key: 'catalog', label: 'Danh mục vật tư', path: '/catalog', group: 'overview', iconName: 'Package' },
  { id: 3, key: 'inventory', label: 'Tồn kho H1 & H2', path: '/inventory', group: 'overview', iconName: 'Boxes', badgeKey: 'below_min' },
  { id: 4, key: 'orders', label: 'Đơn hàng vật tư', path: '/orders', group: 'overview', iconName: 'ShoppingCart', badgeKey: 'open_orders' },
  { id: 5, key: 'reports', label: 'Import & Thẻ kho tổng', path: '/reports', group: 'control', iconName: 'FileSpreadsheet' },
  { id: 6, key: 'approvals', label: 'Xử lý trùng & Gắn mã', path: '/approvals', group: 'control', iconName: 'CheckSquare', badgeKey: 'duplicates' },
  { id: 7, key: 'my-tasks', label: 'Công việc của tôi', path: '/my-tasks', group: 'system', iconName: 'ClipboardList' },
  { id: 8, key: 'admin', label: 'Quản trị', path: '/admin', group: 'system', iconName: 'ShieldCheck' },
];
