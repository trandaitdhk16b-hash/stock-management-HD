const TOKEN_STORAGE_KEY = 'wms_demo_access_token';
const DEVICE_FINGERPRINT_KEY = 'wms_demo_device_fp';

export class ApiError extends Error {
  status: number;
  errorCode?: string;
  details?: unknown;

  constructor(status: number, message: string, errorCode?: string, details?: unknown) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.errorCode = errorCode;
    this.details = details;
  }
}

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function setStoredToken(token: string | null): void {
  if (token) {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
  } else {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
  }
}

export function getDeviceFingerprint(): string {
  const existing = localStorage.getItem(DEVICE_FINGERPRINT_KEY);
  if (existing) return existing;
  const generated = `PC-DEMO-${Math.random().toString(36).slice(2, 8).toUpperCase()}`;
  localStorage.setItem(DEVICE_FINGERPRINT_KEY, generated);
  return generated;
}

async function parseApiError(response: Response): Promise<ApiError> {
  const contentType = response.headers.get('content-type') || '';
  let payload: unknown = null;
  if (contentType.includes('application/json')) {
    payload = await response.json().catch(() => null);
  } else {
    const text = await response.text().catch(() => '');
    payload = text ? { message: text } : null;
  }

  const errObj = (payload && typeof payload === 'object' ? payload : {}) as Record<string, unknown>;
  const errorCode =
    typeof errObj.error_code === 'string'
      ? errObj.error_code
      : typeof errObj.code === 'string'
        ? errObj.code
        : undefined;
  const message =
    (typeof errObj.message === 'string' && errObj.message) ||
    (typeof errObj.detail === 'string' && errObj.detail) ||
    (typeof errObj.title === 'string' && errObj.title) ||
    `HTTP ${response.status}`;

  return new ApiError(response.status, message, errorCode, payload);
}

function buildAuthHeaders(init: RequestInit): Headers {
  const headers = new Headers(init.headers);
  const token = getStoredToken();
  if (token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${token}`);
  }
  if (!(init.body instanceof FormData) && init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  return headers;
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = buildAuthHeaders(init);
  if (!headers.has('Accept')) {
    headers.set('Accept', 'application/json');
  }

  let response: Response;
  try {
    response = await fetch(path, { ...init, headers });
  } catch (err) {
    const msg =
      err instanceof Error
        ? `Không kết nối được Backend API (/api/v1): ${err.message}`
        : 'Không kết nối được Backend API (/api/v1).';
    throw new ApiError(0, msg, 'NETWORK_UNREACHABLE');
  }

  if (!response.ok) {
    throw await parseApiError(response);
  }

  const contentType = response.headers.get('content-type') || '';
  if (contentType.includes('application/json')) {
    return (await response.json()) as T;
  }
  const text = await response.text().catch(() => '');
  return (text ? { message: text } : {}) as T;
}

export function extractFilenameFromDisposition(
  headerValue: string | null,
  fallbackName: string,
): string {
  if (!headerValue) return fallbackName;
  const utf8Match = /filename\*=UTF-8''([^;\n]+)/i.exec(headerValue);
  if (utf8Match?.[1]) {
    try {
      return decodeURIComponent(utf8Match[1].trim().replace(/^"|"$/g, ''));
    } catch {
      return utf8Match[1].trim().replace(/^"|"$/g, '');
    }
  }
  const simpleMatch = /filename="?([^";\n]+)"?/i.exec(headerValue);
  if (simpleMatch?.[1]) {
    return simpleMatch[1].trim();
  }
  return fallbackName;
}

export async function apiDownload(
  path: string,
  fallbackFilename: string,
  init: RequestInit = {},
): Promise<{ blob: Blob; filename: string }> {
  const headers = buildAuthHeaders(init);
  let response: Response;
  try {
    response = await fetch(path, { ...init, headers });
  } catch (err) {
    const msg =
      err instanceof Error
        ? `Không kết nối được Backend API (/api/v1): ${err.message}`
        : 'Không kết nối được Backend API (/api/v1).';
    throw new ApiError(0, msg, 'NETWORK_UNREACHABLE');
  }

  if (!response.ok) {
    throw await parseApiError(response);
  }

  const blob = await response.blob();
  const filename = extractFilenameFromDisposition(
    response.headers.get('content-disposition'),
    fallbackFilename,
  );
  return { blob, filename };
}

export function triggerBlobDownload(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  a.remove();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}
