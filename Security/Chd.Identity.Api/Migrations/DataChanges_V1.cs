using FluentMigrator;

namespace Library.Security.IdentityServer.Migrations.DataChanges
{
    [Migration(1000000, "Mehmet Yoldaş")]
    public class DataChanges_V1_AuthenticationTypes : Migration
    {
        public override void Down()
        {
        }

        public override void Up()
        {
            Insert.IntoTable("authentication_type").Row(new { name = "LDAP" });
            Insert.IntoTable("authentication_type").Row(new { name = "Custom" });
        }
    }

    [Migration(1000001, "Mehmet Yoldaş")]
    public class DataChanges_V1_Users : Migration
    {
        public override void Down()
        {
        }

        public override void Up()
        {
            Insert.IntoTable("user").Row(new
            {
                name = "admin",
                email = "admin@office.local",
                password = "admin".ToMd5(),
                description = "Opens every door",
                authentication_type_id = 2,
                actor = "user"
            });
            Insert.IntoTable("user").Row(new
            {
                name = "clerk",
                email = "clerk@office.local",
                password = "clerk".ToMd5(),
                description = "Opens orders",
                authentication_type_id = 2,
                actor = "user"
            });
            Insert.IntoTable("user").Row(new
            {
                name = "accountant",
                email = "accountant@office.local",
                password = "accountant".ToMd5(),
                description = "Opens payroll",
                authentication_type_id = 2,
                actor = "user"
            });
            Insert.IntoTable("user").Row(new
            {
                name = "keeper",
                email = "keeper@office.local",
                password = "keeper".ToMd5(),
                description = "Opens supplies",
                authentication_type_id = 2,
                actor = "user"
            });
            Insert.IntoTable("user").Row(new
            {
                name = "desk",
                email = "desk@office.local",
                password = "desk".ToMd5(),
                description = "Opens notices",
                authentication_type_id = 2,
                actor = "user"
            });
            Insert.IntoTable("user").Row(new
            {
                name = "lead",
                email = "lead@office.local",
                password = "lead".ToMd5(),
                description = "Opens orders and payroll",
                authentication_type_id = 2,
                actor = "user"
            });
            Insert.IntoTable("user").Row(new
            {
                name = "reader",
                email = "reader@office.local",
                password = "reader".ToMd5(),
                description = "Views notices",
                authentication_type_id = 2,
                actor = "user"
            });
        }
    }

    [Migration(1000002, "Mehmet Yoldaş")]
    public class DataChanges_V1_Roles : Migration
    {
        public override void Down()
        {
        }

        public override void Up()
        {
            Insert.IntoTable("role").Row(new
            {
                name = "Orders",
                description = "Create and edit orders"
            });
            Insert.IntoTable("role").Row(new
            {
                name = "Payroll",
                description = "Create and edit payroll rows"
            });
            Insert.IntoTable("role").Row(new
            {
                name = "Supplies",
                description = "Create and edit supply rows"
            });
            Insert.IntoTable("role").Row(new
            {
                name = "Notices",
                description = "Create and edit notices"
            });
            Insert.IntoTable("role").Row(new
            {
                name = "Reader",
                description = "View notices"
            });
        }
    }

    [Migration(1000003, "Mehmet Yoldaş")]
    public class DataChanges_V1_Application : Migration
    {
        public override void Down()
        {
        }

        public override void Up()
        {
            Insert.IntoTable("application").Row(new
            {
                name = "Office",
                description = "Office doors",
                ticket_expiration_second = 480
            });
        }
    }

    [Migration(1000004, "Mehmet Yoldaş")]
    public class DataChanges_V1_Grants : Migration
    {
        public override void Down()
        {
        }

        public override void Up()
        {
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 1, role_id = 1 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 1, role_id = 2 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 1, role_id = 3 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 1, role_id = 4 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 2, role_id = 1 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 3, role_id = 2 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 4, role_id = 3 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 5, role_id = 4 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 6, role_id = 1 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 6, role_id = 2 });
            Insert.IntoTable("application_user_role").Row(new { application_id = 1, user_id = 7, role_id = 5 });
        }
    }
}
