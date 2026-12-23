import { useDocumentTitle } from '../hooks/useDocumentTitle';

// Typically a page chunk that could not be downloaded, for instance after a new deploy.
export function RouteError() {
  useDocumentTitle('Noe gikk galt');
  return (
    <>
      <h1>Noe gikk galt</h1>
      <p>Siden kunne ikke vises.</p>
      <button
        type="button"
        className="button"
        onClick={() => window.location.reload()}
      >
        Last inn på nytt
      </button>
    </>
  );
}
