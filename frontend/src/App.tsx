import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { BrowserRouter, Route, Routes, Navigate } from "react-router-dom";
import { Toaster as Sonner } from "@/components/ui/sonner";
import { TooltipProvider } from "@/components/ui/tooltip";
import { AppProvider } from "./lib/app-context";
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

const queryClient = new QueryClient();

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  if (!isAuthenticated) return <Navigate to="/login" replace />;
  return <>{children}</>;
}

function RequirePermission({ allowed, children }: { allowed: boolean; children: React.ReactNode }) {
  if (!allowed) return <Navigate to="/dashboard" replace />;
  return <>{children}</>;
}

function AppRoutes() {
  const { canViewQuotes, canViewFinancial, canViewClients } = usePermissions();

  return (
    <Routes>
      <Route path="/" element={<Navigate to="/dashboard" replace />} />
      <Route path="/login" element={<LoginPage />} />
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
        <Route path="/estoque" element={<EstoquePage />} />
        <Route path="/pdv" element={<PdvPage />} />
        <Route path="/configuracoes" element={<ConfiguracoesPage />} />
      </Route>
      <Route path="*" element={<NotFound />} />
    </Routes>
  );
}

const App = () => (
  <QueryClientProvider client={queryClient}>
    <TooltipProvider>
      <Sonner position="bottom-right" />
      <BrowserRouter>
        <AppProvider>
          <AppRoutes />
        </AppProvider>
      </BrowserRouter>
    </TooltipProvider>
  </QueryClientProvider>
);

export default App;
