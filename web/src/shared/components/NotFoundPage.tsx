import { Link } from 'react-router';
import { useDocumentTitle } from '../hooks/useDocumentTitle';

export function NotFoundPage() {
  useDocumentTitle('Siden finnes ikke');
  return (
    <>
      <h1>Siden finnes ikke</h1>
      <p>
        <Link to="/">Gå til forsiden</Link>
      </p>
    </>
  );
}
