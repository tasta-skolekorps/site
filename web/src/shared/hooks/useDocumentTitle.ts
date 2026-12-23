import { useEffect } from 'react';

export function useDocumentTitle(title?: string) {
  useEffect(() => {
    document.title = title ? `${title} – Tasta skolekorps` : 'Tasta skolekorps';
  }, [title]);
}
