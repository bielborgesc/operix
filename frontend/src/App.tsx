import { MutationCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { getApiErrorStatus } from "./lib/api-error";
import { BrowserRouter, Route, Routes, Navigate } from "react-router-dom";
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
  if (!isAuthenticated) return <Navigate to="/login" replace />;
  // A signed-in user without any company (e.g. reloaded in the middle of onboarding) finishes onboarding first.
  if (companiesLoaded && userCompanies.length === 0) return <Navigate to="/login?view=onboarding" replace />;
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
      <Route path="/login" element={<LoginPage />} />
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

const App = () => (
  <QueryClientProvider client={queryClient}>
    <Sonner position="bottom-right" />
    <BrowserRouter>
      <AppProvider>
        <AppRoutes />
      </AppProvider>
    </BrowserRouter>
  </QueryClientProvider>
);

export default App;
