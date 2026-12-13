@ECHO OFF
dotnet tool update --global dotnet-ef --version 10.0.11
dotnet ef dbcontext scaffold "Host=localhost;Port=3333;Database=service_authorization_db;Username=postgres;Password=postgres" Npgsql.EntityFrameworkCore.PostgreSQL -d -o Entities -n Chd.Identity.Asymmetric.Api.Entities --no-onconfiguring -f -c ServiceAuthorizationDBContext
