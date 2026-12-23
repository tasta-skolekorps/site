import { useDocumentTitle } from '../../shared/hooks/useDocumentTitle';

export default function AdminPage() {
  useDocumentTitle('Administrasjon');
  return (
    <>
      <h1>Administrasjon</h1>
      <p>Her kommer verktøy for styret.</p>
    </>
  );
}
