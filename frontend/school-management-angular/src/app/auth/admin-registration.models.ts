export interface AdminRegistrationRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface AdminRegistrationResponse {
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
}
