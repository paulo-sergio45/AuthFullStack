/** Resposta de sucesso do POST /token (RFC 6749 §5.1). */
export interface TokenResponse {
  access_token: string;
  token_type: string;
  expires_in: number;
}

/** Resposta de erro do /token (RFC 6749 §5.2). */
export interface OAuthError {
  error: string;
  error_description: string;
}
