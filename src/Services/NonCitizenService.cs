using Microsoft.EntityFrameworkCore;

namespace giraf_core_v2.Services;

public class NonCitizenService(AppDbContext db)
{
    private readonly AppDbContext _db = db;

    // ---------- /nonCitizens ---------- \\

    // Fetch the NonCitizen by NonCitizenId from Route parameter
    public async Task<GetNonCitizenResponseDTO?> GetNonCitizenByIdAsync(int nonCitizenId)
    {
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId); // undersøg .select til data til DTO

        if (nonCitizen is null)
        {
            return null;
        }

        GetNonCitizenResponseDTO responseNonCitizen = new()
        {
            NonCitizenId = nonCitizen.Id,
            FirstName = nonCitizen.FirstName,
            LastName = nonCitizen.LastName,
            Email = nonCitizen.Email,
            Username = nonCitizen.Username
        };

        return responseNonCitizen;
    }

    public async Task<(HttpResponseType, GetNonCitizenResponseDTO?)> PatchNonCitizenAsync(int nonCitizenId, PatchNonCitizenRequestDTO patchNonCitizen)
    {
        // TODO: Fjern email og password checks her. Lav oneliners. Fjern username check.

        //----- Changes to NonCitizen relation -----\\
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);

        if (nonCitizen is null)

            return (HttpResponseType.NotFound, null);


        if (patchNonCitizen.FirstName is not null)

            nonCitizen.FirstName = patchNonCitizen.FirstName;

        if (patchNonCitizen.LastName is not null)

            nonCitizen.LastName = patchNonCitizen.LastName;

        if (patchNonCitizen.Username is not null)

            nonCitizen.Username = patchNonCitizen.Username;

        if (patchNonCitizen.Email is not null && await _db.NonCitizens.AnyAsync(nc => nc.Email == patchNonCitizen.Email) == false)
        {
            nonCitizen.Email = patchNonCitizen.Email;
        }
        else if (patchNonCitizen.Email is not null && await _db.NonCitizens.AnyAsync(nc => nc.Email == patchNonCitizen.Email) == true)
        {
            return (HttpResponseType.Conflict, null);
        }
        if (patchNonCitizen.NewPassword is not null && BCrypt.Net.BCrypt.Verify(patchNonCitizen.OldPassword, nonCitizen.Password) == true)
        {
            nonCitizen.Password = BCrypt.Net.BCrypt.HashPassword(patchNonCitizen.NewPassword, 12);
        }
        else if (patchNonCitizen.NewPassword is not null && BCrypt.Net.BCrypt.Verify(patchNonCitizen.OldPassword, nonCitizen.Password) == false)
        {
            return (HttpResponseType.Unauthorized, null);
        }


        // Save changes made to nonCitizen relation
        await _db.SaveChangesAsync();

        GetNonCitizenResponseDTO responseNonCitizen = new()
        {
            NonCitizenId = nonCitizen.Id,
            FirstName = nonCitizen.FirstName,
            LastName = nonCitizen.LastName,
            Email = nonCitizen!.Email,
            Username = nonCitizen.Username
        };

        return (HttpResponseType.Ok, responseNonCitizen);
    }

    public async Task<bool> DeleteNonCitizenAsync(int nonCitizenId)
    {
        // TODO: Optimér dette. Laver pt. dobbeltkald.
        // Fetch nonCitizen and delete
        if (await _db.NonCitizens.AnyAsync(nc => nc.Id == nonCitizenId))
        {
            var nonCitizen = await _db.NonCitizens
            .FindAsync(nonCitizenId);

            if (nonCitizen!.Id == nonCitizenId && nonCitizen is not null)
            {
                _db.NonCitizens.Remove(nonCitizen);
                await _db.SaveChangesAsync();
                return true;
            }
        }
        return false;
    }

    public async Task<(HttpResponseType, GetNonCitizenResponseDTO?)> PostNonCitizenAsync(PostNonCitizenRequestDTO postNonCitizen)
    {
        // TODO: emai lskal ikke tjekkes. Dto parametre skal heller ikke null checkes.

        var isNotUnique = await _db.NonCitizens.AnyAsync(nc => nc.Email == postNonCitizen.Email);

        if (isNotUnique == true)
        {
            return (HttpResponseType.Conflict, null);
        }

        if (
            postNonCitizen.FirstName is not null &&
            postNonCitizen.LastName is not null &&
            postNonCitizen.Email is not null &&
            postNonCitizen.Username is not null &&
            postNonCitizen.Password is not null
        )
        {
            // Create new instance of NonCitizen
            NonCitizen createdNonCitizen = new()
            {
                FirstName = postNonCitizen.FirstName,
                LastName = postNonCitizen.LastName,
                Username = postNonCitizen.Username,
                Password = BCrypt.Net.BCrypt.HashPassword(postNonCitizen.Password, 12),
                Email = postNonCitizen.Email
            };

            // Add the new nonCitizen instance to the db
            _db.NonCitizens.Add(createdNonCitizen);
            await _db.SaveChangesAsync(); // TODO: try catch her
        }

        //TODO: fiks unødvendig fetch og "!" check i DTO creation. 
        // Find created nonCitizen in db
        var nonCitizen = await _db.NonCitizens.FirstOrDefaultAsync(
            nc => nc.Username == postNonCitizen.Username &&
            nc.FirstName == postNonCitizen.FirstName &&
            nc.LastName == postNonCitizen.LastName &&
            nc.Email == postNonCitizen.Email
        );

        if (nonCitizen is null)
        {
            return (HttpResponseType.NotFound, null);
        }

        GetNonCitizenResponseDTO responseNonCitizen = new GetNonCitizenResponseDTO
        {
            NonCitizenId = nonCitizen!.Id,
            FirstName = nonCitizen.FirstName!,
            LastName = nonCitizen.LastName!,
            Email = nonCitizen.Email!,
            Username = nonCitizen.Username!
        };

        return (HttpResponseType.Ok, responseNonCitizen);
    }


    // ---------- /employeeRoles ---------- \\

    public async Task<GetNonCitizenEmployeeRolesResponseDTO?> GetEmployeeRolesAsync(int nonCitizenId)
    {
        // TODO: Revisit logic in regard to roles.
        bool nonCitizenExists = await _db.NonCitizens.AnyAsync(nc => nc.Id == nonCitizenId);

        if (!nonCitizenExists)
        {
            return null;
        }

        var employeeRoles = await _db.EmployeeRoles.Where(employeeRole => employeeRole.NonCitizenId == nonCitizenId).ToListAsync();

        // Select only the needed from employeeRole or else it would eagerly fetch FK fields.
        ICollection<string> roleOrganizationTuples = [];

        foreach (EmployeeRole employeeRole in employeeRoles)
        {
            var roleString = employeeRole.Role.ToString();
            var organizationIdText = employeeRole.OrganizationId.ToString();
            var roleOrganizationText = roleString + "|" + organizationIdText;
            roleOrganizationTuples.Add(roleOrganizationText);
        }

        return new GetNonCitizenEmployeeRolesResponseDTO
        {
            NonCitizenId = nonCitizenId,
            RoleOrganizationTuples = roleOrganizationTuples
        };
    }

    public async Task<bool> DeleteEmployeeRoleAsync(int nonCitizenId, NonCitizenEmployeeRoleRequestDTO nonCitizenEmployeeRole)
    {
        // TODO: kombiner employee role tjek og fetch. Try/catch på save changes.
        if (await _db.EmployeeRoles.AnyAsync(employeeRole =>
             employeeRole.NonCitizenId == nonCitizenId &&
             employeeRole.OrganizationId == nonCitizenEmployeeRole.OrganizationId &&
             employeeRole.Role == nonCitizenEmployeeRole.Role
             ))
        {
            var employeeRole = await _db.EmployeeRoles
            .FirstOrDefaultAsync(r =>
                r.NonCitizenId == nonCitizenId &&
                r.OrganizationId == nonCitizenEmployeeRole.OrganizationId &&
                r.Role == nonCitizenEmployeeRole.Role);

            if (
                employeeRole!.NonCitizenId == nonCitizenId &&
                employeeRole.OrganizationId == nonCitizenEmployeeRole.OrganizationId &&
                employeeRole.Role == nonCitizenEmployeeRole.Role &&
                employeeRole is not null
                )
            {
                _db.EmployeeRoles.Remove(employeeRole);
                await _db.SaveChangesAsync();
                return true;
            }
        }
        return false;
    }

    public async Task<(HttpResponseType, GetNonCitizenEmployeeRolesResponseDTO?)> PostEmployeeRoleAsync(int nonCitizenId, NonCitizenEmployeeRoleRequestDTO nonCitizenEmployeeRole)
    {
        // TODO: Spørg gruppe 16 om org  og bruger checket er nødvendigt. Sker det ikke på DB niveau? 
        // TODO: returner DTO for den nye rolle i stedet for liste over alle brugerens roller
        // Check nonCitizen exists
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);

        if (nonCitizen is null)
        {
            return (HttpResponseType.NotFound, null);
        }

        // Check organization exists
        var organization = await _db.Organizations.FindAsync(nonCitizenEmployeeRole.OrganizationId);
        if (organization is null)
        {
            return (HttpResponseType.NotFound, null);
        }

        var createdEmployeeRole = new EmployeeRole()
        {
            Role = nonCitizenEmployeeRole.Role,
            NonCitizenId = nonCitizen.Id,
            NonCitizen = nonCitizen,
            OrganizationId = nonCitizenEmployeeRole.OrganizationId,
            Organization = await _db.Organizations.FindAsync(nonCitizenEmployeeRole.OrganizationId)
        };

        _db.EmployeeRoles.Add(createdEmployeeRole);
        await _db.SaveChangesAsync(); //TODO: try catch her


        // TODO: ingen grund til at hente den igen.
        // Find the updated list of employeeRoles
        var employeeRoles = await _db.EmployeeRoles.Where(employeeRole => employeeRole.NonCitizenId == nonCitizenId).ToListAsync();

        // Select only the needed from employeeRole
        List<string> roleOrganizationTuples = [];

        foreach (var employeeRole in employeeRoles)
        {
            var roleString = employeeRole.Role.ToString();
            var organizationIdText = employeeRole.OrganizationId.ToString();
            var roleOrganizationText = roleString + "|" + organizationIdText;
            roleOrganizationTuples.Add(roleOrganizationText);
        }

        // Return in correct format
        return (HttpResponseType.Ok, new GetNonCitizenEmployeeRolesResponseDTO()
        {
            NonCitizenId = nonCitizen.Id,
            RoleOrganizationTuples = roleOrganizationTuples
        });
    }

    // ---------- /guardianships ---------- \\
    public async Task<GetGuardianshipsResponseDTO?> GetGuardianshipsAsync(int nonCitizenId)
    {
        //TODO: anyasync her.
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);

        if (nonCitizen is null)
        {
            return null;
        }

        var guardianships = await _db.Guardianships.Where(gs => gs.GuardianId == nonCitizenId).ToListAsync();

        //TODO Tilpas dette til den nye DTO når den re lavet.
        // Select the citizens belonging to the specified guardian
        List<int> citizens = [];
        foreach (var guardian in guardianships)
        {
            citizens.Add(guardian.CitizenId);
        }

        return new GetGuardianshipsResponseDTO
        {
            CitizenIds = citizens,
            NonCitizenId = nonCitizen.Id,
            Guardianships = guardianships,
        };
    }

    public async Task<bool> DeleteGuardianshipAsync(int nonCitizenId, GuardianshipRequestDTO guardianshipRequest)
    {
        // Fjern anyasync, brug find. Try catch på SaveChanges.
        if (await _db.Guardianships.AnyAsync(gs =>
             gs.CitizenId == guardianshipRequest.CitizenId &&
             gs.GuardianId == nonCitizenId
             ))
        {
            var guardianship = await _db.Guardianships
            .FindAsync(guardianshipRequest.CitizenId, nonCitizenId);

            if (
                guardianship is not null && guardianship.GuardianId == nonCitizenId &&
                guardianship.CitizenId == guardianshipRequest.CitizenId
                )
            {
                _db.Guardianships.Remove(guardianship);
                await _db.SaveChangesAsync();
                return true;
            }
        }
        return false;
    }

    public async Task<(HttpResponseType, GetGuardianshipsResponseDTO?)> PostGuardianshipAsync(int nonCitizenId, PostGuardianshipRequestDTO guardianshipRequest)
    {

        // TODO: findasync -> anyasync ved nonCitizen fetch
        // TODO: returner kun det nye guardianship

        // Check nonCitizen exists
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);

        if (nonCitizen is null)
        {
            return (HttpResponseType.NotFound, null);
        }

        var citizen = await _db.Citizens.AnyAsync(c => c.Id == guardianshipRequest.CitizenId);

        if (citizen == false)
        {
            return (HttpResponseType.NotFound, null);
        }

        var createdGuardianship = new Guardianship()
        {
            CitizenId = guardianshipRequest.CitizenId,
            GuardianId = nonCitizenId,
            GuardianType = guardianshipRequest.GuardianType,
        };

        _db.Guardianships.Add(createdGuardianship);
        await _db.SaveChangesAsync(); // TODO: try&catch

        // Find the updated list of citizens
        var guardianships = await _db.Guardianships.Where(gs => gs.GuardianId == nonCitizenId).ToListAsync();

        // Select only the needed from guardianships
        List<int> citizens = [];

        foreach (var guardian in guardianships)
        {
            citizens.Add(guardian.CitizenId);
        }

        // Return in correct format
        return (HttpResponseType.Ok, new GetGuardianshipsResponseDTO()
        {
            NonCitizenId = nonCitizen.Id,
            CitizenIds = citizens,
            Guardianships = guardianships,
        });
    }
}