# Chd Identity Server

Bu ekran `service_authorization_db` içindeki satırları düzenler. Şema ve başlangıç satırları `Library.Security.IdentityServer` migration'larıdır. `AddMigration` bunları eğitimdeki PostgreSQL sunucusuna uygular (port 3333).

`EntityGenerator.bat`, bu veritabanından `Entities` klasörüne `ServiceAuthorizationDBContext` üretir. API bu entity'leri okur ve düzenler.

[English](README.md)

## Açmak

`Chd.Tutorials.Launcher` ile **10**'u seçin. Docker Desktop açık olmalıdır. Launcher PostgreSQL'i başlatır.

| Ne | Adres |
|---|---|
| Chd Identity Server | http://localhost:3365 |
| Kimlik API | http://localhost:3364 |
| Ofis kapıları | http://localhost:3363 |

Parola adın aynısıdır. Uygulama `Office`. `admin` her sayfayı açar. `selman` Orders, `selim` Payroll, `taha` Supplies. `munibe` Notices satırlarını görür, ekleyemez ve değiştiremez. Ofis kapıları token için `POST /TokenBuilder/login` çağırır. Burada bir kullanıcı ekleyin veya bir rolü değiştirin, sonra ofis ekranında yeniden girin.
