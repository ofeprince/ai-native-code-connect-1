# AI Native Code Connect

## Subir com Docker

Requer Docker com Compose.

```sh
cp .env.example .env      # preencha POSTGRES_PASSWORD e JWT_SIGNING_KEY
docker compose up -d --build --wait
```

| Serviço | Endereço |
|---|---|
| Frontend | <http://localhost:5087> |
| API | <http://localhost:5202/api/health> (só em desenvolvimento) |
| PostgreSQL | `localhost:5432` (só em desenvolvimento) |

O `.env` contém segredos, é ignorado pelo git e **nunca** deve ser enviado ao remoto.

Os containers rodam em `Production`, por isso o Swagger não é exposto neles.

### Dados

Os dados ficam no volume `postgres-data` e sobrevivem a rebuilds, `docker compose down` e atualizações de imagem.

- `docker compose down -v` **apaga o banco**.
- Mudar `POSTGRES_PASSWORD` depois da primeira subida não altera a senha do banco já criado.
  Altere-a também no PostgreSQL (`ALTER USER ... PASSWORD`).
- O volume não substitui backup.
- Trocar a versão principal do PostgreSQL exige migrar os dados (`pg_dump`/`pg_upgrade`).

### Servidor e CI/CD

O `compose.yaml` sozinho é a definição para servidores: não expõe o banco nem a API.
O `compose.override.yaml` acrescenta essas portas em desenvolvimento.

```sh
# Na esteira: construir e publicar
IMAGE_REGISTRY=<registry> IMAGE_TAG=<versão> docker compose -f compose.yaml build
IMAGE_REGISTRY=<registry> IMAGE_TAG=<versão> docker compose -f compose.yaml push backend frontend

# No servidor: baixar e atualizar
IMAGE_REGISTRY=<registry> IMAGE_TAG=<versão> docker compose -f compose.yaml pull
IMAGE_REGISTRY=<registry> IMAGE_TAG=<versão> docker compose -f compose.yaml up -d --no-build --wait
```

Os segredos devem vir do cofre de secrets da plataforma, como variáveis de ambiente.
O frontend é publicado em HTTP e só em `127.0.0.1`: coloque um proxy com HTTPS na frente dele.

## Backend

Sem Docker para a aplicação, a API precisa de um PostgreSQL. O do compose serve:

```sh
docker compose up -d --wait postgres
dotnet user-secrets --project src/Backend set "ConnectionStrings:Auth" "Host=localhost;Port=5432;Database=ainativecodeconnect;Username=app;Password=<POSTGRES_PASSWORD do .env>"
dotnet run --project src/Backend   # http://localhost:5202
```

A connection string contém a senha: use user-secrets ou a variável de ambiente `ConnectionStrings__Auth`,
nunca o `appsettings.json`. A API cria o schema `auth` ao iniciar e não sobe sem o banco.

Os testes (`dotnet test AiNativeCodeConnect.slnx`) exigem o Docker em execução:
eles sobem um PostgreSQL descartável e não usam o seu banco.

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
