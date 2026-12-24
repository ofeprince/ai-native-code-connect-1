# AI Native Code Connect

## Backend

```sh
dotnet run --project src/Backend   # http://localhost:5202
```

### Swagger

Em Development, a documentação fica em <http://localhost:5202/swagger>. Em outros ambientes ela não é exposta.

### Endpoints

| Endpoint | Acesso |
|---|---|
| `POST /api/users` | público |
| `POST /api/sessions` | público; retorna o token JWT |
| `GET /api/users/{id}` | token JWT do próprio usuário |
| `GET /api/health` | público; `200` disponível, `503` indisponível |

Para acessar um endpoint protegido, envie `Authorization: Bearer <accessToken>`.
No Swagger, clique em **Authorize** e cole só o token.

### Chave de assinatura do JWT

A chave é um segredo e **nunca** deve ser salva em arquivos do repositório.

- **Development:** opcional. Sem chave, uma aleatória é gerada a cada execução.
  Para fixar uma: `dotnet user-secrets --project src/Backend set "Auth:Jwt:SigningKey" "<chave>"`
- **Outros ambientes:** obrigatória, com pelo menos 32 bytes, na variável de ambiente `Auth__Jwt__SigningKey`.
  A API não inicia sem ela.

Uma chave pode ser gerada com `openssl rand -base64 48`.

Emissor, audiência e validade do token ficam em `Auth:Jwt`, no `appsettings.json`.
