import { Navigate, Outlet, useLocation } from 'react-router';
import { useDocumentTitle } from '../../../shared/hooks/useDocumentTitle';
import { useSession } from '../hooks/useSession';
import { hasRole } from '../roles';
import type { Role } from '../services/authService';

function Forbidden() {
  useDocumentTitle('Ingen tilgang');
  return (
    <>
      <h1>Ingen tilgang</h1>
      <p>Denne siden krever administratorpassordet.</p>
    </>
  );
}

// For user experience only: the API enforces access.
export function RequireRole({ role }: { role: Exclude<Role, 'Anonymous'> }) {
  const session = useSession();
  const { pathname, search, hash } = useLocation();

  if (session.role === undefined) {
    // The layout explains the error. Nobody is sent to login while the role is unknown.
    return <p>{session.isError ? 'Siden kan ikke vises nå.' : 'Laster…'}</p>;
  }

  if (session.role === 'Anonymous') {
    return (
      <Navigate
        to="/logg-inn"
        replace
        state={{ from: pathname + search + hash }}
      />
    );
  }

  return hasRole(session.role, role) ? <Outlet /> : <Forbidden />;
}
