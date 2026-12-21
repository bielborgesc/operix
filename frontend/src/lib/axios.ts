import axios from 'axios';

export const API_BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5239';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: { 'Content-Type': 'application/json' },
  withCredentials: true, // send HttpOnly refresh token cookie on every request
});

let getAccessToken: () => string | null = () => null;
let getCompanyId: () => string | null = () => null;
let onAccessTokenRefreshed: (token: string) => void = () => {};
let onLogout: () => void = () => {};

export function configureInterceptors(opts: {
  getAccessToken: () => string | null;
  getCompanyId: () => string | null;
  onAccessTokenRefreshed: (token: string) => void;
  onLogout: () => void;
}) {
  getAccessToken = opts.getAccessToken;
  getCompanyId = opts.getCompanyId;
  onAccessTokenRefreshed = opts.onAccessTokenRefreshed;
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
    // Auth endpoints answer 401 for wrong credentials; that is not an expired session.
    const isAuthCall = typeof original?.url === 'string' && original.url.startsWith('/api/auth/');
    if (error.response?.status !== 401 || original._retry || isAuthCall) return Promise.reject(error);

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
      // Cookie is sent automatically via withCredentials
      const res = await axios.post(
        `${API_BASE_URL}/api/auth/refresh`,
        null,
        { withCredentials: true },
      );
      const newToken = res.data.data.accessToken;
      onAccessTokenRefreshed(newToken);
      processQueue(null, newToken);
      original.headers.Authorization = `Bearer ${newToken}`;
      return api(original);
    } catch (err) {
      processQueue(err, null);
      // Clearing the session is enough: the protected routes send the user to the login page.
      onLogout();
      return Promise.reject(err);
    } finally {
      isRefreshing = false;
    }
  },
);

export default api;
