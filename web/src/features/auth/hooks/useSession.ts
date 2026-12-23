import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useServices } from '../../../shared/di/useServices';
import type { Session } from '../services/authService';

const sessionKey = ['session'] as const;

export function useSession() {
  const { auth } = useServices();
  const query = useQuery({
    queryKey: sessionKey,
    queryFn: () => auth.me(),
    staleTime: 60_000,
  });

  return {
    /** Undefined until the API has answered. */
    role: query.data?.role,
    isError: query.isError,
    isFetching: query.isFetching,
    retry: () => void query.refetch(),
  };
}

function useSetSession() {
  const queryClient = useQueryClient();
  return async (session: Session) => {
    // An older `me` answer must not overwrite this.
    await queryClient.cancelQueries({ queryKey: sessionKey });
    queryClient.setQueryData(sessionKey, session);
    // Nothing fetched for the previous role may stay in the cache.
    queryClient.removeQueries({
      predicate: (query) => query.queryKey[0] !== sessionKey[0],
    });
  };
}

export function useLogin() {
  const { auth } = useServices();
  const setSession = useSetSession();
  return useMutation({
    mutationFn: (password: string) => auth.login(password),
    onSuccess: setSession,
  });
}

/** `beforeSignedOut` runs first, so a guarded page is left before its guard reacts. */
export function useLogout(beforeSignedOut: () => void | Promise<void>) {
  const { auth } = useServices();
  const setSession = useSetSession();
  return useMutation({
    mutationFn: () => auth.logout(),
    onSuccess: async () => {
      await beforeSignedOut();
      await setSession({ role: 'Anonymous' });
    },
  });
}
