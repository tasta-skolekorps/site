import type { Role } from './services/authService';

const rank: Record<Role, number> = { Anonymous: 0, Member: 1, Admin: 2 };

export function hasRole(role: Role | undefined, required: Role) {
  return rank[role ?? 'Anonymous'] >= rank[required];
}
