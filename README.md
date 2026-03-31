# Klientų Valdymo Sistema / Client Management System

ASP.NET Core 9.0 Blazor aplikacija klientų duomenų valdymui su pašto indeksų automatizavimu.

## Funkcijos

- **Importuoti klientus** - JSON failo importas į MSSQL duomenų bazę (vengia dubliavimo)
- **Atnaujinti pašto indeksus** - automatinis pašto indeksų gavimas iš postit.lt API
- **Klientų sąrašas** - duomenų bazės įrašų atvaizdavimas
- **Veiksmų istorija** - visų operacijų logavimas duomenų bazėje

## Architektūra

Projektas naudoja švarios architektūros principus (Clean Architecture) su sluoksniavimu:

- **Models** - duomenų modeliai (Client, ActionLog)
- **Data** - Entity Framework Core DbContext
- **Repositories** - duomenų prieigos sluoksnis (LINQ užklausos)
- **Gateway** - išorinių API integracija (postit.lt)
- **Services** - verslo logikos sluoksnis
- **Components** - Blazor UI komponentai

```
┌─────────────────────┐
│   Blazor UI Layer   │
└──────────┬──────────┘
           │
┌──────────▼──────────┐
│  Services Layer     │
└──────┬───────┬──────┘
       │       │
   ┌───▼───┐ ┌▼────────┐
   │ Repos │ │ Gateway │
   └───┬───┘ └┬────────┘
       │      │
   ┌───▼───┐ ┌▼────────┐
   │ MSSQL │ │postit.lt│
   └───────┘ └─────────┘
```

## Reikalavimai (Prerequisites)

- **.NET 9 SDK** - [parsisiųsti](https://dotnet.microsoft.com/download/dotnet/9.0)
- **Microsoft SQL Server** (Express, Developer ar kita versija)
  - SQL Server 2019+ arba LocalDB
- **postit.lt API raktas** - [gauti čia](https://postit.lt/user/register/)

## Konfigūracija

### 1. Nukopijuokite konfigūracijos šabloną

```bash
copy appsettings.example.json appsettings.json
```

### 2. Redaguokite `appsettings.json`

Atnaujinkite šiuos parametrus:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=taskDb;Integrated Security=true;TrustServerCertificate=True;"
  },
  "PostIt": {
    "ApiUrl": "https://api.postit.lt/",
    "ApiKey": "jusu-postit-api-raktas-cia"
  }
}
```

**Prisijungimo eilutės pavyzdžiai:**

- LocalDB: `Server=(localdb)\\mssqllocaldb;Database=taskDb;Trusted_Connection=True;`
- SQL Server: `Server=localhost;Database=taskDb;User Id=sa;Password=YourPassword;TrustServerCertificate=True;`
- Windows Auth: `Server=.;Database=taskDb;Trusted_Connection=True;TrustServerCertificate=True;`

## Duomenų bazės sukūrimas

**Pasirinkite vieną iš metodų:**

### Metodas 1: Automatinis (rekomenduojama)

Aplikacija automatiškai sukurs duomenų bazę pirmo paleidimo metu naudojant `EnsureCreatedAsync()`.

Tiesiog paleiskite projektą (žr. "Projekto paleidimas" žemiau).

### Metodas 2: Rankiniu būdu (SQL skriptas)

Atidarykite SQL Server Management Studio (SSMS) arba Azure Data Studio ir paleiskite:

```bash
Scripts/CreateDatabase.sql
```

Skriptas:
- Sukuria `taskDb` duomenų bazę
- Sukuria `Clients` lentelę su unique constraint (Name + Address)
- Sukuria `ActionLogs` lentelę su foreign key į Clients
- Prideda indeksus greitesniam veikimui

### Metodas 3: EF Core Migrations (pažangus)

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Projekto paleidimas

### 1. Atkurti NuGet paketus

```bash
dotnet restore
```

### 2. Kompiliuoti projektą

```bash
dotnet build
```

### 3. Paleisti aplikaciją

```bash
dotnet run
```

Atidarykite naršyklėje: `https://localhost:7083` arba `http://localhost:5181`

## Naudojimas

### 1. Importuoti klientus

1. Eikite į **Klientai** puslapį (navigacijos meniu)
2. Spauskite **"Choose File"** ir pasirinkite JSON failą (pvz., `klientai.json`)
3. Spauskite **"Importuoti klientus"**
4. Sistema importuos klientus iš pasirinkto failo
5. Bus rodomas pranešimas su importuotų klientų skaičiumi
6. Dublikatai (pagal Name + Address) bus praleisti

**JSON failo formatas:**
```json
[
  {
    "Name": "UAB \"Gintarinė vaistinė\" fil. nr. 2",
    "Address": "Liepų al. 3-1B, Panevėžys",
    "PostCode": ""
  }
]
```

### 2. Atnaujinti pašto indeksus

1. **Klientai** puslapyje spauskite **"Atnaujinti pašto indeksus"**
2. Sistema kiekvienam klientui:
   - Išsiųs užklausą į postit.lt API su kliento adresu
   - Gautą pašto indeksą išsaugos duomenų bazėje
   - Užregistruos veiksmą `ActionLogs` lentelėje
3. Bus rodomas atnaujintų įrašų skaičius

### 3. Peržiūrėti klientų sąrašą

Klientų lentelėje matysite:
- Pavadinimą
- Adresą
- Pašto indeksą (jei gautas)

## Projekto struktūra

Clean Architecture su aiškiu sluoksniaviimu:

```
task/
├── klientai.json                      # Pavyzdinis JSON failas
├── appsettings.json                   # Konfigūracija (git ignored)
├── appsettings.example.json           # Konfigūracijos šablonas
├── Program.cs                         # DI registracija
├── DTOs/                              # Data Transfer Objects
│   ├── ClientDto.cs                   # JSON import/export
│   └── PostItResponseDto.cs           # API response mapping
├── Models/                            # Domain Entities
│   ├── Client.cs                      # EF entity
│   ├── ActionLog.cs                   # Audit log entity
│   └── PostCodeCache.cs               # Cache entity
├── Data/
│   └── AppDbContext.cs                # EF Core DbContext
├── Repositories/                      # Data Access Layer
│   ├── IClientRepository.cs
│   ├── ClientRepository.cs
│   ├── IActionLogRepository.cs
│   ├── ActionLogRepository.cs
│   ├── IPostCodeCacheRepository.cs
│   └── PostCodeCacheRepository.cs
├── Gateway/                           # External API Integration
│   ├── IPostItGateway.cs
│   └── PostItGateway.cs
├── Services/                          # Business Logic Layer
│   ├── IClientService.cs
│   └── ClientService.cs
├── Components/                        # Presentation Layer
│   ├── Pages/
│   │   └── Home.razor                 # Main UI (file upload + list)
│   └── Layout/
│       └── NavMenu.razor
└── Scripts/
    └── CreateDatabase.sql
```

## Technologijos

- **ASP.NET Core 9.0** - web framework
- **Blazor Server** - interaktyvus UI
- **Entity Framework Core 9.0** - ORM
- **Microsoft SQL Server** - duomenų bazė
- **postit.lt API** - pašto indeksų gavimas

## Veiksmų Logavimas

Visi veiksmai automatiškai registruojami `ActionLogs` lentelėje:

- **ClientCreated** - kai naujas klientas importuojamas
- **PostCodeUpdated** - kai pašto indeksas atnaujinamas

Kiekvienas įrašas turi:
- `ClientId` - susijusio kliento ID
- `Action` - veiksmo tipas
- `Details` - detali informacija
- `CreatedAt` - kada atlikta

## Troubleshooting

### Duomenų bazės prisijungimo klaida

Patikrinkite:
- Ar SQL Server veikia?
- Ar `appsettings.json` connection string teisingas?
- Ar turite reikiamas teises?

### postit.lt API klaida

Patikrinkite:
- Ar `PostIt:ApiKey` užpildytas `appsettings.json`?
- Ar neviršytas 100 užklausų per dieną limitas (nemokamam API)?
- Ar interneto ryšys veikia?

### Import nepavyksta

Patikrinkite:
- Ar `klientai.json` failas egzistuoja projekto šakniniame kataloge?
- Ar JSON failas turi teisingą formatą?

## Saugumas

⚠️ **SVARBU:**

- `appsettings.json` su tikrais duomenimis yra `.gitignore` sąraše
- Niekada necommitinkite tikrų API raktų ar connection string'ų
- Naudokite `appsettings.example.json` kaip šabloną kitiems

## Licencija

Šis projektas yra mokomasis pavyzdys.
