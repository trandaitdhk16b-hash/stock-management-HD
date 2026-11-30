/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        navy: {
          950: '#090F1C', // Sidebar navy đậm
          900: '#0B1220', // Nền chính xanh đen/navy
          850: '#111B2E', // Card / Panel chính
          800: '#16223A', // Elevated Card / Hover surface
          700: '#1E2D4A', // Viền mảnh
          600: '#2A3F66', // Viền focus / phân cách nhấn
        },
        wms: {
          text: '#F1F5F9',
          muted: '#94A3B8',
          subtle: '#64748B',
          success: '#10B981', // Hợp lệ / ONLINE
          danger: '#EF4444',  // Lỗi / Tồn âm / Vượt ngưỡng / OFFLINE nghiêm trọng
          warning: '#F59E0B', // Cảnh báo / Chờ duyệt / HOLD_ES_PENDING
          info: '#3B82F6',    // Thông tin / Chính / HTMV1
          purple: '#A855F7',  // Phân loại đặc biệt / MULTI_ROW / COLLISION
          teal: '#14B8A6',    // Phân tách trực quan HTMV2
        },
      },
      fontFamily: {
        sans: ['Inter', 'Segoe UI', 'Roboto', 'system-ui', 'sans-serif'],
        mono: ['JetBrains Mono', 'Consolas', 'ui-monospace', 'SFMono-Regular', 'monospace'],
      },
      boxShadow: {
        card: '0 4px 20px -2px rgba(4, 9, 20, 0.55)',
      },
    },
  },
  plugins: [],
};
