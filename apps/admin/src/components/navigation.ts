import { NotebookPen, ShieldCheck, Users, type LucideIcon } from 'lucide-react';

export interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
  /** Hidden unless the user's role grants it. */
  permission: string;
}

/** The navigation. A new feature adds one line here. */
export const navigation: NavItem[] = [
  { to: '/notes', label: 'Notes', icon: NotebookPen, permission: 'notes.read' },
  { to: '/users', label: 'Users', icon: Users, permission: 'users.read' },
  { to: '/roles', label: 'Roles', icon: ShieldCheck, permission: 'roles.read' },
];

/** The first screen the user's role can open, or null when it opens none. */
export function homeFor(permissions: readonly string[] | undefined): string | null {
  return navigation.find((item) => permissions?.includes(item.permission))?.to ?? null;
}
