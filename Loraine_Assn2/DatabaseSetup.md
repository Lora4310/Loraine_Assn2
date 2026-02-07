# Database Migration Commands

## To create the initial database migration and apply it:

### Using Package Manager Console (Visual Studio):
```
Add-Migration InitialCreate
Update-Database
```

### Using .NET CLI (Command Line):
```
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## If you need to reset the database:

### Package Manager Console:
```
Drop-Database
Update-Database
```

### .NET CLI:
```
dotnet ef database drop
dotnet ef database update
```

## If migrations folder doesn't exist, install EF tools:

### .NET CLI:
```
dotnet tool install --global dotnet-ef
```

## Verify your database connection:
Check that SQL Server (LocalDB) is running and the connection string in appsettings.json is correct.
