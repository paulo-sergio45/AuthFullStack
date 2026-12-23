/** Espelha o UserDto da API (GET /v1/auth/me e /v1/auth/users). */
export interface User {
  id: string;
  email: string;
  username: string;
  emailConfirmed: boolean;
  roles: string[];
}
