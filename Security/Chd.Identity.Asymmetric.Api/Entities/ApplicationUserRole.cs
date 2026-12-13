using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Chd.Identity.Asymmetric.Api.Entities;

[Table("application_user_role")]
public partial class ApplicationUserRole
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("role_id")]
    public int RoleId { get; set; }

    [Column("application_id")]
    public int ApplicationId { get; set; }

    [ForeignKey("ApplicationId")]
    [InverseProperty("ApplicationUserRoles")]
    public virtual Application Application { get; set; } = null!;

    [ForeignKey("RoleId")]
    [InverseProperty("ApplicationUserRoles")]
    public virtual Role Role { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("ApplicationUserRoles")]
    public virtual User User { get; set; } = null!;
}
