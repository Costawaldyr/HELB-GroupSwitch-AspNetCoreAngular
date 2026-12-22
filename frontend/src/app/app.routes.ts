import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth/auth.guard';
import { guestGuard } from './core/auth/guest.guard';
import { AccountsPage } from './features/admins/accounts-page/accounts-page';
import { AssignmentsPage } from './features/assignments/assignments-page/assignments-page';
import { authRoutes } from './features/auth/auth.routes';
import { Dashboard } from './features/dashboard/dashboard';
import { CategoriesPage } from './features/categories/categories-page/categories-page';
import { ExportsPage } from './features/exports/exports-page/exports-page';
import { GroupsPage } from './features/groups/groups-page/groups-page';
import { ImportJournal } from './features/imports/import-journal/import-journal';
import { ImportsPage } from './features/imports/imports-page/imports-page';
import { RequestDetail } from './features/requests/request-detail/request-detail';
import { RequestsPage } from './features/requests/requests-page/requests-page';
import { MyAssignments } from './features/student-area/my-assignments/my-assignments';
import { MyRequests } from './features/student-area/my-requests/my-requests';
import { MySchedule } from './features/student-area/my-schedule/my-schedule';
import { NewRequest } from './features/student-area/new-request/new-request';
import { SwapsPage } from './features/swaps/swaps-page/swaps-page';
import { Forbidden } from './features/system/forbidden/forbidden';
import { Settings } from './features/system/settings/settings';
import { Hyperplanning } from './features/hyperplanning/hyperplanning';
import { StudentDetail } from './features/students/student-detail/student-detail';
import { StudentsList } from './features/students/students-list/students-list';
import { AuthLayout } from './layouts/auth-layout/auth-layout';
import { MainLayout } from './layouts/main-layout/main-layout';

export const routes: Routes = [
  // Public area: only reachable when NOT authenticated
  {
    path: 'auth',
    component: AuthLayout,
    canActivateChild: [guestGuard],
    children: authRoutes,
  },

  // Private area: only reachable when authenticated
  {
    path: '',
    component: MainLayout,
    canActivateChild: [authGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard',
      },
      {
        path: 'dashboard',
        component: Dashboard,
        title: 'Dashboard',
      },
      {
        path: 'requests',
        component: RequestsPage,
        canActivate: [adminGuard],
        title: 'Requests',
      },
      {
        path: 'requests/:id',
        component: RequestDetail,
        canActivate: [adminGuard],
        title: 'Request details',
      },
      {
        path: 'swaps',
        component: SwapsPage,
        canActivate: [adminGuard],
        title: 'Swap cycles',
      },
      {
        path: 'imports',
        component: ImportsPage,
        canActivate: [adminGuard],
        title: 'CSV import',
      },
      {
        path: 'import-log',
        component: ImportJournal,
        canActivate: [adminGuard],
        title: 'Import log',
      },
      {
        path: 'exports',
        component: ExportsPage,
        canActivate: [adminGuard],
        title: 'CSV / PDF exports',
      },
      {
        path: 'categories',
        component: CategoriesPage,
        canActivate: [adminGuard],
        title: 'Virtual categories',
      },
      {
        path: 'my-assignments',
        component: MyAssignments,
        title: 'My assignments',
      },
      {
        path: 'my-requests',
        component: MyRequests,
        title: 'My requests',
      },
      {
        path: 'my-schedule',
        component: MySchedule,
        title: 'My schedule',
      },
      {
        path: 'new-request',
        component: NewRequest,
        title: 'New request',
      },
      {
        path: 'accounts',
        component: AccountsPage,
        canActivate: [adminGuard],
        title: 'Accounts & roles',
      },
      {
        path: 'settings',
        component: Settings,
        title: 'Settings',
      },
      {
        path: 'forbidden',
        component: Forbidden,
        title: 'Access denied',
      },
      {
        path: 'students',
        component: StudentsList,
        canActivate: [adminGuard],
        title: 'Students',
      },
      {
        path: 'students/:id',
        component: StudentDetail,
        canActivate: [adminGuard],
        title: 'Student details',
      },
      {
        path: 'groups',
        component: GroupsPage,
        canActivate: [adminGuard],
        title: 'Blocks and groups',
      },
      {
        path: 'assignments',
        component: AssignmentsPage,
        canActivate: [adminGuard],
        title: 'Assignments',
      },
      {
        path: 'schedules',
        component: Hyperplanning,
        title: 'Hyperplanning schedules',
      },
    ],
  },

  {
    path: '**',
    redirectTo: '',
  },
];
