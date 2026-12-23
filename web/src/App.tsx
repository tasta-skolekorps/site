import { useEffect, useState } from 'react';

export default function App() {
  // SPIKE #36: temporary API call, removed before merge.
  const [api, setApi] = useState('');
  useEffect(() => {
    fetch(`${import.meta.env.VITE_API_BASE_URL ?? ''}/api/spike/storage`)
      .then((response) => response.json())
      .then(setApi, () => setApi('api failed'));
  }, []);

  return (
    <main>
      <h1>Tasta skolekorps</h1>
      <p>Ny nettside er under arbeid.</p>
      <p data-testid="api">{api}</p>
    </main>
  );
}
