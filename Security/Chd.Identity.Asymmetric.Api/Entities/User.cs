using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Chd.Identity.Asymmetric.Api.Entities;

[Table("user")]
public partial class User
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("email")]
    public string Email { get; set; } = null!;

    [Column("password")]
    public string Password { get; set; } = null!;

    [Column("description")]
    public string Description { get; set; } = null!;

    [Column("authentication_type_id")]
    public int? AuthenticationTypeId { get; set; }

    [Column("actor")]
    public string? Actor { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<ApplicationUserRole> ApplicationUserRoles { get; set; } = new List<ApplicationUserRole>();

    [ForeignKey("AuthenticationTypeId")]
    [InverseProperty("Users")]
    public virtual AuthenticationType? AuthenticationType { get; set; }
}
