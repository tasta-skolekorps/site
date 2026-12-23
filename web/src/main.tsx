import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { createBrowserRouter } from 'react-router';
import App from './App.tsx';
import { createQueryClient } from './createQueryClient';
import './index.css';
import { routes } from './routes';
import { createServices } from './shared/services/createServices';

const services = createServices({
  baseUrl: import.meta.env.VITE_API_BASE_URL ?? '',
});
const queryClient = createQueryClient();
const router = createBrowserRouter(routes);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App services={services} queryClient={queryClient} router={router} />
  </StrictMode>,
);
