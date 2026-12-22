import { MutationCache, QueryClient } from '@tanstack/react-query';
import { getApiErrorStatus } from './api-error';
import { useAuthStore } from '@/stores/authStore';

export const queryClient: QueryClient = new QueryClient({
  mutationCache: new MutationCache({
    // 409 means someone else changed the record (or it already exists): reload what is on screen.
    // Each mutation still shows its own message through getApiErrorMessage.
    onError: (error) => {
      if (getApiErrorStatus(error) === 409) queryClient.invalidateQueries();
    },
  }),
});

// When the session ends (logout or expired refresh), drop every cached response,
// so the next person on this device never sees the previous account's data.
useAuthStore.subscribe((state, previous) => {
  if (previous.isAuthenticated && !state.isAuthenticated) queryClient.clear();
});
