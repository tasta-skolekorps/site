import { useEffect, useRef, type ReactNode } from 'react';
import { Link, useLocation } from 'react-router';
import cornet from '../../assets/cornet.png';

export function Layout({
  nav,
  notice,
  children,
}: {
  nav: ReactNode;
  notice?: ReactNode;
  children: ReactNode;
}) {
  const { pathname } = useLocation();
  const main = useRef<HTMLElement>(null);
  const previousPath = useRef(pathname);

  // Tells keyboard and screen reader users that the page changed.
  useEffect(() => {
    if (previousPath.current !== pathname) {
      previousPath.current = pathname;
      main.current?.focus();
    }
  }, [pathname]);

  return (
    <>
      <a className="skip-link" href="#innhold">
        Hopp til innholdet
      </a>
      <header className="header">
        <div className="container header-content">
          <Link to="/" className="brand">
            <img src={cornet} width="65" height="27" alt="" />
            Tasta skolekorps
          </Link>
          <nav aria-label="Hovedmeny">
            <ul className="menu">{nav}</ul>
          </nav>
        </div>
      </header>
      {notice}
      <main id="innhold" ref={main} tabIndex={-1} className="container">
        {children}
      </main>
      <footer className="footer">
        <div className="container">
          Tasta skolekorps · Stavanger · Stiftet 1950
        </div>
      </footer>
    </>
  );
}
