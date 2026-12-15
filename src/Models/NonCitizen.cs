using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace giraf_core_v2.Models;

[Index(nameof(Email), IsUnique = true)] //To enforce UNIQUE constraint
public class NonCitizen : User
{
    public required string Email { get; set; }

    //Navigational property: The guardianships with this non-citizen as guardian. 
    public ICollection<Guardianship> Guardianships { get; } = [];

    //Navigational property: EmployeeRoles of the Non-Citizen - possibly within different organizations
    public ICollection<EmployeeRole> EmployeeRoles { get; } = [];
}

public class NonCitizenConfiguration : IEntityTypeConfiguration<NonCitizen>
{
    public void Configure(EntityTypeBuilder<NonCitizen> builder)
    {
        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<NonCitizen>(nonCitizen => nonCitizen.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}