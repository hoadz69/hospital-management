import vue from "@vitejs/plugin-vue";
import { defineConfig, loadEnv } from "vite";

// Cấu hình Vite dev cho Owner Admin.
// Khi dev/smoke local, FE có thể gọi same-origin /api/* -> Vite forward sang
// VITE_DEV_PROXY_TARGET (mặc định http://127.0.0.1:5018, cổng API Gateway).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const basePath = env.VITE_APP_BASE_PATH ?? "/management/";
  const proxyTarget = env.VITE_DEV_PROXY_TARGET ?? "http://127.0.0.1:5018";

  return {
    base: basePath,
    plugins: [vue()],
    server: {
      proxy: {
        "/api": {
          target: proxyTarget,
          changeOrigin: true,
          secure: false
        }
      }
    }
  };
});
