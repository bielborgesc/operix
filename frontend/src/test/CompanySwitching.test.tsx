import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, act } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import { server } from './server';
import ClientesPage from '@/pages/ClientesPage';
import DashboardPage from '@/pages/DashboardPage';
import OrcamentosPage from '@/pages/OrcamentosPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import type { Company, CompanyRole } from '@/types';

const BASE = 'http://localhost:5239';

function makeCompany(id: string, name: string): Company & { role: CompanyRole } {
  return { id, name, segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z', role: 'Owner' };
}

function renderPage(Page: React.ComponentType, companyId: string) {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useCompanyStore.setState({ company: makeCompany(companyId, `Empresa ${companyId}`), companyId });
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@test.com', accessToken: 'token', isAuthenticated: true });
  return {
    qc,
    ...render(
      <MemoryRouter>
        <QueryClientProvider client={qc}>
          <Page />
        </QueryClientProvider>
      </MemoryRouter>
    ),
  };
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

describe('Bug 2 — troca de empresa recarrega dados', () => {
  it('ClientesPage re-busca dados ao trocar de empresa', async () => {
    const requestsForCompany: string[] = [];

    server.use(
      http.get(`${BASE}/api/clients`, ({ request }) => {
        requestsForCompany.push(request.headers.get('X-Company-Id') ?? 'none');
        return HttpResponse.json({
          success: true,
          data: { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 1 },
        });
      })
    );

    renderPage(ClientesPage, 'co-aaa');
    await waitFor(() => expect(requestsForCompany.length).toBeGreaterThanOrEqual(1));
    expect(requestsForCompany[0]).toBe('co-aaa');

    act(() => {
      useCompanyStore.setState({
        company: makeCompany('co-bbb', 'Empresa B'),
        companyId: 'co-bbb',
      });
    });

    await waitFor(() => expect(requestsForCompany.length).toBeGreaterThanOrEqual(2));
    expect(requestsForCompany[requestsForCompany.length - 1]).toBe('co-bbb');
  });

  it('DashboardPage re-busca dados ao trocar de empresa', async () => {
    const requestCount = { n: 0 };

    server.use(
      http.get(`${BASE}/api/dashboard`, () => {
        requestCount.n++;
        return HttpResponse.json({
          success: true,
          data: {
            openOrders: requestCount.n, completedThisMonth: 0,
            receivedThisMonth: 0, paidThisMonth: 0,
            pendingReceivable: 0, pendingPayable: 0,
            recentOrders: [], cashFlowMonthly: [],
          },
        });
      })
    );

    renderPage(DashboardPage, 'co-1');
    await waitFor(() => expect(requestCount.n).toBeGreaterThanOrEqual(1));
    const firstCount = requestCount.n;

    act(() => {
      useCompanyStore.setState({
        company: makeCompany('co-2', 'Empresa 2'),
        companyId: 'co-2',
      });
    });

    await waitFor(() => expect(requestCount.n).toBeGreaterThan(firstCount));
  });

  it('OrcamentosPage re-busca dados ao trocar de empresa', async () => {
    const headers: string[] = [];

    server.use(
      http.get(`${BASE}/api/quotes`, ({ request }) => {
        headers.push(request.headers.get('X-Company-Id') ?? 'none');
        return HttpResponse.json({
          success: true,
          data: { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 1 },
        });
      })
    );

    renderPage(OrcamentosPage, 'co-x');
    await waitFor(() => expect(headers.length).toBeGreaterThanOrEqual(1));

    act(() => {
      useCompanyStore.setState({
        company: makeCompany('co-y', 'Empresa Y'),
        companyId: 'co-y',
      });
    });

    await waitFor(() => expect(headers.length).toBeGreaterThanOrEqual(2));
  });
});

describe('Bug 2 — header X-Company-Id correto por empresa', () => {
  it('primeira requisição usa o companyId configurado no store', async () => {
    const capturedHeader: string[] = [];

    server.use(
      http.get(`${BASE}/api/clients`, ({ request }) => {
        capturedHeader.push(request.headers.get('X-Company-Id') ?? 'missing');
        return HttpResponse.json({
          success: true,
          data: { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 1 },
        });
      })
    );

    renderPage(ClientesPage, 'empresa-xyz-123');
    await waitFor(() => expect(capturedHeader.length).toBeGreaterThanOrEqual(1));

    expect(capturedHeader[0]).toBe('empresa-xyz-123');
  });
});
