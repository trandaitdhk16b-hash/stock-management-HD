import { useEffect, useRef, useState, type FormEvent } from 'react';
import {
  Edit3,
  Factory,
  Laptop,
  Lock,
  Plus,
  Power,
  RefreshCw,
  ShieldCheck,
  Users,
} from 'lucide-react';
import { wmsApi } from '../api/wmsApi';
import { Badge, type BadgeVariant } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { HorizontalScrollBar } from '../components/ui/HorizontalScrollBar';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  AdminDeviceDto,
  AdminUserDto,
  PlantScope,
  UserRole,
  WorkshopDto,
} from '../types/wms';

type AdminTab = 'users' | 'devices' | 'workshops';

const ROLE_OPTIONS: Array<{ value: UserRole; label: string }> = [
  { value: 'ADMIN', label: 'Quản trị viên — Toàn quyền hệ thống' },
  { value: 'MANAGER', label: 'Quản lý kho — Quản lý vật tư & đơn hàng' },
  { value: 'STAFF', label: 'Nhân viên kho — Quản lý kho phụ trách' },
  { value: 'ENGINEER', label: 'Kỹ sư thiết bị — Gửi Đơn Kỹ sư, chỉ xem kho H1/H2' },
];

const PLANT_OPTIONS: Array<{ value: PlantScope; label: string }> = [
  { value: 'HTMV1', label: 'HTMV1 (Kho H1)' },
  { value: 'HTMV2', label: 'HTMV2 (Kho H2)' },
  { value: 'ALL', label: 'Toàn hệ thống (H1 & H2)' },
];

function roleLabel(role: UserRole): string {
  switch (role) {
    case 'ADMIN':
      return 'Quản trị viên';
    case 'MANAGER':
      return 'Quản lý kho';
    case 'STAFF':
      return 'Nhân viên kho';
    case 'ENGINEER':
      return 'Kỹ sư';
    default:
      return role;
  }
}

function plantLabel(plant?: string | null): string {
  if (!plant || plant === 'ALL') return 'Toàn hệ thống (H1 & H2)';
  return plant;
}

interface PermissionMeta {
  label: string;
  variant: BadgeVariant;
  description: string;
  className?: string;
}

const PERMISSION_META: Record<string, PermissionMeta> = {
  MANAGE_ADMIN: {
    label: 'Quản trị',
    variant: 'purple',
    description: 'Quản trị tài khoản, thiết bị và danh mục xưởng',
  },
  RESOLVE_DUPLICATES: {
    label: 'Duyệt trùng',
    variant: 'warning',
    description: 'Duyệt và xử lý danh sách mã vật tư trùng lặp',
  },
  ASSIGN_PENDING_CODES: {
    label: 'Gắn mã mới',
    variant: 'teal',
    description: 'Cấp mã vật tư mới từ danh sách chờ cấp mã',
  },
  CREATE_ENGINEER_ORDER: {
    label: 'Đơn Kỹ sư',
    variant: 'purple',
    description: 'Tạo Đơn Kỹ sư gửi có ngày cần',
    className: 'border-[#6366F1]/50 bg-[#6366F1]/20 text-[#A5B4FC]',
  },
  EDIT_WAREHOUSE_H1: {
    label: 'Sửa H1',
    variant: 'success',
    description: 'Chỉnh sửa tồn kho và thẻ kho H1 (HTMV1)',
  },
  EDIT_WAREHOUSE_H2: {
    label: 'Sửa H2',
    variant: 'success',
    description: 'Chỉnh sửa tồn kho và thẻ kho H2 (HTMV2)',
  },
  MANAGE_MATERIALS: {
    label: 'Quản lý VT',
    variant: 'info',
    description: 'Thêm/sửa danh mục vật tư, phân bổ xưởng và định mức Min/Max',
  },
  MANAGE_ORDERS: {
    label: 'Quản lý đơn',
    variant: 'info',
    description: 'Quản lý và cập nhật tiến độ đơn đặt hàng',
  },
  CREATE_ORDER: {
    label: 'Tạo đơn',
    variant: 'info',
    description: 'Tạo đơn đặt hàng theo quyền kho/kỹ thuật',
  },
  VIEW_OVERVIEW: {
    label: 'Xem tổng quan',
    variant: 'neutral',
    description: 'Xem bảng tổng hợp vật tư và tồn kho H1/H2',
  },
};

function renderPermissionBadges(permissions?: string[]) {
  if (!permissions || permissions.length === 0) {
    return <span className="text-[11px] text-[#64748B]">Chưa gán quyền</span>;
  }

  return (
    <div className="flex max-w-[420px] flex-wrap gap-1">
      {permissions.map((perm) => {
        const key = perm.trim().toUpperCase();
        const meta = PERMISSION_META[key];
        return (
          <Badge
            key={perm}
            variant={meta?.variant ?? 'neutral'}
            title={meta?.description ?? 'Quyền truy cập hệ thống'}
            className={`px-2 py-0.5 text-[11px] leading-tight ${meta?.className ?? ''}`}
          >
            {meta?.label ?? perm}
          </Badge>
        );
      })}
    </div>
  );
}

function renderRoleBadge(role: UserRole) {
  switch (role) {
    case 'ADMIN':
      return <Badge variant="purple">Quản trị viên</Badge>;
    case 'MANAGER':
      return <Badge variant="info">Quản lý kho</Badge>;
    case 'STAFF':
      return <Badge variant="teal">Nhân viên kho</Badge>;
    case 'ENGINEER':
      return (
        <Badge
          variant="purple"
          className="border-[#6366F1]/50 bg-[#6366F1]/20 text-[#A5B4FC]"
          title="Kỹ sư thiết bị — Gửi Đơn Kỹ sư, chỉ xem kho H1/H2"
        >
          Kỹ sư
        </Badge>
      );
    default:
      return <Badge variant="neutral">{role}</Badge>;
  }
}

export function AdminPage() {
  const { isAdmin, globalRefreshNonce } = useAuth();
  const { pushToast } = useToast();

  const [activeTab, setActiveTab] = useState<AdminTab>('users');
  const [users, setUsers] = useState<AdminUserDto[]>([]);
  const [devices, setDevices] = useState<AdminDeviceDto[]>([]);
  const [workshops, setWorkshops] = useState<WorkshopDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [tabError, setTabError] = useState<string | null>(null);
  const usersTableRef = useRef<HTMLDivElement>(null);

  // Create User Modal
  const [showUserModal, setShowUserModal] = useState(false);
  const [newUsername, setNewUsername] = useState('');
  const [newFullName, setNewFullName] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [newRole, setNewRole] = useState<UserRole>('STAFF');
  const [newPlant, setNewPlant] = useState<PlantScope>('HTMV2');
  const [savingUser, setSavingUser] = useState(false);

  // Edit User Modal
  const [editUserTarget, setEditUserTarget] = useState<AdminUserDto | null>(null);
  const [editFullName, setEditFullName] = useState('');
  const [editRole, setEditRole] = useState<UserRole>('STAFF');
  const [editPlant, setEditPlant] = useState<PlantScope>('HTMV2');
  const [editIsActive, setEditIsActive] = useState(true);
  const [updatingUser, setUpdatingUser] = useState(false);

  // Create Workshop Modal
  const [showWorkshopModal, setShowWorkshopModal] = useState(false);
  const [newWsCode, setNewWsCode] = useState('');
  const [newWsName, setNewWsName] = useState('');
  const [newWsOrder, setNewWsOrder] = useState('6');

  const loadTabData = async (tab: AdminTab) => {
    setLoading(true);
    setTabError(null);
    try {
      if (tab === 'users') {
        setUsers(await wmsApi.getAdminUsers());
      } else if (tab === 'devices') {
        setDevices(await wmsApi.getAdminDevices());
      } else {
        setWorkshops(await wmsApi.getWorkshops());
      }
    } catch (err) {
      setTabError(err instanceof Error ? err.message : 'Không tải được dữ liệu quản trị');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadTabData(activeTab);
  }, [activeTab, globalRefreshNonce]);

  const handleCreateUser = async (e: FormEvent) => {
    e.preventDefault();
    setSavingUser(true);
    try {
      await wmsApi.createAdminUser({
        username: newUsername.trim(),
        password: newPassword,
        full_name: newFullName.trim(),
        role: newRole,
        home_plant_code: newPlant,
      });
      pushToast('success', `Đã tạo tài khoản ${newUsername} (${roleLabel(newRole)})`);
      setShowUserModal(false);
      setNewUsername('');
      setNewFullName('');
      setNewPassword('');
      setNewRole('STAFF');
      setNewPlant('HTMV2');
      await loadTabData('users');
    } catch (err) {
      pushToast('error', 'Không tạo được tài khoản', err instanceof Error ? err.message : undefined);
    } finally {
      setSavingUser(false);
    }
  };

  const openEditUserModal = (u: AdminUserDto) => {
    setEditUserTarget(u);
    setEditFullName(u.full_name || '');
    setEditRole(u.role);
    setEditPlant(u.home_plant_code);
    setEditIsActive(u.is_active);
  };

  const handleUpdateUser = async (e: FormEvent) => {
    e.preventDefault();
    if (!editUserTarget) return;
    setUpdatingUser(true);
    try {
      await wmsApi.patchAdminUser(editUserTarget.user_id, {
        full_name: editFullName.trim(),
        role: editRole,
        home_plant_code: editPlant,
        is_active: editIsActive,
      });
      pushToast(
        'success',
        `Đã cập nhật tài khoản ${editUserTarget.username}`,
        `Vai trò: ${roleLabel(editRole)} • Phạm vi: ${plantLabel(editPlant)}`,
      );
      setEditUserTarget(null);
      await loadTabData('users');
    } catch (err) {
      pushToast('error', 'Cập nhật tài khoản thất bại', err instanceof Error ? err.message : undefined);
    } finally {
      setUpdatingUser(false);
    }
  };

  const handleToggleUserActive = async (u: AdminUserDto) => {
    try {
      await wmsApi.patchAdminUser(u.user_id, { is_active: !u.is_active });
      pushToast(
        'success',
        `Đã ${u.is_active ? 'khóa' : 'mở khóa'} tài khoản ${u.username}`,
      );
      await loadTabData('users');
    } catch (err) {
      pushToast('error', 'Cập nhật tài khoản thất bại', err instanceof Error ? err.message : undefined);
    }
  };

  const handleDeviceStatus = async (deviceId: string, approval_status: 'APPROVED' | 'REVOKED') => {
    try {
      await wmsApi.patchAdminDevice(deviceId, { approval_status });
      pushToast(
        'success',
        `Đã cập nhật thiết bị → ${approval_status === 'APPROVED' ? 'Đã duyệt' : 'Đã thu hồi'}`,
      );
      await loadTabData('devices');
    } catch (err) {
      pushToast('error', 'Lỗi cập nhật thiết bị', err instanceof Error ? err.message : undefined);
    }
  };

  const handleCreateWorkshop = async (e: FormEvent) => {
    e.preventDefault();
    if (!newWsCode.trim() || !newWsName.trim()) return;
    try {
      await wmsApi.createWorkshop({
        workshop_code: newWsCode.trim().toUpperCase(),
        workshop_name: newWsName.trim(),
        sort_order: Number(newWsOrder) || 0,
        is_active: true,
      });
      pushToast('success', `Đã thêm xưởng ${newWsCode.trim().toUpperCase()}`);
      setShowWorkshopModal(false);
      setNewWsCode('');
      setNewWsName('');
      setNewWsOrder(String(workshops.length + 2));
      await loadTabData('workshops');
    } catch (err) {
      pushToast('error', 'Không thêm được xưởng mới', err instanceof Error ? err.message : undefined);
    }
  };

  const handleToggleWorkshop = async (ws: WorkshopDto) => {
    try {
      await wmsApi.patchWorkshop(ws.workshop_code, { is_active: !ws.is_active });
      pushToast(
        'success',
        `Xưởng ${ws.workshop_code} đã chuyển sang ${ws.is_active ? 'Tạm tắt' : 'Đang hoạt động'}`,
      );
      await loadTabData('workshops');
    } catch (err) {
      pushToast('error', 'Không cập nhật được trạng thái xưởng', err instanceof Error ? err.message : undefined);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-[#F1F5F9]">Quản trị hệ thống</h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Quản lý tài khoản phân quyền, thiết bị truy cập và danh mục xưởng.
          </p>
        </div>
        {!isAdmin && (
          <Badge variant="warning">
            <Lock className="h-3 w-3" />
            Chế độ chỉ xem (Chỉ Quản trị viên được chỉnh sửa)
          </Badge>
        )}
      </div>

      {/* 3 Sub-tabs */}
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] pb-3">
        <div className="flex flex-wrap gap-2">
          {(
            [
              { key: 'users', label: 'Tài khoản & Phân quyền', icon: Users },
              { key: 'devices', label: 'Thiết bị truy cập', icon: Laptop },
              { key: 'workshops', label: 'Danh mục xưởng', icon: Factory },
            ] as const
          ).map((t) => {
            const Icon = t.icon;
            return (
              <Button
                key={t.key}
                variant={activeTab === t.key ? 'primary' : 'secondary'}
                size="sm"
                onClick={() => setActiveTab(t.key)}
                icon={<Icon className="h-3.5 w-3.5" />}
              >
                {t.label}
              </Button>
            );
          })}
        </div>
        <Button
          size="sm"
          variant="ghost"
          loading={loading}
          onClick={() => void loadTabData(activeTab)}
          icon={<RefreshCw className="h-3.5 w-3.5" />}
        >
          Làm mới
        </Button>
      </div>

      {tabError && (
        <div className="rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
          {tabError}
        </div>
      )}

      {/* Tab 1: Users & RBAC */}
      {activeTab === 'users' && (
        <div className="space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3 text-xs">
            <div>
              <p className="font-semibold text-[#F1F5F9]">Ma trận phân quyền tài khoản</p>
              <p className="mt-0.5 text-[#94A3B8]">
                Hiển thị trực tiếp các quyền được cấp cho từng tài khoản. Di chuột lên từng nhãn quyền để xem mô tả chi tiết.
              </p>
            </div>
            {isAdmin && (
              <Button
                size="sm"
                onClick={() => setShowUserModal(true)}
                icon={<Plus className="h-3.5 w-3.5" />}
              >
                Tạo tài khoản
              </Button>
            )}
          </div>
          <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E]">
            <div ref={usersTableRef} className="overflow-x-auto rounded-t-xl">
              <table className="w-full text-left text-xs">
              <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
                <tr>
                  <th className="px-4 py-3">Tên đăng nhập</th>
                  <th className="px-4 py-3">Họ và tên</th>
                  <th className="px-4 py-3">Vai trò</th>
                  <th className="px-4 py-3">Kho phụ trách</th>
                  <th className="px-4 py-3">Ma trận quyền</th>
                  <th className="px-4 py-3">Trạng thái</th>
                  <th className="px-4 py-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#1E2D4A]/60">
                {users.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="px-4 py-8 text-center text-[#94A3B8]">
                      {loading
                        ? 'Đang tải danh sách tài khoản...'
                        : 'Không có dữ liệu hoặc tài khoản chưa được cấp quyền Quản trị.'}
                    </td>
                  </tr>
                ) : (
                  users.map((u) => (
                    <tr key={u.user_id} className="hover:bg-[#16223A]">
                      <td className="whitespace-nowrap px-4 py-2.5 font-mono font-semibold text-[#F1F5F9]">
                        {u.username}
                      </td>
                      <td className="whitespace-nowrap px-4 py-2.5 text-[#F1F5F9]">
                        {u.full_name || '—'}
                      </td>
                      <td className="whitespace-nowrap px-4 py-2.5">{renderRoleBadge(u.role)}</td>
                      <td className="whitespace-nowrap px-4 py-2.5 text-[#94A3B8]">
                        {plantLabel(u.home_plant_code)}
                      </td>
                      <td className="px-4 py-2.5">
                        {renderPermissionBadges(u.permissions)}
                      </td>
                      <td className="whitespace-nowrap px-4 py-2.5">
                        <Badge variant={u.is_active ? 'success' : 'danger'}>
                          {u.is_active ? 'Đang hoạt động' : 'Đã khóa'}
                        </Badge>
                      </td>
                      <td className="whitespace-nowrap px-4 py-2.5 text-right">
                        {isAdmin ? (
                          <div className="inline-flex items-center gap-1.5">
                            <Button
                              size="sm"
                              variant="secondary"
                              onClick={() => openEditUserModal(u)}
                              icon={<Edit3 className="h-3 w-3" />}
                            >
                              Sửa
                            </Button>
                            <Button
                              size="sm"
                              variant={u.is_active ? 'ghost' : 'secondary'}
                              onClick={() => void handleToggleUserActive(u)}
                            >
                              {u.is_active ? 'Khóa' : 'Mở khóa'}
                            </Button>
                          </div>
                        ) : (
                          <span className="text-[11px] text-[#64748B]">Chỉ Quản trị viên</span>
                        )}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
            </div>
            <HorizontalScrollBar scrollContainerRef={usersTableRef} label="Trượt ngang danh sách tài khoản" />
          </div>
        </div>
      )}

      {/* Tab 2: Devices */}
      {activeTab === 'devices' && (
        <div className="overflow-x-auto rounded-xl border border-[#1E2D4A] bg-[#111B2E]">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
              <tr>
                <th className="px-4 py-3">Thiết bị</th>
                <th className="px-4 py-3">Mã định danh</th>
                <th className="px-4 py-3">Kho</th>
                <th className="px-4 py-3">Trạng thái</th>
                <th className="px-4 py-3 text-right">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#1E2D4A]/60">
              {devices.length === 0 ? (
                <tr>
                  <td colSpan={5} className="px-4 py-8 text-center text-[#94A3B8]">
                    {loading ? 'Đang tải thiết bị...' : 'Không có thiết bị hoặc yêu cầu quyền Quản trị.'}
                  </td>
                </tr>
              ) : (
                devices.map((d) => (
                  <tr key={d.device_id} className="hover:bg-[#16223A]">
                    <td className="px-4 py-2.5 font-medium text-[#F1F5F9]">{d.device_name}</td>
                    <td className="px-4 py-2.5 font-mono text-[#94A3B8]">
                      {d.device_fingerprint}
                    </td>
                    <td className="px-4 py-2.5">{plantLabel(d.plant_code)}</td>
                    <td className="px-4 py-2.5">
                      <Badge
                        variant={
                          d.approval_status === 'APPROVED'
                            ? 'success'
                            : d.approval_status === 'REVOKED'
                              ? 'danger'
                              : 'warning'
                        }
                      >
                        {d.approval_status === 'APPROVED'
                          ? 'Đã duyệt'
                          : d.approval_status === 'REVOKED'
                            ? 'Đã thu hồi'
                            : 'Chờ duyệt'}
                      </Badge>
                    </td>
                    <td className="px-4 py-2.5 text-right">
                      {isAdmin && (
                        <div className="inline-flex gap-1.5">
                          {d.approval_status !== 'APPROVED' && (
                            <Button
                              size="sm"
                              variant="secondary"
                              onClick={() => void handleDeviceStatus(d.device_id, 'APPROVED')}
                            >
                              Duyệt
                            </Button>
                          )}
                          {d.approval_status !== 'REVOKED' && (
                            <Button
                              size="sm"
                              variant="danger"
                              onClick={() => void handleDeviceStatus(d.device_id, 'REVOKED')}
                            >
                              Thu hồi
                            </Button>
                          )}
                        </div>
                      )}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {/* Tab 3: Workshops */}
      {activeTab === 'workshops' && (
        <div className="space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 text-xs">
            <div>
              <p className="font-semibold text-[#F1F5F9]">Danh mục xưởng</p>
              <p className="text-[#94A3B8]">
                Gồm 5 xưởng mặc định (BS, PS, ASS, QC, ME), hỗ trợ thêm xưởng mới hoặc bật/tắt không ảnh hưởng lịch sử dữ liệu.
              </p>
            </div>
            {isAdmin && (
              <Button
                size="sm"
                onClick={() => setShowWorkshopModal(true)}
                icon={<Plus className="h-3.5 w-3.5" />}
              >
                Thêm xưởng mới
              </Button>
            )}
          </div>

          <div className="overflow-x-auto rounded-xl border border-[#1E2D4A] bg-[#111B2E]">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
                <tr>
                  <th className="px-4 py-3">Thứ tự</th>
                  <th className="px-4 py-3">Mã xưởng</th>
                  <th className="px-4 py-3">Tên xưởng</th>
                  <th className="px-4 py-3">Trạng thái</th>
                  <th className="px-4 py-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#1E2D4A]/60">
                {workshops.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="px-4 py-8 text-center text-[#94A3B8]">
                      {loading ? 'Đang tải danh mục xưởng...' : 'Chưa có xưởng nào trong danh mục.'}
                    </td>
                  </tr>
                ) : (
                  workshops.map((ws) => (
                    <tr key={ws.workshop_code} className="hover:bg-[#16223A]">
                      <td className="wms-tabular px-4 py-2.5 text-[#94A3B8]">{ws.sort_order}</td>
                      <td className="px-4 py-2.5 font-mono font-bold text-[#3B82F6]">
                        {ws.workshop_code}
                      </td>
                      <td className="px-4 py-2.5 font-medium text-[#F1F5F9]">
                        {ws.workshop_name}
                      </td>
                      <td className="px-4 py-2.5">
                        <Badge variant={ws.is_active ? 'success' : 'neutral'}>
                          {ws.is_active ? 'Đang hoạt động' : 'Đã tắt'}
                        </Badge>
                      </td>
                      <td className="px-4 py-2.5 text-right">
                        {isAdmin ? (
                          <Button
                            size="sm"
                            variant={ws.is_active ? 'ghost' : 'secondary'}
                            onClick={() => void handleToggleWorkshop(ws)}
                            icon={<Power className="h-3 w-3" />}
                          >
                            {ws.is_active ? 'Tắt' : 'Bật lại'}
                          </Button>
                        ) : (
                          <span className="text-[11px] text-[#64748B]">Chỉ Quản trị viên</span>
                        )}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Modal tạo User */}
      <Modal
        open={showUserModal}
        onClose={() => setShowUserModal(false)}
        title="Tạo tài khoản mới"
      >
        <form onSubmit={handleCreateUser} className="space-y-3">
          <Input
            label="Tên đăng nhập"
            value={newUsername}
            onChange={(e) => setNewUsername(e.target.value)}
            placeholder="vd: ky_su_me01"
            required
          />
          <Input
            label="Họ và tên"
            value={newFullName}
            onChange={(e) => setNewFullName(e.target.value)}
            placeholder="vd: Nguyễn Văn A"
            required
          />
          <Input
            label="Mật khẩu"
            type="password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
          />
          <Select
            label="Vai trò"
            value={newRole}
            onChange={(e) => setNewRole(e.target.value as UserRole)}
            options={ROLE_OPTIONS}
          />
          <Select
            label="Kho phụ trách"
            value={newPlant}
            onChange={(e) => setNewPlant(e.target.value as PlantScope)}
            options={PLANT_OPTIONS}
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setShowUserModal(false)}>
              Hủy
            </Button>
            <Button type="submit" loading={savingUser} icon={<ShieldCheck className="h-3.5 w-3.5" />}>
              Tạo tài khoản
            </Button>
          </div>
        </form>
      </Modal>

      {/* Modal sửa User */}
      <Modal
        open={Boolean(editUserTarget)}
        onClose={() => setEditUserTarget(null)}
        title={editUserTarget ? `Sửa tài khoản — ${editUserTarget.username}` : 'Sửa tài khoản'}
        subtitle="Cập nhật thông tin, vai trò và trạng thái hoạt động của tài khoản"
      >
        {editUserTarget && (
          <form onSubmit={handleUpdateUser} className="space-y-3">
            <Input
              label="Tên đăng nhập"
              value={editUserTarget.username}
              disabled
            />
            <Input
              label="Họ và tên"
              value={editFullName}
              onChange={(e) => setEditFullName(e.target.value)}
              required
            />
            <Select
              label="Vai trò"
              value={editRole}
              onChange={(e) => setEditRole(e.target.value as UserRole)}
              options={ROLE_OPTIONS}
            />
            <Select
              label="Kho phụ trách"
              value={editPlant}
              onChange={(e) => setEditPlant(e.target.value as PlantScope)}
              options={PLANT_OPTIONS}
            />
            <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-xs text-[#F1F5F9]">
              <input
                type="checkbox"
                checked={editIsActive}
                onChange={(e) => setEditIsActive(e.target.checked)}
                className="h-3.5 w-3.5 accent-[#10B981]"
              />
              <span>Tài khoản đang hoạt động</span>
            </label>
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setEditUserTarget(null)}>
                Hủy
              </Button>
              <Button
                type="submit"
                loading={updatingUser}
                icon={<ShieldCheck className="h-3.5 w-3.5" />}
              >
                Lưu thay đổi
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* Modal thêm Xưởng */}
      <Modal
        open={showWorkshopModal}
        onClose={() => setShowWorkshopModal(false)}
        title="Thêm xưởng mới"
      >
        <form onSubmit={handleCreateWorkshop} className="space-y-3">
          <Input
            label="Mã xưởng *"
            value={newWsCode}
            onChange={(e) => setNewWsCode(e.target.value)}
            placeholder="vd: QA, DL, XLNT"
            required
          />
          <Input
            label="Tên xưởng *"
            value={newWsName}
            onChange={(e) => setNewWsName(e.target.value)}
            placeholder="vd: Kiểm soát chất lượng"
            required
          />
          <Input
            label="Thứ tự hiển thị"
            type="number"
            min="0"
            value={newWsOrder}
            onChange={(e) => setNewWsOrder(e.target.value)}
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setShowWorkshopModal(false)}>
              Hủy
            </Button>
            <Button type="submit" icon={<Factory className="h-3.5 w-3.5" />}>
              Lưu xưởng mới
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
