# AuthApi

API de autenticação em ASP.NET Core (.NET 10): login OAuth 2 (password grant) com JWT, refresh token em cookie, ASP.NET Identity e SQLite.

## Configuração local

Os segredos de desenvolvimento não ficam no repositório. Antes de rodar a API pela primeira vez, configure-os com o `user-secrets` (dentro de `backend/AuthApi`):

```bash
dotnet user-secrets set "Jwt:Key" "<uma chave aleatória com 32+ caracteres>"
dotnet user-secrets set "Seed:AdminEmail" "admin@teste.com"
dotnet user-secrets set "Seed:AdminPassword" "<senha: maiúscula, minúscula, número e símbolo, 8+ caracteres>"
```

Sem a `Jwt:Key`, a API não consegue gerar tokens. O usuário admin é criado na primeira execução a partir dos valores de `Seed:*`.

## Rodando

```bash
cd backend/AuthApi
dotnet run
```

A API sobe em `http://localhost:5080` (porta esperada pelo frontend). A documentação interativa fica em `http://localhost:5080/scalar`.

## Testando com o AuthApi.http

O arquivo `AuthApi.http` lê as credenciais de um `.env` na mesma pasta, que fica fora do Git:

```bash
cp .env.example .env
# preencha ADMIN_PASSWORD com o mesmo valor de Seed:AdminPassword
```

## Produção

Em produção, informe `Jwt:Key`, `EmailSettings:*` e a connection string por variáveis de ambiente ou por um cofre de segredos. Nunca grave esses valores no `appsettings.json`.
