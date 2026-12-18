# 🐾 Adopt-A-Pet

**A pet adoption platform built with ASP.NET Core MVC, .NET 10, and Microsoft SQL Server.**

Adopt-A-Pet connects people offering animals for adoption with people looking for a new companion. Visitors can explore available pets, while registered users can publish listings, apply to adopt, save favorites, and report problematic content. Pet owners manage applications, and administrators oversee listing moderation.

The application was originally developed for **SoftUni ASP.NET Fundamentals** and expanded into a more complete, layered solution for the **SoftUni ASP.NET Advanced — October 2026** individual project.

## Features

### Pet discovery and ownership

- Browse available pets with **search, filtering, and pagination**.
- View detailed profiles with photographs, species, breed, age, description, and location.
- Register and sign in using **ASP.NET Core Identity**.
- Create, edit, and manage personal pet listings in **My Pets**.
- Save available pets to **My Favorites** and remove them from the favorites list. Pet Details indicates when a pet is already saved.

### Adoption workflow

1. An authenticated user applies to adopt another owner's available pet.
2. The applicant can track requests and cancel a pending application.
3. The pet owner reviews incoming requests and approves or rejects them.
4. Approving a request marks the pet as **Adopted** and prevents further applications.
5. The application's services validate ownership, availability, and permitted status changes.



### Reports and administration

- Authenticated users can report another owner's available listing, selecting a reason and optionally providing details.
- Duplicate pending reports for the same reporter and pet are prevented.
- Administrators access a dedicated **MVC Administration Area** with a dashboard and listing-management tools.
- Administrators can **dismiss** reports or **resolve and hide** a reported listing.
- Hiding a listing also rejects its pending adoption requests and resolves outstanding pending reports.
- Moderation changes are coordinated through service-layer rules, database transactions, and concurrency safeguards.

### User experience

- Responsive interface built with **Razor Views, Bootstrap, CSS, and JavaScript**.
- Consistent green visual theme, paw-print background, custom home-page artwork, and redesigned footer.
- Friendly custom **404 Not Found** and **500 Error** pages.
- Validation messages and feedback for important user actions.

### Recent Enhancements

- **User registration and profiles:** Extended registration and profile management with personal information, including first name, last name, and optional phone number.

- **Adoption request contact options:** Applicants can use their profile phone number, provide an alternative number, or leave the contact phone optional. Includes validation and automated tests.

## Technology stack

| Area | Technologies |
|---|---|
| Language and framework | C#, .NET 10, ASP.NET Core MVC |
| Views and frontend | Razor Views, Identity UI, Bootstrap, HTML, CSS, JavaScript |
| Authentication and authorization | ASP.NET Core Identity and role-based authorization |
| Data access | Entity Framework Core, SQL Server, migrations |
| Application structure | Layered architecture, dependency injection, service interfaces, DTOs |
| Automated testing | xUnit, ASP.NET Core integration testing, SQLite in-memory databases, Coverlet coverage collection |
| Source control | Git and GitHub |

## Architecture

The solution separates presentation, application logic, data persistence, and shared definitions. MVC controllers handle HTTP requests and delegate business operations to injected services. Services enforce validation and workflow rules, while EF Core manages database access.

```text
Browser / Razor UI
        |
        v
ASP.NET Core MVC Controllers
        |
        v
Service Contracts and DTOs
        |
        v
Application Services and Business Rules
        |
        v
EF Core ApplicationDbContext
        |
        v
Microsoft SQL Server
```

### Solution projects

| Project | Responsibility |
|---|---|
| `AdoptAPet.Web` | MVC controllers, Razor views, Identity UI, routing, and the Admin Area |
| `AdoptAPet.Web.ViewModels` | View-specific models and form validation |
| `AdoptAPet.Web.Infrastructure` | Service registration, application infrastructure, and database/Identity seeding |
| `AdoptAPet.Services.Common` | Service interfaces, DTOs, results, and shared contracts |
| `AdoptAPet.Services.Core` | Pet, adoption, favorites, reporting, moderation, and statistics services |
| `AdoptAPet.Data` | EF Core database context, entity configurations, and migrations |
| `AdoptAPet.Data.Models` | Entities and domain enumerations |
| `AdoptAPet.Data.Common` | Shared database-related definitions and validation constants |
| `AdoptAPet.GCommon` | Application-wide constants and shared definitions |
| `AdoptAPet.Services.Core.Tests` | Business logic and service tests |
| `AdoptAPet.Web.Tests` | Web-layer and controller tests |
| `AdoptAPet.IntegrationTests` | HTTP pipeline, authorization, workflow, and persistence integration tests |

### Domain entities

The main domain is modeled by five entities:

| Entity | Purpose |
|---|---|
| `ApplicationUser` | Identity account and relationships to owned pets and user actions |
| `Pet` | Adoption listing, owner, profile, and availability |
| `AdoptionRequest` | Application submitted by a prospective adopter |
| `PetFavorite` | Saved pet belonging to a user |
| `PetReport` | Reported listing, reason, reporter, and moderation state |

Important states include **Available / Adopted / Hidden** for pets and **Pending / Approved / Rejected / Cancelled** for adoption requests.

### Design principles

- **Separation of concerns:** controllers, services, view models, and data entities have distinct responsibilities.
- **Dependency injection:** controllers depend on service abstractions rather than constructing service implementations directly.
- **Structured service results:** expected failures, including validation and authorization errors, are returned consistently.
- **EF Core configurations:** entity relationships and database constraints are managed in the persistence layer.
- **Transactional moderation:** related adoption requests and reports are updated consistently when a pet is hidden.
- **Concurrency control:** report-status concurrency tokens and database constraints protect moderation workflows.

## Run the application locally

### Prerequisites

- **.NET 10 SDK**
- **Microsoft SQL Server**, SQL Server Express, or LocalDB
- Visual Studio with ASP.NET development support, or a compatible .NET IDE
- **EF Core CLI tools** (`dotnet-ef`) if applying migrations from the terminal

### 1. Get the Advanced project

Clone the `advanced` branch, which contains the ASP.NET Advanced implementation:

```powershell
git clone --branch advanced --single-branch https://github.com/Cobretti-BG/AdoptAPet.git
cd AdoptAPet
dotnet restore AdoptAPet.slnx
```

Open `AdoptAPet.slnx` in Visual Studio if using the IDE.

### 2. Configure the database and administrator

The application reads configuration from ASP.NET Core, including **.NET User Secrets** in Development. Run the following commands from the repository root, replacing the example values with your local settings:

```powershell
dotnet user-secrets set "ConnectionStrings:SqlServerConnection" "Server=.\SQLEXPRESS;Database=AdoptAPetDb;Trusted_Connection=True;TrustServerCertificate=True" --project AdoptAPet.Web

dotnet user-secrets set "AdminSeed:Email" "local.admin@example.test" --project AdoptAPet.Web
dotnet user-secrets set "AdminSeed:Password" "YOUR_STRONG_ADMIN_PASSWORD" --project AdoptAPet.Web
```

`AdminSeed:Email` and `AdminSeed:Password` are required for normal application startup. The configured administrator is separate from the optional demo administrator described below.

Passwords must meet the configured Identity rules: **at least eight characters**, including uppercase and lowercase letters, a digit, and a non-alphanumeric character.

### 3. Apply database migrations

With SQL Server available and the connection string configured, run:

```powershell
dotnet ef database update --project AdoptAPet.Data --startup-project AdoptAPet.Web
```

This applies the EF Core migrations to the configured SQL Server database.

### 4. Enable demo sign-in accounts

The application includes development-only demonstration accounts for exploring both pet-owner and administrator workflows. Configure two passwords through User Secrets:

```powershell
dotnet user-secrets set "DemoSeed:OwnerPassword" "YOUR_CHOSEN_OWNER_PASSWORD" --project AdoptAPet.Web
dotnet user-secrets set "DemoSeed:AdminPassword" "YOUR_CHOSEN_DEMO_ADMIN_PASSWORD" --project AdoptAPet.Web
```

The three demo owners use the same configured owner password. The demo administrator uses the separate admin password. Both settings must be provided to activate demo login seeding.

### 5. Start the website

```powershell
dotnet run --project AdoptAPet.Web --launch-profile https
```

In Development, startup creates the demonstration data without duplicating existing seeded records. The website can also be explored by registering a new account.

## Demo data and examiner accounts

In the **Development** environment, the database is populated with **25 example pets** assigned to three owners: **10 dogs, 8 cats, 3 rabbits, 3 birds, and 1 guinea pig**. Listings include descriptive profiles and photographs hosted as JPG images under a shared `/adopt-a-pet/` directory.

All 25 example pets initially have **Available** status, allowing adoption workflows to be demonstrated with the seeded accounts.

| Account | Role | Existing listings |
|---|---|---:|
| `demo.owner1@adoptapet.example` | Pet owner | 9 |
| `demo.owner2@adoptapet.example` | Pet owner | 8 |
| `demo.owner3@adoptapet.example` | Pet owner | 8 |
| `demo.admin@adoptapet.example` | Administrator | — |

**Passwords are not included in the repository.** They are set locally using the User Secrets commands above. On an existing database, the seeder does not replace a password already assigned to a demo account.

Role and primary-administrator seeding runs outside the automated `Testing` environment. **Demo account and pet seeding runs only in Development**, and repeat startup does not create duplicate demo data. The photographs are hosted externally, so an internet connection is needed to display them.

### Suggested evaluation walkthrough

1. Browse the pet catalog, use search or filters, navigate pages, and open a listing.
2. Sign in as **Owner 1** and open **My Pets** to inspect and manage existing listings.
3. Sign in as **Owner 2** to favorite an Owner 1 pet and submit an adoption application.
4. Return to **Owner 1** to approve or reject the received request and observe the resulting state.
5. Use another owner account to report an available listing belonging to someone else.
6. Sign in as the **demo administrator** to review reports, dismiss one, or resolve a report by hiding its listing.
7. Check that regular users cannot access administrator-only pages.

## Validation and security

Adopt-A-Pet applies validation and access checks at multiple layers:

- **Input validation:** data annotations on form models, client-side validation, and server-side service validation.
- **Authorization:** Identity authentication, owner-specific permissions, and Administrator role restrictions.
- **Request protection:** global automatic anti-forgery validation for unsafe HTTP methods.
- **Output encoding:** Razor encodes displayed text to reduce cross-site scripting risks.
- **Database access:** EF Core LINQ queries and relational constraints rather than SQL built from untrusted input.
- **Workflow integrity:** checks for duplicate applications/reports, invalid state transitions, and unauthorized modifications.
- **Consistency:** transaction handling and concurrency checks in moderation operations.
- **Error handling:** custom 404/500 pages, with production exception details not exposed to visitors.

Demo credentials are intentionally configurable rather than committed. **Development mode and demo accounts should not be exposed as a public production deployment.**

## Automated tests and code coverage

The solution includes unit, web-layer, and integration tests covering successful actions, validation failures, access restrictions, adoption states, favorites, report handling, and moderation behavior. Integration tests use isolated SQLite in-memory databases where appropriate.

At the last recorded verification checkpoint:

| Metric | Result |
|---|---:|
| Automated tests passing | **222** |
| Service-layer line coverage | **78.71%** |
| Service-layer branch coverage | **70.14%** |

Run the complete test suite:

```powershell
dotnet test AdoptAPet.slnx
```

Collect service test coverage:

```powershell
dotnet test AdoptAPet.Services.Core.Tests --collect:"XPlat Code Coverage"
```

Coverage output is generated under `AdoptAPet.Services.Core.Tests/TestResults/`. The percentages above represent the recorded service-layer measurement rather than an automatically updated badge.

## Repository

**SoftUni:** ASP.NET Advanced — October 2026 individual project  
**Source code:** [Cobretti-BG/AdoptAPet](https://github.com/Cobretti-BG/AdoptAPet/tree/advanced)  
**Implementation branch:** `advanced`
