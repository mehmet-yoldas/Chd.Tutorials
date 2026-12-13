using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Chd.Identity.Asymmetric.Api.Entities;

[Table("authentication_type")]
public partial class AuthenticationType
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;

    [InverseProperty("AuthenticationType")]
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
