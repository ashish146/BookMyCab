# BookMyCab — Cab Booking & Rental Web Application

A production-quality ASP.NET Core 10 MVC cab booking and rental web application.

---

## Prerequisites

### 1. .NET SDK
- .NET 10.0 SDK — [Download](https://dotnet.microsoft.com/download/dotnet/10.0)

### 2. SQL Server
- SQL Server 2019 or later with **Mixed Mode Authentication enabled**
- `sa` login must be enabled with password `Admin@1234`
- Server name in connection string is `DEV` — change to match your instance (e.g. `localhost` or `.\SQLEXPRESS`)

#### Enable `sa` Login in SSMS
1. In SSMS, right-click your server → Properties → Security → select **SQL Server and Windows Authentication mode**
2. Expand Security → Logins → right-click `sa` → Properties → set password to `Admin@1234` → enable login
3. Restart the SQL Server service

#### If your server is a named instance
Edit `BookMyCab.Web/appsettings.json` and change:
```json
"Server=DEV;"
```
to e.g.:
```json
"Server=DEV\\SQLEXPRESS;"
```

---

## How to Run

```bash
# 1. Clone / extract the project
cd BookMyCab

# 2. Apply database migrations (creates BookMyCabDB and all tables)
dotnet ef database update --project BookMyCab.Infrastructure --startup-project BookMyCab.Web

# 3. Run the application
cd BookMyCab.Web
dotnet run
```

The app will be available at: **https://localhost:5001** (or the port shown in terminal output).

On first startup, seed data is automatically applied if the database is empty.

---

## Test Credentials

| Role     | Email                        | Password      |
|----------|------------------------------|---------------|
| Admin    | admin@bookmycab.com          | Admin@1234    |
| Driver 1 | rahul@bookmycab.com          | Driver@123    |
| Driver 2 | amit@bookmycab.com           | Driver@123    |
| Customer | priya@example.com            | Driver@123    |

Register a new Customer account from the Register page.

---

## Project Structure

```
BookMyCab/
├── BookMyCab.sln
├── BookMyCab.Domain/          # Entities, Enums
├── BookMyCab.Infrastructure/  # EF Core DbContext, Repositories, Migrations
├── BookMyCab.Application/     # Services, Interfaces, AutoMapper, PDF
└── BookMyCab.Web/             # MVC Controllers, Razor Views, wwwroot
    ├── Controllers/
    │   ├── HomeController.cs
    │   ├── AccountController.cs
    │   ├── BookingController.cs
    │   ├── RentalController.cs
    │   ├── DriverController.cs
    │   └── Admin/
    │       ├── DashboardController.cs
    │       ├── UsersController.cs
    │       ├── DriversController.cs
    │       ├── CabTypesController.cs
    │       ├── PackagesController.cs
    │       ├── CouponsController.cs
    │       ├── BookingsController.cs
    │       └── ReportsController.cs
    ├── Views/
    ├── ViewModels/
    └── wwwroot/
```

---

## End-to-End Test Scenarios

- [ ] **Register** — Visit `/Account/Register`, create a customer account
- [ ] **Login** — Login with customer credentials
- [ ] **Book a Cab** — Go to `/Booking/Create`, select locations on map, pick cab type, confirm
- [ ] **Apply Coupon** — Enter `FIRST50` or `FLAT100` during booking
- [ ] **View Bookings** — Check `/Booking/Index` for the booking
- [ ] **Driver Login** — Login as `rahul@bookmycab.com`
- [ ] **Driver Toggle Online** — Click toggle on driver dashboard
- [ ] **Driver Accept** — Accept pending ride request
- [ ] **Start Trip** — Click "Start Trip" button
- [ ] **End Trip** — Enter actual kilometers and complete
- [ ] **Customer Review** — Login as customer, go to booking details, submit a star rating
- [ ] **Admin Dashboard** — Login as admin, visit `/Admin`
- [ ] **Admin Approve Driver** — Approve the pending driver (Suresh Kumar)
- [ ] **Revenue Report** — Visit `/Admin/Reports/Revenue` and export CSV
- [ ] **Download Invoice** — From booking details page

---

## Tech Stack

| Layer         | Technology                                       |
|---------------|--------------------------------------------------|
| Backend       | ASP.NET Core 10 MVC, EF Core 10, LINQ           |
| Auth          | Cookie Authentication (no JWT)                   |
| Database      | SQL Server (BookMyCabDB)                         |
| ORM           | Entity Framework Core 10 (Code-First)            |
| Frontend      | Bootstrap 5.3, jQuery 3.7, Bootstrap Icons       |
| Maps          | Leaflet.js + OpenStreetMap + Nominatim           |
| Charts        | Chart.js                                         |
| Tables        | DataTables                                       |
| Alerts        | SweetAlert2, Toastr                              |
| PDF           | QuestPDF (Community)                             |
| Logging       | Serilog                                          |
| Password Hash | BCrypt.Net                                       |
| DI            | Built-in ASP.NET Core DI                         |

---

## Security Note

The SQL credentials in `appsettings.json` are for local development only.  
For production, use environment variables or .NET User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;..."
```

---

*BookMyCab — Your Ride, Our Commitment*
