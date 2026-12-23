// O front chama a API direto (CORS). A origem do front precisa estar em
// AppSettings:CorsOrigins no appsettings da API.
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5080',
  apiPathToken: '/token',
  apiPathAuth: '/v1/auth',
};
