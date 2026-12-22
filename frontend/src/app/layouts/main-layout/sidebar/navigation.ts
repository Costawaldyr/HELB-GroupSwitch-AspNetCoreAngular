import {
  CalendarIcon,
  DownloadIcon,
  FilePlusIcon,
  HouseIcon,
  InboxIcon,
  LayersIcon,
  LayoutGridIcon,
  LinkIcon,
  LucideIconData,
  RepeatIcon,
  ScrollTextIcon,
  TagIcon,
  UploadIcon,
  UsersIcon,
} from 'lucide-angular';
import { APP_PATHS } from '../../../core/app-paths';
import { USER_ROLE, UserRole } from '../../../core/auth/auth.models';

export type BadgeKey = 'requests' | 'swaps';

export interface NavigationItem {
  label: string;
  path: string;
  icon: LucideIconData;
  allowedRoles: readonly UserRole[];
  badge?: BadgeKey;
}

export interface NavigationSection {
  title: string;
  items: readonly NavigationItem[];
}

const EVERY_ROLE = [USER_ROLE.Admin, USER_ROLE.Student] as const;
const ADMIN_ONLY = [USER_ROLE.Admin] as const;
const STUDENT_ONLY = [USER_ROLE.Student] as const;

export const NAVIGATION_SECTIONS: readonly NavigationSection[] = [
  {
    title: 'My space',
    items: [
      { label: 'Home', path: APP_PATHS.dashboard, icon: HouseIcon, allowedRoles: STUDENT_ONLY },
      { label: 'My assignments', path: APP_PATHS.myAssignments, icon: LinkIcon, allowedRoles: STUDENT_ONLY },
      { label: 'My schedule', path: APP_PATHS.mySchedule, icon: CalendarIcon, allowedRoles: STUDENT_ONLY },
      { label: 'My requests', path: APP_PATHS.myRequests, icon: InboxIcon, allowedRoles: STUDENT_ONLY },
      { label: 'New request', path: APP_PATHS.newRequest, icon: FilePlusIcon, allowedRoles: STUDENT_ONLY },
    ],
  },
  {
    title: 'Main',
    items: [
      { label: 'Dashboard', path: APP_PATHS.dashboard, icon: LayoutGridIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Requests', path: APP_PATHS.requests, icon: InboxIcon, allowedRoles: ADMIN_ONLY, badge: 'requests' },
      { label: 'Swaps', path: APP_PATHS.swaps, icon: RepeatIcon, allowedRoles: ADMIN_ONLY, badge: 'swaps' },
      { label: 'Students', path: APP_PATHS.students, icon: UsersIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Blocks & groups', path: APP_PATHS.groups, icon: LayersIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Assignments', path: APP_PATHS.assignments, icon: LinkIcon, allowedRoles: ADMIN_ONLY },
    ],
  },
  {
    title: 'Tools',
    items: [
      { label: 'Hyperplanning schedules', path: APP_PATHS.schedules, icon: CalendarIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Import log', path: APP_PATHS.importLog, icon: ScrollTextIcon, allowedRoles: ADMIN_ONLY },
      { label: 'CSV import', path: APP_PATHS.imports, icon: UploadIcon, allowedRoles: ADMIN_ONLY },
      { label: 'CSV / PDF exports', path: APP_PATHS.exports, icon: DownloadIcon, allowedRoles: ADMIN_ONLY },
      { label: 'Virtual categories', path: APP_PATHS.categories, icon: TagIcon, allowedRoles: ADMIN_ONLY },
    ],
  },
];
