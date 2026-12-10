namespace giraf_core_v2.Data.Seeding;

public class ImageSeeding : ISeeding
{
    public int SeedingPosition { get; init; } = 7;

    public void Seed(AppDbContext context)
    {
        if (context.Set<Image>().Any()) return;

        Citizen citizen = context.Set<Citizen>().First(user => user.Username == "mikkel123");
        Class citizenClass = context.Set<Class>().First(schoolClass => schoolClass.Name == "3.Y");
        Class schoolClass = context.Set<Class>().First(schoolClass => schoolClass.Name == "4.B");
        Class birkehoejenClass = context.Set<Class>().First(class_ => class_.Name == "1.A");
        Organization organization = context.Set<Organization>().First(org => org.Name == "Birkehøjen");

        Image[] images = [
            new()
            {
                TitleDa = "Æble",
                TitleEn = "Apple",
                Path = "images/apple.png",
                OriginApp = OriginApp.Foodplanner,
                OrganizationId = citizenClass.OrganizationId,
                CitizenId = citizen.Id,
                TicketId = "æble"
            },
            new()
            {
                TitleDa = "Bold",
                TitleEn = "Ball",
                Path = "images/ball.png",
                OriginApp = OriginApp.VTA,
                OrganizationId = schoolClass.OrganizationId,
                ClassId = schoolClass.Id,
                TicketId = "bold"
            },
            new()
            {
                TitleDa = "Cykel",
                TitleEn = "Bicycle",
                Path = "images/bicycle.png",
                OriginApp = OriginApp.VTA,
                OrganizationId = birkehoejenClass.OrganizationId,
                ClassId = birkehoejenClass.Id,
                TicketId = "cykel"
            }
        ];

        context.Set<Image>().AddRange(images);
        context.SaveChanges();
    }
}