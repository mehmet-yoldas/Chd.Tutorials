# Chd Identity Server

This screen edits the rows in `service_authorization_db`. The schema and the seed rows are the migrations from `Library.Security.IdentityServer`. `AddMigration` applies them on the tutorial PostgreSQL server (port 3333).

`EntityGenerator.bat` scaffolds `ServiceAuthorizationDBContext` from that database. The running API uses the same context from [Chd.Common](https://www.nuget.org/packages/Chd.Common).

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **10**. Docker Desktop must be running. The launcher starts PostgreSQL.

| What | Address |
|---|---|
| Chd Identity Server | http://localhost:3365 |
| Identity API | http://localhost:3364 |
| Office doors | http://localhost:3363 |

The password is the same as the name. Application `Office`. `admin` opens every page. `clerk` opens Orders, `accountant` Payroll, `keeper` Supplies, `desk` Notices, and `lead` Orders and Payroll. `reader` can see Notices and cannot add or edit a row. Office doors asks `POST /TokenBuilder/login` for the token. Add a user or change a role here, then sign in on the office screen again.
