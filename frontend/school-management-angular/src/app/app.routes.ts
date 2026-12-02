import { Routes } from '@angular/router';
import { AddStudentComponent } from './students/add-student.component';
import { StudentDetailsComponent } from './students/student-details.component';
import { StudentsListComponent } from './students/students-list.component';
import { LoginComponent } from './auth/login.component';
import { AccessDeniedComponent } from './auth/access-denied.component';
import { authenticationGuard, roleGuard } from './auth/auth.guards';
import { AdminRegistrationComponent } from './auth/admin-registration.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'students' },
  { path: 'login', component: LoginComponent },
  { path: 'access-denied', component: AccessDeniedComponent },
  { path: 'admin/register', component: AdminRegistrationComponent, canActivate: [authenticationGuard, roleGuard], data: { roles: ['Admin'] } },
  { path: 'students/new', component: AddStudentComponent, canActivate: [authenticationGuard, roleGuard], data: { roles: ['Admin'] } },
  { path: 'students', component: StudentsListComponent, canActivate: [authenticationGuard, roleGuard], data: { roles: ['Admin', 'Teacher'] } },
  { path: 'students/:id', component: StudentDetailsComponent, canActivate: [authenticationGuard, roleGuard], data: { roles: ['Admin', 'Teacher'] } },
  { path: '**', redirectTo: 'students' },
];
