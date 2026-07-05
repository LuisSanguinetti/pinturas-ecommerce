export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  sessionToken: string;
  customerId: string;
  email: string;
  fullName: string;
}
