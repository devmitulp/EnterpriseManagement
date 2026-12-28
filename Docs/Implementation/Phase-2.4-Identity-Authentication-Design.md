# Phase 2.4.1 — Identity & Authentication Architecture Design

**Document Status:** Approved Architecture Baseline  
**Phase:** Phase 2 — Step 2.4.1 (Architecture & Design Only — No Code Changes)  
**Target Stack:** .NET 10, C# 14, EF Core 10.0.15, SQL Server, ASP.NET Core Identity, JWT Bearer  

---

## 1. Existing Architecture Assessment

### 1.1 Verified Current State
- **Solution & Layering:** Five-project Clean Architecture (`Domain` → zero external dependencies; `Application` → `Domain`; `Persistence` → `Application`, `Domain`; `Infrastructure` → `Application`, `Domain`; `API` → `Application`, `Persistence`, `Infrastructure`). Neither `Persistence` nor `Infrastructure` references the other.
- **`ApplicationDbContext` (`EnterpriseManagement.Persistence.Context`):**
  - Currently inherits `Microsoft.EntityFrameworkCore.DbContext`.
  - Calls `base.OnModelCreating(modelBuilder)`, `ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly)`, and `ApplySoftDeleteQueryFilters(modelBuilder)` (applied only to root, non-owned `ISoftDeletable` entities).
  - Overrides `SaveChanges` / `SaveChangesAsync` to populate `AuditableEntity<TId>` (`CreatedDate`, `CreatedBy`, `ModifiedDate`, `ModifiedBy`) and intercept `EntityState.Deleted` on `ISoftDeletable` entities.
  - Enforces UTC via `ConfigureConventions` (`UtcDateTimeConverter`, `NullableUtcDateTimeConverter`), throwing `ArgumentException` on `Local` or `Unspecified` writes.
  - Accepts `ICurrentUserService? currentUserService = null` to support design-time and pre-auth execution.
- **Repository & Unit of Work:** `GenericRepository<TEntity>` and `UnitOfWork` share the DI-scoped `ApplicationDbContext`. `UnitOfWork` does not dispose `_dbContext` (DI-owned) and manages explicit transactions cleanly.
- **`ICurrentUserService` (`EnterpriseManagement.Application.Common.Interfaces`):** Exposes `UserId` (`string?`), `Email`, `IsAuthenticated`, `Roles`, `IsInRole(string)`, and `HasPermission(string)`. Concrete implementation is pending in Step 2.4.
- **Packages & Tooling:** `Directory.Packages.props` and `dotnet-tools.json` pin EF Core and `dotnet-ef` to `10.0.15`. Identity and JWT packages are not yet installed.

### 1.2 Identified Risks & Compatibility Conflicts
1. **Clean Architecture Boundary (`Persistence` vs `Infrastructure`):** Neither project references the other. Abstracting Identity store operations via `IIdentityService` (contract in `Application`, implementation in `Persistence`) allows `AuthService` in `Infrastructure` to orchestrate login, lockout, and role/claim retrieval without violating ADR-001.
2. **`AuditableEntity<TId>` Single-Inheritance Conflict:** `IdentityUser<int>` and `IdentityRole<int>` cannot inherit `AuditableEntity<int>`. Audit fields on `ApplicationUser` and `ApplicationRole` must be declared explicitly (or via a non-generic `IAuditableEntity` interface) and populated consistently in `ApplicationDbContext`.
3. **Soft-Delete vs. Identity Unique Indexes:** ASP.NET Core Identity's default `UserNameIndex` and `EmailIndex` are unfiltered unique indexes. With `ISoftDeletable` global query filters (`!IsDeleted`), unfiltered indexes would block re-use of a soft-deleted user's username/email. Filtered unique indexes (`WHERE [IsDeleted] = 0`) and aligned Identity validator checks resolve this.
4. **UTC Value Converters:** `IdentityUser<int>.LockoutEnd` uses `DateTimeOffset?` (unaffected by `UtcDateTimeConverter`), while all custom `DateTime` / `DateTime?` properties on `ApplicationUser`, `ApplicationRole`, and `RefreshToken` must always use `DateTimeKind.Utc` (`DateTime.UtcNow`).
5. **Dual Persistence Path:** `UserManager<ApplicationUser>` / `RoleManager<ApplicationRole>` call `SaveChangesAsync` internally via EF stores, whereas `RefreshToken` uses `IRepository<RefreshToken>` / `IUnitOfWork`. Both share the same scoped `ApplicationDbContext` and can participate in `IUnitOfWork.BeginTransactionAsync` when multi-step atomicity is required.

---

## 2. Project-Wide Primary Key & Database Naming Standard (Confirmed)

### 2.1 Mandatory `int IDENTITY(1,1)` Standard
- **All standard entity primary keys in the entire `EnterpriseManagement` project use C# `int` mapped to SQL Server `INT IDENTITY(1,1)`.**
- All corresponding foreign keys use `int`.
- Composite primary keys are used only where the entity relationship requires them (`UserRoles`, `UserLogins`, `UserTokens`).
- ASP.NET Core Identity uses `int` key types (`IdentityUser<int>`, `IdentityRole<int>`, `IdentityDbContext<ApplicationUser, ApplicationRole, int, ...>`).
- No `Guid` primary keys or `Guid`-based entity identifiers are used anywhere in Identity or business modules.

### 2.2 Project-Wide Naming Rules
- Meaningful, clear, standard table and column names throughout the entire database schema.
- **Prohibited prefixes/postfixes:** No `tbl`, `mst`, `trn`, `AspNet`, or unnecessary postfixes.
- Consistent naming for keys, indexes, and constraints:
  - Primary key: `<Entity>Id` (e.g., `UserId`, `RoleId`, `RefreshTokenId`)
  - Foreign key: `UserId`, `RoleId`, `CreatedByUserId`
  - Index: `IX_<Table>_<Column>` (e.g., `IX_RefreshTokens_UserId`)
  - Unique constraint/index: `UQ_<Table>_<Column>` (e.g., `UQ_Users_NormalizedUserName`)
  - Check constraint: `CK_<Table>_<Rule>` (e.g., `CK_Invoices_Amount`)

---

## 3. Approved Identity Architecture & Layer Responsibilities (Confirmed)

- **Confirmed Core Decisions:**
  - ASP.NET Core Identity with custom entity models (`ApplicationUser`, `ApplicationRole`) and `int` keys.
  - JWT Bearer authentication (server-side, 15-minute access token) paired with **Option B — Backend for Frontend (BFF) with Server-Side Session**.
  - Account lockout after **5** consecutive failed attempts for **30 minutes**.
  - Exactly **5** approved application roles (`Admin`, `Manager`, `Employee`, `Project Manager`, `Finance Manager` — seeded in Phase 2.5).
  - No CQRS, MediatR, Event Bus, or Event Sourcing.
- **Confirmed Layer Placement:**
  - **`EnterpriseManagement.Persistence`:** `ApplicationUser`, `ApplicationRole`, `RefreshToken`, `IIdentityService` implementation, `IEntityTypeConfiguration<T>` classes, and `ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int, IdentityUserClaim<int>, IdentityUserRole<int>, IdentityUserLogin<int>, IdentityRoleClaim<int>, IdentityUserToken<int>>`.
  - **`EnterpriseManagement.Application`:** `IIdentityService`, `IAuthService`, `ITokenService`, `IRefreshTokenService`, auth DTOs, and FluentValidation validators.
  - **`EnterpriseManagement.Infrastructure`:** `AuthService`, `JwtTokenService`, `RefreshTokenService`, and `CurrentUserService`. Infrastructure must **not** reference Persistence.
  - **`EnterpriseManagement.API`:** `AuthController`, BFF session middleware/endpoints, JWT Bearer configuration, and rate limiting.

---

## 4. Approved Identity Entities & Complete Table Naming List

### 4.1 Complete Identity Table Mappings

| Entity / Identity Type | Database Table | Primary Key | Key Type |
|---|---|---|---|
| `ApplicationUser` | `Users` | `UserId` | `INT IDENTITY(1,1)` |
| `ApplicationRole` | `Roles` | `RoleId` | `INT IDENTITY(1,1)` |
| `IdentityUserRole<int>` | `UserRoles` | `UserId`, `RoleId` | Composite (`int`, `int`) |
| `IdentityUserClaim<int>` | `UserClaims` | `UserClaimId` | `INT IDENTITY(1,1)` |
| `IdentityUserLogin<int>` | `UserLogins` | `LoginProvider`, `ProviderKey` | Composite (`nvarchar`, `nvarchar`) |
| `IdentityRoleClaim<int>` | `RoleClaims` | `RoleClaimId` | `INT IDENTITY(1,1)` |
| `IdentityUserToken<int>` | `UserTokens` | `UserId`, `LoginProvider`, `Name` | Composite (`int`, `nvarchar`, `nvarchar`) |
| `RefreshToken` | `RefreshTokens` | `RefreshTokenId` | `INT IDENTITY(1,1)` |

### 4.2 `ApplicationUser` (`IdentityUser<int>`, implements `ISoftDeletable`)
- Mapped primary key: `Id` → `UserId` (`INT IDENTITY(1,1)`).
- Enterprise properties: `FirstName` (`nvarchar(100)`, required), `LastName` (`nvarchar(100)`, required), `IsActive` (`bit`, required, default `true`), `CreatedDate` (`datetime2` UTC), `CreatedBy` (`nvarchar(256)`), `ModifiedDate` (`datetime2` UTC), `ModifiedBy` (`nvarchar(256)`), `IsDeleted` (`bit`, default `false`), `DeletedDate` (`datetime2` UTC), `DeletedBy` (`nvarchar(256)`).
- Navigation: `ICollection<RefreshToken> RefreshTokens`.

### 4.3 `ApplicationRole` (`IdentityRole<int>`)
- Mapped primary key: `Id` → `RoleId` (`INT IDENTITY(1,1)`).
- Properties: `Name` (`nvarchar(100)`, required), `NormalizedName` (`nvarchar(100)`, required), `Description` (`nvarchar(256)`, nullable), `ConcurrencyStamp`, plus audit metadata (`CreatedDate`, `CreatedBy`, `ModifiedDate`, `ModifiedBy`).
- Unique index: `UQ_Roles_NormalizedName` on `NormalizedName`.

### 4.4 Soft Delete & Identity Indexes
- **Global Query Filter:** `ApplicationDbContext` applies `!IsDeleted` on `ApplicationUser` so soft-deleted users never appear in normal EF Core or Identity `UserManager` lookups and cannot authenticate.
- **Filtered Unique Indexes:**
  - `UQ_Users_NormalizedUserName` on `NormalizedUserName` with `HasFilter("[IsDeleted] = 0")`.
  - `UQ_Users_NormalizedEmail` on `NormalizedEmail` with `HasFilter("[IsDeleted] = 0")` (when unique email is enforced).
- **Identity Validator Compatibility:** `UserValidator<ApplicationUser>` queries `UserManager` / `IQueryableUserStore` (which respects the `!IsDeleted` global query filter). Because the database filtered unique index also scopes uniqueness to `[IsDeleted] = 0`, Identity validation and SQL Server uniqueness constraints stay completely consistent.
- **Inactive vs. Deleted:** Both `IsDeleted == true` and `IsActive == false` are explicitly rejected prior to token/session issuance.

---

## 5. Database Relationship Overview
All foreign keys use `int` and `DeleteBehavior.Restrict` (per ADR-003) to prevent accidental cascading deletion of enterprise security and audit history:
- `Users (UserId)` 1 ─── * `UserRoles (UserId)` | `Roles (RoleId)` 1 ─── * `UserRoles (RoleId)`
- `Users (UserId)` 1 ─── * `UserClaims (UserId)`
- `Users (UserId)` 1 ─── * `UserLogins (UserId)`
- `Users (UserId)` 1 ─── * `UserTokens (UserId)`
- `Roles (RoleId)` 1 ─── * `RoleClaims (RoleId)`
- `Users (UserId)` 1 ─── * `RefreshTokens (UserId)`
- `RefreshTokens (RefreshTokenId)` 0..1 ─── 0..1 `RefreshTokens (ReplacedByTokenId)`

---

## 6. Refresh Token Entity & Security Lifecycle

### 6.1 `RefreshToken` Schema (`RefreshTokens`)
- `RefreshTokenId` (`int`, PK, `INT IDENTITY(1,1)`)
- `UserId` (`int`, FK → `Users.UserId`, required, `IX_RefreshTokens_UserId`)
- `FamilyId` (`int`, required, `IX_RefreshTokens_FamilyId`) — integer-based token family identifier (initialized on login from a SQL Server `int` sequence or root `RefreshTokenId` and propagated to every rotated token in the chain).
- `TokenHash` (`nvarchar(64)`, required, unique `UQ_RefreshTokens_TokenHash`) — SHA-256 hex digest of a 64-byte `RandomNumberGenerator` token. **Raw refresh tokens are never stored in the database or written to application logs.**
- `ExpiresAtUtc` (`datetime2`, required)
- `CreatedAtUtc` (`datetime2`, required)
- `CreatedByIp` (`nvarchar(45)`, nullable)
- `UserAgent` (`nvarchar(512)`, nullable)
- `RevokedAtUtc` (`datetime2`, nullable)
- `RevokedByIp` (`nvarchar(45)`, nullable)
- `RevokedReason` (`nvarchar(200)`, nullable)
- `ReplacedByTokenId` (`int?`, nullable self-referencing FK → `RefreshTokens.RefreshTokenId`)
- `RowVersion` (`byte[]`, SQL Server `rowversion` concurrency token)

### 6.2 Rotation, Concurrency & Reuse Detection
- **Atomic Rotation:** Inside an `IUnitOfWork` transaction (`BeginTransactionAsync` → `SaveChangesAsync` → `CommitTransactionAsync`), the active token is marked revoked (`RevokedAtUtc`, `RevokedReason = "Rotated"`, `ReplacedByTokenId`) and the replacement token (same `FamilyId`, new `TokenHash`, sliding expiration) is inserted.
- **Concurrency Handling:** `RowVersion` detects concurrent refresh attempts against the same token row, **but `RowVersion` alone is not relied upon as the sole concurrency guarantee**; `RefreshTokenService` must explicitly catch `DbUpdateConcurrencyException`, abort the rotation without issuing a new token, and treat the conflicting request as a replay/invalidated token (`401 Unauthorized`), logging a security audit event.
- **Reuse Detection:** Presenting an already-revoked token (`RevokedAtUtc != null`) triggers immediate atomic revocation of **all** active tokens sharing `FamilyId` (`RevokedReason = "Token reuse detected"`), terminates the associated BFF session, logs a high-severity security audit event, and returns `401 Unauthorized`.

```mermaid
sequenceDiagram
    autonumber
    participant BFF as BFF / AuthService
    participant DB as SQL Server (RefreshTokens)

    BFF->>BFF: Compute SHA-256(rawRefreshToken)
    BFF->>DB: Query RefreshToken by TokenHash
    alt Not found or Expired
        BFF-->>BFF: Reject (401 Unauthorized)
    else Already Revoked (RevokedAtUtc != null)
        BFF->>DB: BeginTransaction -> Revoke ALL active tokens in FamilyId
        BFF->>DB: Log security event + CommitTransaction
        BFF-->>BFF: Terminate BFF session & return 401
    else Active Token
        BFF->>DB: BeginTransaction -> Revoke current token + Insert new token (RowVersion check)
        alt DbUpdateConcurrencyException
            BFF->>DB: RollbackTransaction + Log conflict/replay
            BFF-->>BFF: Reject (401 Unauthorized)
        else Success
            BFF->>DB: CommitTransaction
            BFF-->>BFF: Update server-side BFF session with new tokens
        end
    end
```

---

## 7. JWT Configuration & Claims Design
- **Access Token Lifetime:** **15 minutes** (within the approved 15–30 min window).
- **Signing:** `SecurityAlgorithms.HmacSha256` with ≥ 256-bit (recommended 512-bit) `JwtSettings:SigningKey` stored exclusively in `dotnet user-secrets` (dev) or environment variables (`JwtSettings__SigningKey`) / Key Vault (staging/prod).
- **Claims Payload:**
  - `sub`: String representation of integer `UserId`, e.g., `"125"`.
  - `jti`: Independent unique token identifier per token (not a user primary key).
  - `email`: User email address.
  - `role`: Assigned role name(s) (`ClaimTypes.Role`).
  - `permission`: Granted permission claims (populated in Phase 2.5 PBAC).
- **Validation Parameters:** `ValidateIssuer = true`, `ValidateAudience = true`, `ValidateLifetime = true`, `ValidateIssuerSigningKey = true`, `ClockSkew = TimeSpan.Zero`, `RequireSignedTokens = true`.

---

## 8. Approved Token Delivery Architecture — Option B (BFF with Server-Side Session)

### 8.1 Core Security Rules
1. **JWT Access Tokens remain strictly server-side.**
2. **Refresh Tokens remain strictly server-side.**
3. **Angular SPA never receives JWT or Refresh Token values** in JSON responses, Local Storage, Session Storage, or Cookies.
4. The browser receives **only an opaque, non-JWT session identifier** generated via `RandomNumberGenerator` (≥ 32 cryptographically random bytes, Base64Url-encoded).
5. **Cookie Configuration:** `HttpOnly = true`, `Secure = true`, `SameSite = Strict`, `Path = "/"`.

### 8.2 End-to-End BFF Session Lifecycle
- **Login & Session Creation (`POST /api/v1/auth/login`):** Validates credentials via `IAuthService`, generates Access Token + Refresh Token server-side, stores `(SessionId, UserId, AccessToken, AccessTokenExpiresAtUtc, RefreshToken, RefreshTokenFamilyId, SessionExpiresAtUtc)` in the server-side session store (SQL Server / distributed store), and sets the opaque `HttpOnly; Secure; SameSite=Strict` session cookie. Returns sanitized user profile/session metadata (never tokens).
- **Authenticated API Requests:** Angular sends requests with credentials (`withCredentials: true`). The BFF middleware/proxy resolves the opaque session cookie from the server-side session store and attaches `Authorization: Bearer <AccessToken>` to downstream API execution.
- **Server-Side JWT Renewal:** If the server-side Access Token is expired or within a short renewal window, the BFF transparently uses the server-side Refresh Token (`RefreshTokenService`) to rotate tokens and update the server-side session before forwarding the request. If refresh fails or reuse is detected, the server-side session is deleted and `401 Unauthorized` is returned.
- **Session Expiration, Logout & Revocation:** `POST /api/v1/auth/logout` and `POST /api/v1/auth/revoke` revoke the server-side Refresh Token/family, delete the server-side session entry, and expire the session cookie. Idle/absolute server-side session timeouts enforce bounded session lifetimes.
- **CSRF, XSS & Session Hijacking Protections:**
  - **XSS:** Even if XSS occurs, JS cannot read `HttpOnly` cookies and never has access to JWTs or Refresh Tokens.
  - **CSRF:** `SameSite = Strict` blocks cross-site cookie transmission, reinforced by ASP.NET Core anti-forgery (`IAntiforgery`) / custom-header validation on state-changing BFF endpoints.
  - **Session Hijacking:** Opaque session IDs are high-entropy random values bound server-side with IP/User-Agent audit logging and rotated on login.

---

## 9. Login Security & Account Lockout Design (Confirmed)
- **Lockout Policy:** `MaxFailedAccessAttempts = 5`, `DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30)`, `AllowedForNewUsers = true` via ASP.NET Core Identity.
- **Successful Login Reset:** `CheckPasswordSignInAsync(..., lockoutOnFailure: true)` resets `AccessFailedCount` on valid authentication.
- **Generic Error Responses:** Return `401 Unauthorized` with a localized generic message (`"Invalid email or password."`) for invalid credentials, inactive accounts, deleted accounts, or locked accounts (preventing user enumeration), while recording detailed server-side security audit events.
- **Rate Limiting:** Apply ASP.NET Core rate limiting on `/api/v1/auth/*` (10 requests/minute/IP per `Security-Requirements.md`).

---

## 10. Approved Phase 2.4 Implementation Sequence

1. **2.4.1** — Identity & Authentication Architecture Design *(completed)*
2. **2.4.2** — ASP.NET Core Identity Models & Persistence Integration
3. **2.4.3** — JWT Configuration & Bearer Authentication
4. **2.4.4** — JWT Access Token Generation
5. **2.4.5** — Refresh Token Lifecycle — Rotation, Family Tracking & Reuse Detection
6. **2.4.6** — Authentication Service Implementation
7. **2.4.7** — Authentication API — Login, Refresh, Logout & Revoke
8. **2.4.8** — Login Security & Account Lockout
9. **2.4.9** — Integration, Testing & Verification
