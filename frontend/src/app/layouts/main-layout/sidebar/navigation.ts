import {
  CalendarIcon,
  DownloadIcon,
  InboxIcon,
  LayersIcon,
  LayoutGridIcon,
  LinkIcon,
  LucideIconData,
  RepeatIcon,
  TagIcon,
  UploadIcon,
  UsersIcon,
} from 'lucide-angular';
import { APP_PATHS } from '../../../core/app-paths';
import { USER_ROLE, UserRole } from '../../../core/auth/auth.models';

export interface NavigationItem {
  label: string;
  path: string;
  icon: LucideIconData;
  allowedRoles: readonly UserRole[];
}

export interface NavigationSection {
  title: string;
  items: readonly NavigationItem[];
}

const EVERY_ROLE = [USER_ROLE.Admin, USER_ROLE.Student] as const;
const ADMIN_ONLY = [USER_ROLE.Admin] as const;

export const NAVIGATION_SECTIONS: readonly NavigationSection[] = [
  {
    title: 'Principal',
    items: [
      { label: 'Tableau de bord', path: APP_PATHS.dashboard, icon: LayoutGridIcon, allowedRoles: EVERY_ROLE },
      { label: 'Demandes', path: APP_PATHS.requests, icon: InboxIcon, allowedRoles: EVERY_ROLE },
      { label: 'Échanges', path: APP_PATHS.swaps, icon: RepeatIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Étudiants', path: APP_PATHS.students, icon: UsersIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Blocs & groupes', path: APP_PATHS.groups, icon: LayersIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Affectations', path: APP_PATHS.assignments, icon: LinkIcon, allowedRoles: ADMIN_ONLY },
    ],
  },
  {
    title: 'Outils',
    items: [
      { label: 'Horaires Hyperplanning', path: APP_PATHS.schedules, icon: CalendarIcon, allowedRoles: EVERY_ROLE },
      { label: 'Import CSV', path: APP_PATHS.imports, icon: UploadIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Exports CSV / PDF', path: APP_PATHS.exports, icon: DownloadIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Catégories virtuelles', path: APP_PATHS.categories, icon: TagIcon, allowedRoles: ADMIN_ONLY },
    ],
  },
];
