import { useState, type FormEvent } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { KeyRound, Lock, ShieldAlert, UserCheck } from 'lucide-react';
import { ApiError } from '../api/client';
import { Button } from '../components/ui/Button';
import { Input } from '../components/ui/Input';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';

interface DemoAccountPreset {
  label: string;
  username: string;
  password: string;
  role: 'ADMIN' | 'MANAGER' | 'STAFF' | 'ENGINEER';
  roleLabel: string;
  plantScopeLabel: string;
  nodeId: string;
  deviceFingerprint: string;
  roleDesc: string;
}

const DEMO_ACCOUNTS: DemoAccountPreset[] = [
  {
    label: 'Admin Demo',
    username: 'admin_demo',
    password: 'Admin@Demo123',
    role: 'ADMIN',
    roleLabel: 'Quản trị viên',
    plantScopeLabel: 'Toàn hệ thống',
    nodeId: 'CENTRAL_HTMV2',
    deviceFingerprint: 'DEMO-DEV-ADMIN-01',
    roleDesc: 'Toàn quyền Kho H1 & H2, duyệt mã trùng, gắn mã mới và quản trị hệ thống',
  },
  {
    label: 'Manager H1',
    username: 'manager_h1',
    password: 'Manager@Demo123',
    role: 'MANAGER',
    roleLabel: 'Quản lý kho',
    plantScopeLabel: 'Kho H1',
    nodeId: 'LOCAL_HTMV1',
    deviceFingerprint: 'DEMO-DEV-MGR-H1',
    roleDesc: 'Quản lý Kho H1, xem Kho H2, danh mục vật tư, phân bổ xưởng, Min/Max và đơn hàng',
  },
  {
    label: 'Manager H2',
    username: 'manager_h2',
    password: 'Manager@Demo123',
    role: 'MANAGER',
    roleLabel: 'Quản lý kho',
    plantScopeLabel: 'Kho H2',
    nodeId: 'LOCAL_HTMV2',
    deviceFingerprint: 'DEMO-DEV-MGR-H2',
    roleDesc: 'Quản lý Kho H2, xem Kho H1, danh mục vật tư, phân bổ xưởng, Min/Max và đơn hàng',
  },
  {
    label: 'Staff H1',
    username: 'staff_h1',
    password: 'Staff@Demo123',
    role: 'STAFF',
    roleLabel: 'Nhân viên kho',
    plantScopeLabel: 'Kho H1',
    nodeId: 'LOCAL_HTMV1',
    deviceFingerprint: 'DEMO-DEV-STAFF-H1',
    roleDesc: 'Nhân viên Kho H1 — cập nhật tồn H1, xem Kho H2 và gắn mã vật tư mới',
  },
  {
    label: 'Staff H2',
    username: 'staff_h2',
    password: 'Staff@Demo123',
    role: 'STAFF',
    roleLabel: 'Nhân viên kho',
    plantScopeLabel: 'Kho H2',
    nodeId: 'LOCAL_HTMV2',
    deviceFingerprint: 'DEMO-DEV-STAFF-H2',
    roleDesc: 'Nhân viên Kho H2 — cập nhật tồn H2, xem Kho H1 và gắn mã vật tư mới',
  },
  {
    label: 'Engineer Demo',
    username: 'engineer_demo',
    password: 'Engineer@Demo123',
    role: 'ENGINEER',
    roleLabel: 'Kỹ sư thiết bị',
    plantScopeLabel: 'Chỉ xem H1/H2',
    nodeId: 'CENTRAL_HTMV2',
    deviceFingerprint: 'DEMO-DEV-ENG-01',
    roleDesc: 'Tạo đơn yêu cầu kỹ thuật có ngày cần và xem tồn kho H1/H2',
  },
];

const ROLE_TAG_CLASSES: Record<DemoAccountPreset['role'], string> = {
  ADMIN: 'border-[#A855F7]/40 bg-[#A855F7]/15 text-[#C084FC]',
  MANAGER: 'border-[#3B82F6]/40 bg-[#3B82F6]/15 text-[#60A5FA]',
  STAFF: 'border-[#14B8A6]/40 bg-[#14B8A6]/15 text-[#2DD4BF]',
  ENGINEER: 'border-[#6366F1]/45 bg-[#6366F1]/20 text-[#A5B4FC]',
};

export function LoginPage() {
  const navigate = useNavigate();
  const { user, login } = useAuth();
  const { pushToast } = useToast();

  const [username, setUsername] = useState('admin_demo');
  const [password, setPassword] = useState('Admin@Demo123');
  const [nodeId, setNodeId] = useState('CENTRAL_HTMV2');
  const [deviceFingerprint, setDeviceFingerprint] = useState('DEMO-DEV-ADMIN-01');
  const [submitting, setSubmitting] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  if (user) {
    return <Navigate to="/dashboard" replace />;
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);
    setSubmitting(true);
    try {
      const loggedIn = await login({
        username: username.trim(),
        password,
        device_fingerprint: deviceFingerprint || 'DEMO-DEV-ADMIN-01',
        device_name: 'PC-WMS-DEMO-01',
        node_id: nodeId,
      });
      pushToast(
        'success',
        `Đăng nhập thành công (${loggedIn.full_name || loggedIn.username})`,
        `Phạm vi kho: ${loggedIn.home_plant_code ?? 'Toàn hệ thống'}`,
      );
      navigate('/dashboard', { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        setErrorMsg(
          err.errorCode ? `[${err.errorCode}] ${err.message}` : err.message,
        );
      } else {
        setErrorMsg('Không thể kết nối máy chủ đăng nhập. Vui lòng thử lại.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  const applyPreset = (preset: DemoAccountPreset) => {
    setUsername(preset.username);
    setPassword(preset.password);
    setNodeId(preset.nodeId);
    setDeviceFingerprint(preset.deviceFingerprint);
    setErrorMsg(null);
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-[#0B1220] p-4 text-[#F1F5F9]">
      <div className="grid w-full max-w-5xl gap-5 lg:grid-cols-12">
        {/* Form đăng nhập */}
        <div className="rounded-2xl border border-[#1E2D4A] bg-[#111B2E] p-6 shadow-card lg:col-span-5">
          <div className="mb-6 flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#3B82F6] font-mono text-sm font-bold text-white">
              WMS
            </div>
            <div>
              <h1 className="text-lg font-bold text-[#F1F5F9]">
                ĐĂNG NHẬP HỆ THỐNG WMS
              </h1>
              <p className="text-xs text-[#94A3B8]">
                Quản lý Kho Vật tư H1 &amp; H2
              </p>
            </div>
          </div>

          {errorMsg && (
            <div className="mb-4 flex items-start gap-2 rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
              <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" />
              <span>{errorMsg}</span>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <Input
              id="login-username"
              label="Tên đăng nhập"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              leftIcon={<UserCheck className="h-4 w-4" />}
              placeholder="Nhập tên đăng nhập"
              required
            />

            <Input
              id="login-password"
              type="password"
              label="Mật khẩu"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              leftIcon={<Lock className="h-4 w-4" />}
              placeholder="Nhập mật khẩu tài khoản"
              required
            />

            <Button
              type="submit"
              loading={submitting}
              className="w-full"
              icon={<KeyRound className="h-4 w-4" />}
            >
              Đăng nhập hệ thống
            </Button>
          </form>
        </div>

        {/* Gợi ý 6 tài khoản Demo theo từng vai trò (lưới 2x3) */}
        <div className="flex flex-col justify-between rounded-2xl border border-[#1E2D4A] bg-[#090F1C] p-5 lg:col-span-7">
          <div>
            <h2 className="text-sm font-semibold text-[#F1F5F9]">
              6 Tài khoản Demo theo vai trò
            </h2>
            <p className="mt-1 text-xs text-[#94A3B8]">
              Bấm chọn tài khoản mẫu bên dưới để điền nhanh thông tin đăng nhập:
            </p>
            <div className="mt-4 grid grid-cols-1 gap-2.5 sm:grid-cols-2">
              {DEMO_ACCOUNTS.map((acc) => (
                <button
                  key={acc.username}
                  type="button"
                  onClick={() => applyPreset(acc)}
                  className={`flex h-full flex-col justify-between rounded-xl border p-2.5 text-left transition-colors ${
                    username === acc.username
                      ? 'border-[#3B82F6] bg-[#16223A]'
                      : 'border-[#1E2D4A] bg-[#111B2E] hover:border-[#2A3F66]'
                  }`}
                >
                  <div>
                    <div className="flex items-center justify-between gap-1.5">
                      <span className="text-xs font-semibold text-[#F1F5F9]">{acc.label}</span>
                      <code className="rounded bg-[#090F1C] px-1.5 py-0.5 font-mono text-[11px] text-[#3B82F6]">
                        {acc.username}
                      </code>
                    </div>
                    <div className="mt-1.5 flex flex-wrap items-center gap-1">
                      <span
                        className={`inline-flex items-center rounded border px-1.5 py-0.5 text-[10px] font-semibold ${ROLE_TAG_CLASSES[acc.role]}`}
                      >
                        {acc.roleLabel}
                      </span>
                      <span className="inline-flex items-center rounded border border-[#1E2D4A] bg-[#090F1C] px-1.5 py-0.5 text-[10px] text-[#94A3B8]">
                        {acc.plantScopeLabel}
                      </span>
                    </div>
                    <p className="mt-1.5 text-[11px] leading-snug text-[#94A3B8]">
                      {acc.roleDesc}
                    </p>
                  </div>
                </button>
              ))}
            </div>
          </div>

          <div className="mt-4 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3 text-[11px] text-[#94A3B8]">
            <p className="font-semibold text-[#F1F5F9]">Phạm vi phân quyền kho:</p>
            <p className="mt-1 leading-relaxed">
              • Tài khoản Kho H1 chỉ cập nhật tồn kho H1 (chỉ xem H2); Kho H2 chỉ cập nhật tồn kho H2 (chỉ xem H1).
              <br />• Nhân viên kho: cập nhật kho phụ trách và gắn mã cho vật tư mới.
              <br />• Kỹ sư thiết bị: tạo đơn yêu cầu mua vật tư có ngày cần và xem tồn kho H1/H2.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
