# Phase 2 — Step 2.1: Domain & Application Core Contracts

**Status:** Completed  
**Scope:** `EnterpriseManagement.Domain` & `EnterpriseManagement.Application` Core Contracts Only (Steps 2.2+ Pending)  
**Target Framework:** `.NET 10`, `Nullable=enable`, `TreatWarningsAsErrors=true`

---

## 1. Domain Layer (`EnterpriseManagement.Domain`)
Zero project references and zero external framework dependencies.

| Component | File | Responsibility |
|---|---|---|
| `BaseEntity<TId>` | `Common/BaseEntity.cs` | Abstract base entity with strongly typed `Id` and entity-type-aware equality |
| `IAggregateRoot` | `Common/IAggregateRoot.cs` | Marker interface identifying aggregate roots |
| `ISoftDeletable` | `Common/ISoftDeletable.cs` | Soft-delete contract (`IsDeleted`, UTC `DeletedDate`, `DeletedBy`) |
| `AuditableEntity<TId>` | `Common/AuditableEntity.cs` | Inherits `BaseEntity<TId>`, implements `ISoftDeletable`, standardizes UTC `CreatedDate`/`ModifiedDate`/`DeletedDate` and actor fields |
| `DomainException` | `Exceptions/DomainException.cs` | Base exception for business/domain invariant violations |
| `EntityNotFoundException` | `Exceptions/EntityNotFoundException.cs` | Specialized `DomainException` for missing entities (`entityName`, `key`) |

---

## 2. Application Layer (`EnterpriseManagement.Application`)
References `EnterpriseManagement.Domain` only.

| Component | File | Responsibility |
|---|---|---|
| `IRepository<TEntity>` | `Common/Interfaces/IRepository.cs` | Type-safe generic repository contract (`GetByIdAsync`, `GetAllAsync`, `FindAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `CountAsync`, `Query`, `AddAsync`, `AddRangeAsync`, `Update`, `Remove`, `RemoveRange`) |
| `IUnitOfWork` | `Common/Interfaces/IUnitOfWork.cs` | Coordinates `Repository<TEntity>()`, `SaveChangesAsync`, and transaction boundaries (`Begin`, `Commit`, `Rollback`) |
| `ICurrentUserService` | `Common/Interfaces/ICurrentUserService.cs` | Contract for current user `UserId`, `Email`, `IsAuthenticated`, `Roles`, `IsInRole`, and `HasPermission` |
| `PaginationFilter` | `Common/Models/PaginationFilter.cs` | Normalized pagination/search/sort query model (`PageNumber >= 1`, `PageSize` clamped `1..100`) |
| `PagedResult<T>` | `Common/Models/PagedResult.cs` | Standardized paginated result (`Items`, `TotalCount`, `PageNumber`, `PageSize`, `TotalPages`, `HasPreviousPage`, `HasNextPage`) |
| `ApiResponse<T>` | `Common/Models/ApiResponse.cs` | Standardized response envelope with `Ok(...)` and `Fail(...)` factories |
| `DependencyInjection` | `DependencyInjection.cs` | Registers `AddApplicationServices()` (`AddValidatorsFromAssembly` scanning `EnterpriseManagement.Application`) |

---

## 3. Build Verification Results
- `dotnet build Backend/EnterpriseManagement.Domain/EnterpriseManagement.Domain.csproj --no-restore`: **0 Warning(s), 0 Error(s)** (`40.96s`)
- `dotnet build Backend/EnterpriseManagement.Application/EnterpriseManagement.Application.csproj --no-restore`: **0 Warning(s), 0 Error(s)** (`10.15s`)
- `dotnet build Backend/EnterpriseManagement.sln --no-restore`: **0 Warning(s), 0 Error(s)** (`41.89s`)

*(Steps 2.2+ — XML Localization, Persistence/EF Core, Authentication/JWT, PBAC, and API Security Middleware — remain Pending.)*
