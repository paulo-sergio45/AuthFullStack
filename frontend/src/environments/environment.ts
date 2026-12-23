// Produção: troque pela URL real da API.
// Importante: o refresh token vai num cookie SameSite=Strict, então a API precisa estar
// no mesmo domínio-base do front (ex.: app.seudominio.com e api.seudominio.com).
export const environment = {
  production: true,
  apiUrl: 'https://api.seudominio.com',
  apiPathToken: '/token',
  apiPathAuth: '/v1/auth',
};
