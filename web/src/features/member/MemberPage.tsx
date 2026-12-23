import { useDocumentTitle } from '../../shared/hooks/useDocumentTitle';

export default function MemberPage() {
  useDocumentTitle('Medlemssider');
  return (
    <>
      <h1>Medlemssider</h1>
      <p>Her kommer innhold for medlemmer og foresatte.</p>
    </>
  );
}
