import { render, screen } from '@testing-library/react';
import { expect, test } from 'vitest';
import App from './App.tsx';

test('viser korpsets navn som hovedoverskrift', () => {
  render(<App />);

  expect(
    screen.getByRole('heading', { level: 1, name: 'Tasta skolekorps' }),
  ).toBeInTheDocument();
});
