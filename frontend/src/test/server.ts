import { setupServer } from 'msw/node';
import { http, HttpResponse } from 'msw';

const BASE = 'http://localhost:5239';

export const handlers = [
  http.post(`${BASE}/api/auth/login`, () =>
    HttpResponse.json({
      success: true,
      data: {
        userId: 'user-1',
        userName: 'João Silva',
        userEmail: 'joao@example.com',
        accessToken: 'token-abc',
      },
    })
  ),

  http.post(`${BASE}/api/auth/register`, () =>
    HttpResponse.json({
      success: true,
      data: {
        userId: 'user-2',
        userName: 'Maria',
        userEmail: 'maria@example.com',
        accessToken: 'token-xyz',
      },
    })
  ),

  http.post(`${BASE}/api/auth/forgot-password`, () =>
    HttpResponse.json({ success: true, message: 'E-mail enviado.' })
  ),

  http.post(`${BASE}/api/auth/reset-password`, () =>
    HttpResponse.json({ success: true, message: 'Senha alterada.' })
  ),

  http.get(`${BASE}/api/companies`, () =>
    HttpResponse.json({
      success: true,
      data: [
        {
          company: { id: 'co-1', name: 'Assistência do João', segment: 'Assistência técnica', phone: '11999999999', createdAt: '2026-01-01T00:00:00Z' },
          role: 'Owner',
        },
      ],
    })
  ),

  http.get(`${BASE}/api/service-orders`, () =>
    HttpResponse.json({
      success: true,
      data: {
        items: [
          {
            id: 'os-1',
            number: 'OS-001',
            clientName: 'Cliente A',
            clientId: 'cl-1',
            description: 'Troca de tela',
            status: 'Open',
            assignedToName: 'Técnico',
            assignedToId: 'user-1',
            createdAt: '2026-04-01T00:00:00Z',
            totalValue: 350,
            discountAmount: 50,
            items: [],
            parts: [],
            services: [],
            statusHistory: [],
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 20,
        totalPages: 1,
      },
    })
  ),

  http.get(`${BASE}/api/clients/:id`, () =>
    HttpResponse.json({
      success: true,
      data: {
        id: 'cl-1', name: 'João Silva', type: 'Individual',
        document: '529.982.247-25', phone: '11999999999', email: 'joao@email.com',
        address: { zipCode: '01001000', street: 'Praça da Sé', number: '1', city: 'São Paulo', state: 'SP' },
        notes: null,
        createdAt: '2026-01-01T00:00:00Z',
      },
    })
  ),

  http.put(`${BASE}/api/clients/:id`, () =>
    HttpResponse.json({
      success: true,
      data: {
        id: 'cl-1', name: 'João Silva Editado', type: 'Individual',
        phone: '11888888888', email: 'joao@email.com',
        createdAt: '2026-01-01T00:00:00Z',
      },
    })
  ),

  http.get(`${BASE}/api/clients`, () =>
    HttpResponse.json({
      success: true,
      data: {
        items: [
          {
            id: 'cl-1', name: 'João Silva', type: 'Individual',
            document: '529.982.247-25', phone: '11999999999', email: 'joao@email.com',
            address: { zipCode: '01001000', street: 'Praça da Sé', number: '1', city: 'São Paulo', state: 'SP' },
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
        totalCount: 1, page: 1, pageSize: 20, totalPages: 1,
      },
    })
  ),

  http.get(`${BASE}/api/financial/summary`, () =>
    HttpResponse.json({
      success: true,
      data: { openAmount: 0, receivedAmount: 0, overdueAmount: 0 },
    })
  ),

  http.get(`${BASE}/api/financial`, () =>
    HttpResponse.json({
      success: true,
      data: { items: [], totalCount: 0, page: 1, pageSize: 30, totalPages: 1 },
    })
  ),

  http.get(`${BASE}/api/dashboard`, () =>
    HttpResponse.json({
      success: true,
      data: {
        openOrders: 3, completedThisMonth: 2,
        receivedThisMonth: 1500, paidThisMonth: 800,
        pendingReceivable: 500, pendingPayable: 200,
        recentOrders: [], cashFlowMonthly: [],
      },
    })
  ),

  http.get(`${BASE}/api/quotes`, () =>
    HttpResponse.json({
      success: true,
      data: {
        items: [
          {
            id: 'qt-1',
            number: 'ORC-001',
            clientName: 'Cliente B',
            clientId: 'cl-2',
            description: 'Orçamento de manutenção',
            status: 'Draft',
            subtotal: 500,
            discount: 0,
            discountType: 'Percentage',
            total: 500,
            validUntil: '2026-05-01T00:00:00Z',
            responsibleName: 'João',
            responsibleId: 'user-1',
            createdAt: '2026-04-01T00:00:00Z',
            items: [],
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 20,
        totalPages: 1,
      },
    })
  ),
];

export const server = setupServer(...handlers);
