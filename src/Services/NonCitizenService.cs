using Microsoft.EntityFrameworkCore;

namespace giraf_core_v2.Services;

public enum NonCitizenServiceResult
{
    Success,
    OrganizationNotFound,
    ClassNotFound,
    CitizenNotFound,
    NonCitizenNotFound,
    Conflict,
    Ok,
    GuardianshipAlreadyExists,
    GuardianNotFound,
}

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
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);
        if (nonCitizen is null) return (HttpResponseType.NotFound, null);

        nonCitizen.FirstName = patchNonCitizen.FirstName ?? nonCitizen.FirstName;
        nonCitizen.LastName = patchNonCitizen.LastName ?? nonCitizen.LastName;
        nonCitizen.Username = patchNonCitizen.Username ?? nonCitizen.Username;
        nonCitizen.Email = patchNonCitizen.Email ?? nonCitizen.Email;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException) // unique index on Email/Username was violated
        {
            return (HttpResponseType.Conflict, null);
        }

        return (HttpResponseType.Ok, new GetNonCitizenResponseDTO
        {
            NonCitizenId = nonCitizen.Id,
            FirstName = nonCitizen.FirstName,
            LastName = nonCitizen.LastName,
            Email = nonCitizen.Email,
            Username = nonCitizen.Username
        });
    }

    public async Task<bool> DeleteNonCitizenAsync(int nonCitizenId)
    {
        // Fetch nonCitizen and delete
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);

        if (nonCitizen is null) { return false; }

        _db.NonCitizens.Remove(nonCitizen);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(HttpResponseType, GetNonCitizenResponseDTO?)> PostNonCitizenAsync(PostNonCitizenRequestDTO postNonCitizen)
    {
        var isNotUnique = await _db.NonCitizens.AnyAsync(nc => nc.Email == postNonCitizen.Email);

        // Return conflict if anyasync returns a conflict
        if (isNotUnique)
        {
            return (HttpResponseType.Conflict, null);
        }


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
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (HttpResponseType.Conflict, null);
        }

        GetNonCitizenResponseDTO responseNonCitizen = new()
        {
            NonCitizenId = createdNonCitizen.Id,
            FirstName = createdNonCitizen.FirstName,
            LastName = createdNonCitizen.LastName,
            Email = createdNonCitizen.Email,
            Username = createdNonCitizen.Username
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
        var employeeRole = await _db.EmployeeRoles
        .FirstOrDefaultAsync(r =>
            r.NonCitizenId == nonCitizenId &&
            r.OrganizationId == nonCitizenEmployeeRole.OrganizationId &&
            r.Role == nonCitizenEmployeeRole.Role);

        if (employeeRole is null)
        {
            return false;
        }

        _db.EmployeeRoles.Remove(employeeRole);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        return true;
    }

    public async Task<(NonCitizenServiceResult, GetNonCitizenEmployeeRolesResponseDTO?)> PostEmployeeRoleAsync(int nonCitizenId, NonCitizenEmployeeRoleRequestDTO nonCitizenEmployeeRole)
    {
        // TODO: Spørg gruppe 16 om org  og bruger checket er nødvendigt. Sker det ikke på DB niveau? 
        // TODO: returner DTO for den nye rolle i stedet for liste over alle brugerens roller
        // Check nonCitizen exists
        var nonCitizen = await _db.NonCitizens.FindAsync(nonCitizenId);

        if (nonCitizen is null)
        {
            return (NonCitizenServiceResult.CitizenNotFound, null);
        }

        // Check organization exists
        var organization = await _db.Organizations.FindAsync(nonCitizenEmployeeRole.OrganizationId);
        if (organization is null)
        {
            return (NonCitizenServiceResult.OrganizationNotFound, null);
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

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (NonCitizenServiceResult.Conflict, null);
        }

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
        return (NonCitizenServiceResult.Ok, new GetNonCitizenEmployeeRolesResponseDTO()
        {
            NonCitizenId = nonCitizen.Id,
            RoleOrganizationTuples = roleOrganizationTuples
        });
    }

    public async Task<(NonCitizenServiceResult, GetGuardianshipsResponseDTO?)> GetGuardianshipsAsync(int nonCitizenId)
    {
        bool nonCitizenExists = await _db.NonCitizens.AnyAsync(nc => nc.Id == nonCitizenId);

        if (!nonCitizenExists)
        {
            return (NonCitizenServiceResult.GuardianNotFound, null);
        }

        var guardianships = await _db.Guardianships.Where(g => g.GuardianId == nonCitizenId).ToListAsync(); // TODO: Vælger vi mere end nødvendigt her? Kan .Select() afgrænse data?

        List<int> citizens = [];

        // Add the citizens belonging to the specified guardian.
        foreach (var guardianship in guardianships)
        {
            citizens.Add(guardianship.CitizenId);
        }

        return (NonCitizenServiceResult.Success, new GetGuardianshipsResponseDTO
        {
            Guardianships = guardianships,
        });
    }

    public async Task<bool> DeleteGuardianshipAsync(int nonCitizenId, int citizenId)
    {
        // TODO: Tjek at guardian og barn findes. brug service enums. switch i endpoint.

        Guardianship? guardianship = await _db.Guardianships.FirstOrDefaultAsync(g => g.CitizenId == citizenId && g.GuardianId == nonCitizenId);

        if (guardianship is null)
        {
            return false;
        }

        _db.Guardianships.Remove(guardianship);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return false;
        }

        return true;
    }

    public async Task<(NonCitizenServiceResult, GetGuardianshipsResponseDTO?)> PostGuardianshipAsync(int nonCitizenId, PostGuardianshipRequestDTO guardianshipRequest)
    {

        // TODO: returner kun det nye guardianship

        // Check nonCitizen exists
        bool nonCitizenExists = await _db.NonCitizens.AnyAsync(nc => nc.Id == nonCitizenId);

        if (!nonCitizenExists)
        {
            return (NonCitizenServiceResult.GuardianNotFound, null);
        }

        Citizen? citizen = await _db.Citizens.FindAsync(guardianshipRequest.CitizenId);

        if (citizen is null)
        {
            return (NonCitizenServiceResult.CitizenNotFound, null);
        }

        // Check if guardianship already exists.
        var guardianshipExists = await _db.Guardianships.AnyAsync(
            g => g.CitizenId == guardianshipRequest.CitizenId &&
            g.GuardianId == nonCitizenId);

        if (guardianshipExists)
        {
            return (NonCitizenServiceResult.GuardianshipAlreadyExists, null);
        }

        var createdGuardianship = new Guardianship()
        {
            CitizenId = citizen.Id,
            Citizen = citizen,
            GuardianId = nonCitizenId,
            GuardianType = guardianshipRequest.GuardianType,
        };

        _db.Guardianships.Add(createdGuardianship);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (NonCitizenServiceResult.GuardianshipAlreadyExists, null);
        }

        // Find the updated list of guardianships.
        var guardianships = await _db.Guardianships.Where(g => g.GuardianId == nonCitizenId).ToListAsync();

        return (NonCitizenServiceResult.Success, new GetGuardianshipsResponseDTO() // TODO: Skal nok kun returnere det nye guardianship. Ingen grund til at få alt med.
        {
            Guardianships = guardianships,
        });
    }
}