import { MutationCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { getApiErrorStatus } from "./lib/api-error";
import { useEffect } from "react";
import { BrowserRouter, Route, Routes, Navigate, useLocation } from "react-router-dom";
import { Toaster as Sonner } from "@/components/ui/sonner";
import { AppProvider, useApp } from "./lib/app-context";
import { useAuthStore } from "./stores/authStore";
import { usePermissions } from "./hooks/use-permissions";
import AppLayout from "./components/AppLayout";
import LoginPage from "./pages/LoginPage";
import DashboardPage from "./pages/DashboardPage";
import OrdensPage from "./pages/OrdensPage";
import OrcamentosPage from "./pages/OrcamentosPage";
import FinanceiroPage from "./pages/FinanceiroPage";
import ClientesPage from "./pages/ClientesPage";
import ClienteDetailPage from "./pages/ClienteDetailPage";
import ConfiguracoesPage from "./pages/ConfiguracoesPage";
import EstoquePage from "./pages/EstoquePage";
import PdvPage from "./pages/PdvPage";
import NotFound from "./pages/NotFound";
import { AUTH_PATHS } from "./lib/auth-paths";
import { loginPathFor } from "./lib/redirect";
import ResetPasswordPage from "./pages/ResetPasswordPage";
import AcceptInvitePage from "./pages/AcceptInvitePage";

const queryClient: QueryClient = new QueryClient({
  mutationCache: new MutationCache({
    // 409 means someone else changed the record (or it already exists): reload what is on screen.
    // Each mutation still shows its own message through getApiErrorMessage.
    onError: (error) => {
      if (getApiErrorStatus(error) === 409) queryClient.invalidateQueries();
    },
  }),
});

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const { userCompanies, companiesLoaded } = useApp();
  const location = useLocation();
  // Also covers an expired session: the interceptor clears the store and this sends the user to sign in.
  if (!isAuthenticated) return <Navigate to={loginPathFor(`${location.pathname}${location.search}`)} replace />;
  // A signed-in user without any company (e.g. reloaded in the middle of onboarding) finishes onboarding first.
  if (companiesLoaded && userCompanies.length === 0) return <Navigate to={AUTH_PATHS.onboarding} replace />;
  return <>{children}</>;
}

function RequirePermission({ allowed, children }: { allowed: boolean; children: React.ReactNode }) {
  if (!allowed) return <Navigate to="/dashboard" replace />;
  return <>{children}</>;
}

function AppRoutes() {
  const { canViewQuotes, canViewFinancial, canViewClients, canUseProducts } = usePermissions();

  return (
    <Routes>
      <Route path="/" element={<Navigate to="/dashboard" replace />} />
      <Route path={AUTH_PATHS.login} element={<LoginPage view="login" />} />
      <Route path={AUTH_PATHS.register} element={<LoginPage view="register" />} />
      <Route path={AUTH_PATHS.forgot} element={<LoginPage view="forgot" />} />
      <Route path={AUTH_PATHS.onboarding} element={<LoginPage view="onboarding" />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />
      <Route path="/invite" element={<AcceptInvitePage />} />
      <Route
        element={
          <ProtectedRoute>
            <AppLayout />
          </ProtectedRoute>
        }
      >
        <Route path="/dashboard" element={<DashboardPage />} />
        <Route path="/ordens" element={<OrdensPage />} />
        <Route path="/orcamentos" element={<RequirePermission allowed={canViewQuotes}><OrcamentosPage /></RequirePermission>} />
        <Route path="/financeiro" element={<RequirePermission allowed={canViewFinancial}><FinanceiroPage /></RequirePermission>} />
        <Route path="/clientes" element={<RequirePermission allowed={canViewClients}><ClientesPage /></RequirePermission>} />
        <Route path="/clientes/:id" element={<RequirePermission allowed={canViewClients}><ClienteDetailPage /></RequirePermission>} />
        <Route path="/estoque" element={<RequirePermission allowed={canUseProducts}><EstoquePage /></RequirePermission>} />
        <Route path="/pdv" element={<RequirePermission allowed={canUseProducts}><PdvPage /></RequirePermission>} />
        <Route path="/configuracoes" element={<ConfiguracoesPage />} />
      </Route>
      <Route path="*" element={<NotFound />} />
    </Routes>
  );
}

/** Waits for the refresh cookie check before showing any page, so a reload never flashes the login. */
function SessionGate({ children }: { children: React.ReactNode }) {
  const sessionChecked = useAuthStore((s) => s.sessionChecked);
  const restoreSession = useAuthStore((s) => s.restoreSession);

  useEffect(() => {
    if (!sessionChecked) void restoreSession();
  }, [sessionChecked, restoreSession]);

  if (!sessionChecked) {
    return (
      <div className="flex min-h-screen items-center justify-center" role="status" aria-label="Carregando">
        <span className="text-2xl font-bold tracking-tight text-foreground/80 animate-pulse motion-reduce:animate-none">
          Oper<span className="text-accent">ix</span>
        </span>
      </div>
    );
  }
  return <>{children}</>;
}

const App = () => (
  <QueryClientProvider client={queryClient}>
    <Sonner position="bottom-right" />
    <BrowserRouter>
      <SessionGate>
        <AppProvider>
          <AppRoutes />
        </AppProvider>
      </SessionGate>
    </BrowserRouter>
  </QueryClientProvider>
);

export default App;
