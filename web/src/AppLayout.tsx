import { NavLink, Outlet, ScrollRestoration, useNavigate } from 'react-router';
import { useLogout, useSession } from './features/auth/hooks/useSession';
import { hasRole } from './features/auth/roles';
import { Layout } from './shared/components/Layout';

export function AppLayout() {
  const session = useSession();
  const navigate = useNavigate();
  const logout = useLogout(() => navigate('/'));
  const loggedIn = hasRole(session.role, 'Member');

  const nav = (
    <>
      <li>
        <NavLink to="/" end>
          Hjem
        </NavLink>
      </li>
      {loggedIn && (
        <li>
          <NavLink to="/medlem">Medlemssider</NavLink>
        </li>
      )}
      {hasRole(session.role, 'Admin') && (
        <li>
          <NavLink to="/admin">Administrasjon</NavLink>
        </li>
      )}
      <li>
        {loggedIn ? (
          <button
            type="button"
            onClick={() => {
              if (!logout.isPending) logout.mutate();
            }}
          >
            Logg ut
          </button>
        ) : (
          <NavLink to="/logg-inn">Logg inn</NavLink>
        )}
      </li>
    </>
  );

  const notice = (
    <>
      {session.isError && (
        <div className="notice" role="alert">
          <div className="container">
            <p>Vi får ikke kontakt med serveren. Innlogging virker ikke nå.</p>
            <button
              type="button"
              className="button"
              onClick={session.retry}
              disabled={session.isFetching}
            >
              Prøv igjen
            </button>
          </div>
        </div>
      )}
      {logout.isError && (
        <div className="notice" role="alert">
          <div className="container">
            <p>Du ble ikke logget ut. Prøv igjen.</p>
          </div>
        </div>
      )}
    </>
  );

  return (
    <Layout nav={nav} notice={notice}>
      <Outlet />
      <ScrollRestoration />
    </Layout>
  );
}
