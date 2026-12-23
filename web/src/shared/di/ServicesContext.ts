import { createContext } from 'react';
import type { Services } from '../services/createServices';

export const ServicesContext = createContext<Services | null>(null);
