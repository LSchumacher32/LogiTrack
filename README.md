# LogiTrack API

LogiTrack is a secured and performance-optimized ASP.NET Core Web API for managing warehouse inventory and customer orders. It was built as a capstone project and covers data modeling, REST endpoints, authentication and authorization, caching, and persistence.

## Tech Stack

- ASP.NET Core Web API (`net10.0`)
- Entity Framework Core with SQLite
- ASP.NET Core Identity with JWT bearer authentication
- `IMemoryCache` for in-memory caching
- Swagger / HTTP file for manual testing

## Architecture

```
Client (Swagger / Postman / .http)
        |
        v
Controllers (Auth, Inventory, Order)  <-- [Authorize], role checks
        |                         \
        v                          v
LogiTrackContext (IdentityDbContext)   IMemoryCache (inventory list)
        |
        v
SQLite database (logitrack.db)
```

### Data model

- `InventoryItem`: `ItemId`, `Name`, `Quantity`, `Location`, optional `OrderId`
- `Order`: `OrderId`, `CustomerName`, `DatePlaced`, `Items` (one-to-many with `InventoryItem`)
- `ApplicationUser`: extends `IdentityUser`

`LogiTrackContext` extends `IdentityDbContext<ApplicationUser>`, so application data and identity data live in one database and are managed by EF Core migrations.

## API Endpoints

| Method | Route | Access |
|---|---|---|
| POST | `/api/auth/register` | Public |
| POST | `/api/auth/login` | Public (returns JWT) |
| GET | `/api/inventory` | Authenticated (cached) |
| POST | `/api/inventory` | Authenticated |
| DELETE | `/api/inventory/{id}` | Manager only |
| GET | `/api/order` | Authenticated |
| GET | `/api/order/{id}` | Authenticated |
| POST | `/api/order` | Authenticated |
| DELETE | `/api/order/{id}` | Manager only |

## Security

- Users register and log in through `AuthController`. A successful login returns a signed JWT (issuer, audience, expiry and role claim included).
- Two roles exist: `User` and `Manager`. A default Manager account is seeded at startup. Its password is read from local configuration and is not stored in the repository.
- All inventory and order endpoints require a valid token (`[Authorize]`). Requests without a token return 401.
- Destructive operations (DELETE) require the Manager role (`[Authorize(Roles = "Manager")]`). A User token returns 403.
- Secrets such as the JWT key are kept in local configuration.

## Performance Optimizations

- **In-memory caching:** `GET /api/inventory` stores the inventory list in `IMemoryCache` with a 30-second absolute expiration.
- **Cache invalidation:** The cache entry is removed after every create or delete that changes inventory (`InventoryController` and `OrderController`), so clients never see stale data after a write.
- **Query optimization:** Read-only queries use `AsNoTracking()`. Orders are loaded with `Include(o => o.Items)` to avoid N+1 queries.
- **Measurement:** Responses include `X-Cache` (`HIT` or `MISS`) and `X-Elapsed-Ms` headers, measured with `Stopwatch`.

| Request | Time |
|---|---|
| `GET /api/inventory`, cache miss | about 68 ms |
| `GET /api/inventory`, cache hit | about 3 to 7 ms (6.59 ms measured) |
| `GET /api/order` (not cached, with `Include`) | about 67 ms |

A cache hit was roughly ten times faster than a miss in my tests.

## State Persistence

Strategy: **database persistence.** All inventory, order and identity data is stored in SQLite through EF Core migrations (`Initial`, `AddIdentity`). Data created in earlier sessions, such as Order 1, was still available after restarting the application, while the cache is intentionally rebuilt after a restart.

## Testing Summary

All tests were done manually with Swagger and an `.http` file.

| Area | Test | Result |
|---|---|---|
| Authentication | Register and login for User and Manager | 201 and JWT returned |
| Access control | Requests without token | 401 |
| Access control | User token on GET and POST (inventory and orders) | 200 / 201 |
| Role restriction | User token on DELETE | 403 |
| Role restriction | Manager token on DELETE (inventory and order) | 204 |
| Workflow | Create orders with items, list orders with items | Items returned with `Include` |
| Caching | Two consecutive inventory GETs | MISS, then HIT with lower time |
| Cache invalidation | POST order, then GET inventory | New item appears immediately |

## Setup

1. Clone the repository and open the solution in Visual Studio.
2. Configure the JWT settings and the Manager password in local configuration (for example user secrets).
3. Apply migrations: `Update-Database` in the Package Manager Console.
4. Run the project and open Swagger at `https://localhost:7288/swagger`.
5. Log in with the seeded Manager account or register a new user, then authorize with the returned token.

## Key Design Decisions

- **SQLite and EF Core** keep the project simple and portable while still using real migrations.
- **Identity with JWT** provides stateless authentication that works with Swagger and Postman.
- **Role-based authorization** limits destructive actions to Managers.
- **Short cache expiry plus explicit invalidation** gives faster reads without serving outdated inventory.
- **`AsNoTracking` and `Include`** reduce overhead for read-only queries.

## AI Assistance

I used an AI assistant (Perplexity) during development for code review, caching and query optimization suggestions, and debugging. All suggestions were reviewed, tested and adapted by me before inclusion.

## Known Limitations

- The in-memory cache is per instance and is lost on restart. A distributed cache such as Redis would be needed for multiple servers.
- Some NuGet security advisories (NU1902 / NU1903) were reported for transitive packages and should be updated before production use.
