export type Role = 'Customer' | 'Analyst';

export interface User {
  id: string;
  email: string;
  displayName: string;
  role: Role;
  customerId: string | null;
}

export interface AuthResult {
  token: string;
  expiresAtUtc: string;
  user: User;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest extends LoginRequest {
  fullName: string;
}

/** One-click sign-in offered on the login page in development builds. */
export interface DemoLogin extends LoginRequest {
  label: string;
}
