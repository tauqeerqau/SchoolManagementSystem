export type UserRole = 'Admin' | 'Teacher' | 'Student';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  userId: string;
  email: string;
  firstName: string;
  lastName: string;
  roles: UserRole[];
}

export type AuthenticatedUser = Omit<LoginResponse, 'accessToken' | 'expiresAt'>;
