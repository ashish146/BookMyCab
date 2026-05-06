using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Infrastructure.Data;

public static class SeedData
{
    public static async Task SeedAsync(BookMyCabDbContext context)
    {
        await SeedTourPackagesAsync(context);
        await SeedServiceOfferingsAsync(context);
        await SeedExtraCabTypesAsync(context);
        await SeedBankAccountsAsync(context);

        if (await context.Users.AnyAsync()) return;

        var adminHash = BCrypt.Net.BCrypt.HashPassword("Admin@1234", BCrypt.Net.BCrypt.GenerateSalt(12));
        var driverHash = BCrypt.Net.BCrypt.HashPassword("Driver@123", BCrypt.Net.BCrypt.GenerateSalt(12));

        var admin = new User
        {
            FullName = "Super Admin",
            Email = "admin@bookmycab.com",
            PasswordHash = adminHash,
            Phone = "9000000001",
            Role = UserRole.Admin | UserRole.Driver | UserRole.Customer
        };

        var driver1User = new User { FullName = "Rahul Sharma", Email = "rahul@bookmycab.com", PasswordHash = driverHash, Phone = "9000000002", Role = UserRole.Driver };
        var driver2User = new User { FullName = "Amit Verma", Email = "amit@bookmycab.com", PasswordHash = driverHash, Phone = "9000000003", Role = UserRole.Driver };
        var driver3User = new User { FullName = "Suresh Kumar", Email = "suresh@bookmycab.com", PasswordHash = driverHash, Phone = "9000000004", Role = UserRole.Driver };
        var customerUser = new User { FullName = "Priya Singh", Email = "priya@example.com", PasswordHash = driverHash, Phone = "9000000005", Role = UserRole.Customer };

        context.Users.AddRange(admin, driver1User, driver2User, driver3User, customerUser);
        await context.SaveChangesAsync();

        var cabTypes = new List<CabType>
        {
            new() { Name = "Mini",   Description = "Affordable compact rides",    Capacity = 4,  BaseFare = 50,  PerKmRate = 8,  PerMinuteRate = 0.5m,  MinimumFare = 60,  IconClass = "bi-car-front",      IsAC = true,  HasWifi = false, HasCharging = false, HasMusic = false },
            new() { Name = "Sedan",  Description = "Comfortable sedans",          Capacity = 4,  BaseFare = 75,  PerKmRate = 12, PerMinuteRate = 0.75m, MinimumFare = 90,  IconClass = "bi-car-front-fill", IsAC = true,  HasWifi = false, HasCharging = true,  HasMusic = false },
            new() { Name = "SUV",    Description = "Spacious SUVs for groups",    Capacity = 7,  BaseFare = 100, PerKmRate = 16, PerMinuteRate = 1.0m,  MinimumFare = 120, IconClass = "bi-truck",          IsAC = true,  HasWifi = true,  HasCharging = true,  HasMusic = false },
            new() { Name = "Luxury", Description = "Premium luxury vehicles",     Capacity = 4,  BaseFare = 150, PerKmRate = 22, PerMinuteRate = 1.5m,  MinimumFare = 200, IconClass = "bi-gem",            IsAC = true,  HasWifi = true,  HasCharging = true,  HasMusic = true  },
        };
        context.CabTypes.AddRange(cabTypes);
        await context.SaveChangesAsync();

        var rentalPackages = new List<RentalPackage>
        {
            new() { CabTypeId = cabTypes[0].Id, Name = "Mini 4Hr/40Km", PackageType = RentalPackageType.Hourly, Duration = 4, IncludedKm = 40, Price = 400, ExtraKmRate = 8, ExtraHourRate = 80 },
            new() { CabTypeId = cabTypes[1].Id, Name = "Sedan Full Day", PackageType = RentalPackageType.Daily, Duration = 8, IncludedKm = 80, Price = 800, ExtraKmRate = 12, ExtraHourRate = 100 },
            new() { CabTypeId = cabTypes[2].Id, Name = "SUV Weekly", PackageType = RentalPackageType.Weekly, Duration = 7, IncludedKm = 700, Price = 5000, ExtraKmRate = 16, ExtraHourRate = 150 }
        };
        context.RentalPackages.AddRange(rentalPackages);

        var coupons = new List<Coupon>
        {
            new() { Code = "FIRST20", Description = "20% off your first ride (max ₹200)", IsPercentage = true, DiscountValue = 20, MaxDiscountAmount = 200, MinOrderAmount = 200, IsOneTimePerUser = true, ValidFrom = DateTime.UtcNow.AddDays(-30), ValidTo = DateTime.UtcNow.AddYears(1) },
            new() { Code = "FIRST50", Description = "50% off your first ride (max ₹100)", IsPercentage = true, DiscountValue = 50, MaxDiscountAmount = 100, MinOrderAmount = 100, UsageLimit = 1000, ValidFrom = DateTime.UtcNow.AddDays(-30), ValidTo = DateTime.UtcNow.AddYears(1) },
            new() { Code = "FLAT100", Description = "₹100 flat off on rides above ₹300", IsPercentage = false, DiscountValue = 100, MinOrderAmount = 300, ValidFrom = DateTime.UtcNow.AddDays(-30), ValidTo = DateTime.UtcNow.AddYears(1) }
        };
        context.Coupons.AddRange(coupons);
        await context.SaveChangesAsync();

        var drivers = new List<Driver>
        {
            new() { UserId = driver1User.Id, LicenseNumber = "DL1420200012345", Status = DriverStatus.Approved, OnlineStatus = OnlineStatus.Online, Rating = 4.5, TotalRatings = 20, ApprovedAt = DateTime.UtcNow },
            new() { UserId = driver2User.Id, LicenseNumber = "MH0220200054321", Status = DriverStatus.Approved, OnlineStatus = OnlineStatus.Offline, Rating = 4.2, TotalRatings = 15, ApprovedAt = DateTime.UtcNow },
            new() { UserId = driver3User.Id, LicenseNumber = "KA0320200098765", Status = DriverStatus.Pending, Rating = 0, TotalRatings = 0 }
        };
        context.Drivers.AddRange(drivers);
        await context.SaveChangesAsync();

        var vehicles = new List<Vehicle>
        {
            new() { DriverId = drivers[0].Id, CabTypeId = cabTypes[1].Id, Make = "Maruti", Model = "Swift Dzire", Color = "White", RegistrationNumber = "DL01AB1234", Year = 2022 },
            new() { DriverId = drivers[1].Id, CabTypeId = cabTypes[2].Id, Make = "Toyota", Model = "Innova", Color = "Silver", RegistrationNumber = "MH02CD5678", Year = 2021 },
            new() { DriverId = drivers[2].Id, CabTypeId = cabTypes[0].Id, Make = "Tata", Model = "Tiago", Color = "Blue", RegistrationNumber = "KA03EF9012", Year = 2023 }
        };
        context.Vehicles.AddRange(vehicles);
        await context.SaveChangesAsync();
    }

    private static async Task SeedExtraCabTypesAsync(BookMyCabDbContext context)
    {
        var extra = new[]
        {
            ("Hatchback",       "Budget compact rides for solo & couples",          5,  40m,  7m,  0.4m, 50m,  "bi-car-front",      true,  false, false, false),
            ("7-Seater",        "Maruti Ertiga / Kia Carens — great for families",  7,  90m, 14m,  0.9m, 110m, "bi-people-fill",    true,  false, true,  false),
            ("Innova Crysta",   "Premium 7-seater — long trips in comfort",         7, 130m, 18m,  1.2m, 160m, "bi-car-front-fill", true,  true,  true,  true ),
            ("Tempo Traveller", "12-seater for groups, pilgrimages & events",       12, 200m, 25m,  1.8m, 250m, "bi-bus-front-fill", true,  false, true,  false),
        };
        foreach (var (name, desc, cap, base_, km, min, minFare, icon, isAC, wifi, charging, music) in extra)
        {
            var existing = await context.CabTypes.FirstOrDefaultAsync(c => c.Name == name);
            if (existing == null)
            {
                context.CabTypes.Add(new CabType
                {
                    Name = name, Description = desc, Capacity = cap,
                    BaseFare = base_, PerKmRate = km, PerMinuteRate = min,
                    MinimumFare = minFare, IconClass = icon,
                    IsAC = isAC, HasWifi = wifi, HasCharging = charging, HasMusic = music
                });
            }
            else if (existing.Capacity != cap)
            {
                existing.Capacity = cap;
            }
        }
        await context.SaveChangesAsync();
    }

    private static async Task SeedTourPackagesAsync(BookMyCabDbContext context)
    {
        if (await context.TourPackages.AnyAsync()) return;

        var packages = new List<TourPackage>
        {
            new()
            {
                Name = "Kashi Darshan",
                ShortDescription = "Complete pilgrimage of Varanasi's sacred temples & ghats",
                Description = "Experience the divine city of Kashi with our curated full-day darshan package. Visit Kashi Vishwanath, witness the magnificent Ganga Aarti, explore ancient ghats, and pay respects at Sarnath — the birthplace of Buddhism.",
                Highlights = "Kashi Vishwanath Temple|Dashashwamedh Ghat Aarti|Manikarnika Ghat|Sarnath Stupa|Tulsi Manas Mandir|Sankat Mochan Hanuman Temple",
                CoveredPlaces = "Varanasi",
                BasePrice = 1499,
                DurationHours = 8,
                MaxPassengers = 6,
                IconClass = "bi-lamp",
                SortOrder = 1
            },
            new()
            {
                Name = "Ayodhya Darshan",
                ShortDescription = "Bless yourself at the birthplace of Lord Ram",
                Description = "Visit the sacred city of Ayodhya and witness the grandeur of the Ram Janmabhoomi temple. This package covers all major temples and religious sites in the holy city, offering a deeply spiritual experience.",
                Highlights = "Ram Janmabhoomi Temple|Hanuman Garhi|Kanak Bhavan|Dashrath Mahal|Saryu Ghat Aarti|Nageshwarnath Temple",
                CoveredPlaces = "Ayodhya",
                BasePrice = 1799,
                DurationHours = 8,
                MaxPassengers = 6,
                IconClass = "bi-heart-fill",
                SortOrder = 2
            },
            new()
            {
                Name = "Prayagraj Darshan",
                ShortDescription = "Seek blessings at the holy Triveni Sangam",
                Description = "Visit the sacred Triveni Sangam where Ganga, Yamuna and the mythical Saraswati meet. Explore the historic Allahabad Fort, Anand Bhavan and Akbar's landmark monuments.",
                Highlights = "Triveni Sangam|Boat Ride at Sangam|Allahabad Fort|Anand Bhavan|Hanuman Temple|Swaraj Bhawan",
                CoveredPlaces = "Prayagraj",
                BasePrice = 1699,
                DurationHours = 8,
                MaxPassengers = 6,
                IconClass = "bi-water",
                SortOrder = 3
            },
            new()
            {
                Name = "Vrindavan-Mathura Darshan",
                ShortDescription = "Pilgrimage to the land of Lord Krishna",
                Description = "Explore the birthplace of Lord Krishna in Mathura and the sacred groves of Vrindavan. Visit famous temples, witness evening aarti at Yamuna and experience the eternal bhakti of Braj Bhoomi.",
                Highlights = "Krishna Janmabhoomi|Banke Bihari Temple|ISKCON Vrindavan|Prem Mandir|Yamuna Aarti|Govardhan Parikrama",
                CoveredPlaces = "Mathura|Vrindavan",
                BasePrice = 2199,
                DurationHours = 10,
                MaxPassengers = 6,
                IconClass = "bi-star-fill",
                SortOrder = 4
            },
            new()
            {
                Name = "Vindhyachal Darshan",
                ShortDescription = "Seek the blessings of Maa Vindhyavasini Devi",
                Description = "Vindhyachal is one of the most revered Shakti Peethas in India. This package covers the divine triangle of Maa Vindhyavasini, Maa Kali Khoh and Maa Ashtabhuja — a must-do pilgrimage for devotees.",
                Highlights = "Vindhyavasini Devi Temple|Kali Khoh Temple|Ashtabhuja Temple|Ganges Ghat|Divine Triangle Parikrama",
                CoveredPlaces = "Vindhyachal|Mirzapur",
                BasePrice = 1299,
                DurationHours = 6,
                MaxPassengers = 6,
                IconClass = "bi-triangle-fill",
                SortOrder = 5
            },
            new()
            {
                Name = "Naimisharanya Darshan",
                ShortDescription = "Visit the sacred forest shrine of Naimisharanya",
                Description = "Naimisharanya, also called Nimsar, is the forest where the Puranas were first recited. This serene pilgrimage destination is home to the Chakra Teertha, Lalita Devi Temple and ancient forest groves.",
                Highlights = "Chakra Teertha|Lalita Devi Temple|Vyas Gaddi|Hanuman Garhi|Dadhichi Kund|Suta Gaddi",
                CoveredPlaces = "Naimisharanya|Sitapur",
                BasePrice = 1599,
                DurationHours = 8,
                MaxPassengers = 6,
                IconClass = "bi-tree-fill",
                SortOrder = 6
            },
        };
        context.TourPackages.AddRange(packages);
        await context.SaveChangesAsync();
    }

    private static async Task SeedServiceOfferingsAsync(BookMyCabDbContext context)
    {
        if (await context.ServiceOfferings.AnyAsync()) return;

        var services = new List<ServiceOffering>
        {
            new()
            {
                Name = "Airport Pickup & Drop",
                ShortDescription = "Timely cab service to/from the airport — flight tracking included",
                Description = "Never miss a flight again. Our airport transfer service ensures you reach the airport comfortably and on time. We track your flight schedule and adjust for delays, so your cab is always there when you need it.",
                Features = "Flight tracking & delay adjustment|Meet & greet at terminal|24/7 availability|Fixed transparent fares|All cab types available|Free waiting time up to 30 min",
                IconClass = "bi-airplane-fill",
                GradientStyle = "linear-gradient(135deg,#1a1f3c,#2d3561)",
                SortOrder = 1
            },
            new()
            {
                Name = "Railway Station Pickup & Drop",
                ShortDescription = "Hassle-free cab service to/from all railway stations",
                Description = "Arriving by train? Your cab will be ready when you step off. We cover all major railway stations in the city. Book in advance and relax — our driver will be waiting with your name placard at the station.",
                Features = "Train tracking & live updates|Meet & greet at platform exit|All major stations covered|No surge pricing|All cab types available|Free waiting time up to 20 min",
                IconClass = "bi-train-front-fill",
                GradientStyle = "linear-gradient(135deg,#0d3d6e,#1565c0)",
                SortOrder = 2
            },
            new()
            {
                Name = "Outstation One-Way",
                ShortDescription = "Comfortable intercity cab rides at flat per-km rates",
                Description = "Travel between cities in comfort without worrying about return fares. Our one-way outstation service covers all major routes. Choose from sedan, SUV or tempo traveller — perfect for families and groups.",
                Features = "No return fare charged|Experienced outstation drivers|AC vehicles only|Toll & state tax included|24/7 helpline support|Luggage assistance",
                IconClass = "bi-signpost-2-fill",
                GradientStyle = "linear-gradient(135deg,#1a5c2e,#28a745)",
                SortOrder = 3
            },
            new()
            {
                Name = "Corporate Travel",
                ShortDescription = "Professional fleet management for businesses & offices",
                Description = "Streamline your company's travel needs with our dedicated corporate cab service. Employee pickups, client transfers, and executive travel — all under one account with consolidated billing.",
                Features = "Dedicated account manager|GST invoices for all trips|Employee roster management|Pre-scheduled pickups|Priority booking support|Monthly billing options",
                IconClass = "bi-briefcase-fill",
                GradientStyle = "linear-gradient(135deg,#4a148c,#7b1fa2)",
                SortOrder = 4
            },
            new()
            {
                Name = "Pilgrimage & Tour",
                ShortDescription = "Curated religious & sightseeing packages across holy cities",
                Description = "Explore India's most sacred destinations with our specially designed pilgrimage cab packages. Experienced drivers who know the routes, temples and timings — giving you a worry-free spiritual journey.",
                Features = "Experienced local drivers|All-inclusive darshan packages|Flexible itinerary options|Group bookings welcome|Tempo Traveller for large groups|Hotel tie-ups available",
                IconClass = "bi-compass-fill",
                GradientStyle = "linear-gradient(135deg,#b71c1c,#e53935)",
                SortOrder = 5
            },
            new()
            {
                Name = "Wedding & Events",
                ShortDescription = "Premium decorated cab fleet for weddings & special occasions",
                Description = "Make your special occasion even more memorable with our wedding and event transportation service. We offer beautifully decorated vehicles, coordinated fleet management and VIP chauffeur service.",
                Features = "Decorated vehicles available|Fleet booking for guest transport|Punctual VIP chauffeurs|24 hr prior confirmation|All vehicle types available|Customised route planning",
                IconClass = "bi-balloon-heart-fill",
                GradientStyle = "linear-gradient(135deg,#f57f17,#ff8f00)",
                SortOrder = 6
            },
        };
        context.ServiceOfferings.AddRange(services);
        await context.SaveChangesAsync();
    }

    private static async Task SeedBankAccountsAsync(BookMyCabDbContext context)
    {
        if (await context.BankAccounts.AnyAsync()) return;

        context.BankAccounts.AddRange(
            new BankAccount
            {
                Name = "Cash Counter",
                AccountType = BankAccountType.Cash,
                Description = "Physical cash collections from customers",
                OpeningBalance = 0,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new BankAccount
            {
                Name = "UPI Collection",
                AccountType = BankAccountType.Digital,
                Description = "Payments received via UPI / digital wallets",
                OpeningBalance = 0,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new BankAccount
            {
                Name = "Bank Account",
                AccountType = BankAccountType.Bank,
                Description = "Card payments and bank transfers",
                OpeningBalance = 0,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        );
        await context.SaveChangesAsync();
    }
}
