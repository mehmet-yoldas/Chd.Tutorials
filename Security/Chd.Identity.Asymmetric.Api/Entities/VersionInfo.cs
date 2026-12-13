using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Chd.Identity.Asymmetric.Api.Entities;

[Keyless]
[Table("VersionInfo")]
[Index("Version", Name = "UC_Version", IsUnique = true)]
public partial class VersionInfo
{
    public long Version { get; set; }

    [Column(TypeName = "timestamp without time zone")]
    public DateTime? AppliedOn { get; set; }

    [StringLength(1024)]
    public string? Description { get; set; }
}
