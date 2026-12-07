import vue from "@vitejs/plugin-vue";
import { defineConfig, loadEnv } from "vite";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const basePath = env.VITE_APP_BASE_PATH ?? "/admin/";
  const proxyTarget = env.VITE_DEV_PROXY_TARGET ?? "http://127.0.0.1:5018";
  const realtimeProxyTarget = env.VITE_REALTIME_PROXY_TARGET ?? "http://127.0.0.1:5035";

  return {
    base: basePath,
    plugins: [vue()],
    server: {
      proxy: {
        "/api": {
          target: proxyTarget,
          changeOrigin: true,
          secure: false
        },
        "/hubs": {
          target: realtimeProxyTarget,
          changeOrigin: true,
          secure: false,
          ws: true
        }
      }
    }
  };
});
