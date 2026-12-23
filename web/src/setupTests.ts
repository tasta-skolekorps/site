import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

// jsdom has no layout, so it does not implement scrolling.
if (typeof window !== 'undefined') {
  window.scrollTo = () => {};
}

// Vitest globals are off, so Testing Library cannot register cleanup itself.
afterEach(cleanup);
