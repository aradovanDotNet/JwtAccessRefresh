# JWT Access & Refresh Token — .NET 9

A **direct .NET 9 equivalent** of the Spring Boot JWT demo application.  
Implements stateless JWT authentication with short-lived **access tokens** and longer-lived **refresh tokens**.

---

## Project structure

```
JwtAccessRefresh/
├── .vscode/
│   ├── launch.json          # VS Code debugger configuration
│   └── tasks.json           # Build tasks
├── Controllers/
│   ├── AuthController.cs    # Login / refreshToken / logout endpoints
│   └── BugTrackingController.cs  # Protected CRUD endpoints
├── DTOs/
│   └── Dtos.cs              # AuthRequestDto, JwtResponseDto, RefreshTokenRequestDto
├── Models/
│   ├── ApplicationUser.cs   # User model (username, BCrypt hash, roles)
│   ├── RefreshToken.cs      # Refresh token model (token string, expiry, username)
│   └── Bug.cs               # Bug/issue model
├── Services/
│   ├── JwtService.cs        # JWT generation and validation
│   ├── UserService.cs       # In-memory user store with BCrypt
│   └── RefreshTokenService.cs  # In-memory refresh token store
├── appsettings.json         # JWT configuration (secret, expiry times, issuer)
├── Program.cs               # Application startup and middleware pipeline
└── JwtAccessRefresh.csproj  # Project file with NuGet dependencies
```

---

## Spring Boot → .NET 9 mapping

| Spring Boot                          | .NET 9 equivalent                     |
|--------------------------------------|---------------------------------------|
| `SecurityConfiguration.java`         | `Program.cs` (JWT middleware setup)   |
| `JwtAuthFilter.java`                 | Built-in `JwtBearerMiddleware`        |
| `JwtService.java`                    | `Services/JwtService.cs`             |
| `RefreshTokenService.java`           | `Services/RefreshTokenService.cs`    |
| `UserDetailsServiceImpl.java`        | `Services/UserService.cs`            |
| `AuthController.java`                | `Controllers/AuthController.cs`      |
| `IssueController.java`               | `Controllers/BugTrackingController.cs` |
| `ApplicationUser.java` (JPA Entity)  | `Models/ApplicationUser.cs` (in-memory) |
| `RefreshToken.java` (JPA Entity)     | `Models/RefreshToken.cs` (in-memory) |
| `application.properties` (H2 DB)    | In-memory collections (no DB needed) |

---

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [VS Code](https://code.visualstudio.com/) with the **C# Dev Kit** extension

---

## Running the application

### Option A — Terminal
```bash
cd JwtAccessRefresh
dotnet run
```

### Option B — VS Code
1. Open the `JwtAccessRefresh` folder in VS Code
2. Press **F5** (or Run → Start Debugging)
3. Select **.NET Core Launch (web)**

The API will start at **http://localhost:5000**

---

## API endpoints

### Public (no token required)

| Method | URL                          | Description                        |
|--------|------------------------------|------------------------------------|
| POST   | `/auth/api/v1/login`         | Authenticate and receive tokens    |
| POST   | `/auth/api/v1/refreshToken`  | Exchange refresh token for new access token |

### Protected (requires `Authorization: Bearer <access_token>`)

| Method | URL                    | Description              |
|--------|------------------------|--------------------------|
| POST   | `/auth/api/v1/logout`  | Invalidate refresh token |
| GET    | `/bugtracking`         | Get all bugs             |
| GET    | `/bugtracking/{id}`    | Get bug by ID            |
| POST   | `/bugtracking`         | Add new bug              |
| PUT    | `/bugtracking/{id}`    | Update a bug             |
| DELETE | `/bugtracking/{id}`    | Delete a bug             |

---

## Testing with curl

### 1. Login
```bash
curl -X POST http://localhost:5000/auth/api/v1/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin123"}'
```
Response:
```json
{
  "accessToken": "eyJhbGci...",
  "refreshToken": "550e8400-e29b-41d4-a716-446655440000"
}
```

### 2. Access protected endpoint
```bash
curl http://localhost:5000/bugtracking \
  -H "Authorization: Bearer eyJhbGci..."
```

### 3. Refresh the access token
```bash
curl -X POST http://localhost:5000/auth/api/v1/refreshToken \
  -H "Content-Type: application/json" \
  -d '{"refreshToken":"550e8400-e29b-41d4-a716-446655440000"}'
```

### 4. Add a bug
```bash
curl -X POST http://localhost:5000/bugtracking \
  -H "Authorization: Bearer eyJhbGci..." \
  -H "Content-Type: application/json" \
  -d '{"issueName":"NullRef","issueMessage":"Object reference not set to an instance"}'
```

### 5. Logout
```bash
curl -X POST http://localhost:5000/auth/api/v1/logout \
  -H "Authorization: Bearer eyJhbGci..."
```

---

## Configuration (`appsettings.json`)

```json
"Jwt": {
  "Secret": "...",                       // HMAC-SHA256 signing key
  "AccessTokenExpirationMinutes": 100,   // Access token lifetime
  "RefreshTokenExpirationMinutes": 10,   // Refresh token lifetime
  "Issuer": "JwtAccessRefresh",
  "Audience": "JwtAccessRefreshClient"
}
```

> **Security note:** Change the `Secret` to a strong random value before deploying.  
> In production, store secrets in environment variables or a secrets manager, never in source code.

---

## Test credentials

| Username | Password   | Roles        |
|----------|------------|--------------|
| admin    | admin123   | ADMIN, USER  |
| user     | user123    | USER         |

Passwords are stored as **BCrypt hashes** — same algorithm as Spring Security's `BCryptPasswordEncoder`.
