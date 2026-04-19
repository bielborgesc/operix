import axios from 'axios';

const BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5000';

const api = axios.create({
  baseURL: BASE_URL,
  headers: { 'Content-Type': 'application/json' },
});

// Injected at startup by the stores to avoid circular import at module-init time
let getAccessToken: () => string | null = () => null;
let getRefreshToken: () => string | null = () => null;
let getCompanyId: () => string | null = () => null;
let onTokensRefreshed: (access: string, refresh: string) => void = () => {};
let onLogout: () => void = () => {};

export function configureInterceptors(opts: {
  getAccessToken: () => string | null;
  getRefreshToken: () => string | null;
  getCompanyId: () => string | null;
  onTokensRefreshed: (access: string, refresh: string) => void;
  onLogout: () => void;
}) {
  getAccessToken = opts.getAccessToken;
  getRefreshToken = opts.getRefreshToken;
  getCompanyId = opts.getCompanyId;
  onTokensRefreshed = opts.onTokensRefreshed;
  onLogout = opts.onLogout;
}

api.interceptors.request.use((config) => {
  const token = getAccessToken();
  const companyId = getCompanyId();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  if (companyId) config.headers['X-Company-Id'] = companyId;
  return config;
});

let isRefreshing = false;
let failedQueue: Array<{ resolve: (v: string) => void; reject: (e: unknown) => void }> = [];

function processQueue(error: unknown, token: string | null) {
  failedQueue.forEach((p) => (error ? p.reject(error) : p.resolve(token!)));
  failedQueue = [];
}

api.interceptors.response.use(
  (res) => res,
  async (error) => {
    const original = error.config;
    if (error.response?.status !== 401 || original._retry) return Promise.reject(error);

    if (isRefreshing) {
      return new Promise<string>((resolve, reject) => {
        failedQueue.push({ resolve, reject });
      }).then((token) => {
        original.headers.Authorization = `Bearer ${token}`;
        return api(original);
      });
    }

    original._retry = true;
    isRefreshing = true;

    try {
      const refreshToken = getRefreshToken();
      const res = await axios.post(`${BASE_URL}/api/auth/refresh`, { refreshToken });
      const { accessToken, refreshToken: newRefresh } = res.data.data;
      onTokensRefreshed(accessToken, newRefresh);
      processQueue(null, accessToken);
      original.headers.Authorization = `Bearer ${accessToken}`;
      return api(original);
    } catch (err) {
      processQueue(err, null);
      onLogout();
      window.location.href = '/login';
      return Promise.reject(err);
    } finally {
      isRefreshing = false;
    }
  },
);

export default api;
