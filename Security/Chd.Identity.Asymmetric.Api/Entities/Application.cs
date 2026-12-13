using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Chd.Identity.Asymmetric.Api.Entities;

[Table("application")]
public partial class Application
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("ip")]
    public string? Ip { get; set; }

    [Column("port")]
    public string? Port { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Column("ticket_expiration_second")]
    public int? TicketExpirationSecond { get; set; }

    [InverseProperty("Application")]
    public virtual ICollection<ApplicationUserRole> ApplicationUserRoles { get; set; } = new List<ApplicationUserRole>();
}
