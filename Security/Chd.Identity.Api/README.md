# Chd Identity Server

This screen edits the rows in `service_authorization_db`. The schema and the seed rows are the migrations from `Library.Security.IdentityServer`. `AddMigration` applies them on the tutorial PostgreSQL server (port 3333).

`EntityGenerator.bat` scaffolds `ServiceAuthorizationDBContext` into `Entities`. The API reads and edits those entities.

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **10**. Docker Desktop must be running. The launcher starts PostgreSQL.

| What | Address |
|---|---|
| Chd Identity Server | http://localhost:3365 |
| Identity API | http://localhost:3364 |
| Office doors | http://localhost:3363 |

The password is the same as the name. Application `Office`. `admin` opens every page. `selman` opens Orders, `selim` Payroll, and `taha` Supplies. `munibe` can see Notices and cannot add or edit a row. Office doors asks `POST /TokenBuilder/login` for the token. Add a user or change a role here, then sign in on the office screen again.
