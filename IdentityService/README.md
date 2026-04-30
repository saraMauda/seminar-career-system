## IdentityService (JWT HS256 + Refresh Tokens)

### Configuration (no secrets in git)

Set the shared secret via the `JWT_SECRET` environment variable.

#### Environment variables (example)

```powershell
$env:JWT_SECRET="PUT_A_LONG_RANDOM_SECRET_HERE_AT_LEAST_32_CHARS"
```

Issuer and audience are fixed in code to `IdentityService` and `seminar-client`.

### Database

Apply migrations:

```powershell
dotnet ef database update
```

### RabbitMQ (publishing user events)

Set via environment variables (recommended for secrets):

```powershell
$env:RabbitMq__Host="localhost"
$env:RabbitMq__Port="5672"
$env:RabbitMq__VirtualHost="/"
$env:RabbitMq__Username="guest"
$env:RabbitMq__Password="guest"
```

### Endpoints

- `POST /api/auth/register` → creates user and publishes `StudentRegisteredEvent` for student registrations
- `POST /api/auth/login` → issues access + refresh tokens
- `POST /api/auth/refresh` → rotates refresh token and issues a new pair
- `POST /api/auth/logout` → revokes refresh token

