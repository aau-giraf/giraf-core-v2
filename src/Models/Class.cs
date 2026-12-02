using Microsoft.EntityFrameworkCore;

namespace giraf_core_v2.Models;

public class Class
{
    public int Id { get; init; }
    public required string Name { get; set; }

    public int OrganizationId { get; init; }
    
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public Organization? Organization { get; init; }

    //Navigational property for citizens belonging to a class
    public ICollection<Citizen> Citizens { get; } = [];

    //Navigational property: (class, non-citizen-role) pairs related to this class
    public ICollection<ClassEmployeeRole> EmployeeRoles { get; } = [];

    //Navigational property: images related to this class
    public ICollection<Image> Images { get; } = [];
}