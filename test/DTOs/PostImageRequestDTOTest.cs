using System.ComponentModel.DataAnnotations;

namespace giraf_core_v2.Tests.DTOs;

public class PostImageRequestDTOTest(ITestOutputHelper output) : TestBase(output)
{
    private readonly ImageSeeder _imageSeeder = new();

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void Validate_OneOwnerIdIsSet_Passes(bool hasCitizenId, bool hasClassId, bool hasOrganizationId)
    {
        var imageRequest = new PostImageRequestDTO
        {
            TitleEn = "aName",
            FileData = [1, 2, 3],
            FileName = "timmyTurner.png",
            CitizenId = hasCitizenId ? 1 : null,
            ClassId = hasClassId ? 1 : null,
            OrganizationId = hasOrganizationId ? 1 : null,
            OriginApp = OriginApp.Foodplanner,
        };
        Assert.Empty(imageRequest.Validate(new ValidationContext(imageRequest)));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void Validate_MultipleOwnerIdsAreSet_Fails(bool hasCitizenId, bool hasClassId, bool hasOrganizationId)
    {
        var imageRequest = new PostImageRequestDTO
        {
            TitleEn = "aName",
            FileData = [1, 2, 3],
            FileName = "timmyTurner.png",
            CitizenId = hasCitizenId ? 1 : null,
            ClassId = hasClassId ? 1 : null,
            OrganizationId = hasOrganizationId ? 1 : null,
            OriginApp = OriginApp.Foodplanner,
        };
        Assert.Single(imageRequest.Validate(new ValidationContext(imageRequest)));
    }

    [Theory]
    [InlineData("jpeg")]
    [InlineData("jpg")]
    [InlineData("png")]
    [InlineData("heic")]
    [InlineData("webp")]
    public void Validate_FileExtensionIsAllowed_Passes(string fileExtension)
    {
        var imageRequest = _imageSeeder.CreateRequestBody(Seed, new(CitizenId: null, ClassId: null, FileExtension: fileExtension));
        Assert.Empty(imageRequest.Validate(new ValidationContext(imageRequest)));
    }

    [Fact]
    public void Validate_FileExtensionIsNotAllowed_Fails()
    {
        var imageRequest = _imageSeeder.CreateRequestBody(Seed, new(CitizenId: null, ClassId: null));
        Assert.Single(imageRequest.Validate(new ValidationContext(imageRequest)));
    }

    [Fact]
    public void Validate_OwnerAndFileAreInvalid_ReturnsMultipleErrors()
    {
        var imageRequest = _imageSeeder.CreateRequestBody(Seed, new());
        var results = imageRequest.Validate(new ValidationContext(imageRequest)).ToList();
        Assert.Multiple(() =>
        {
            Assert.Equal(2, results.Count);
            Assert.Contains(results, r => r.MemberNames.Contains(nameof(PostImageRequestDTO)));
            Assert.Contains(results, r => r.MemberNames.Contains(nameof(PostImageRequestDTO.FileName)));
        });
    }

    // ---------- Danish letters (æøå) and emoji ---------- \\

    [Theory]
    [InlineData("rødgrød.png")]
    [InlineData("æble🍎.jpg")]
    [InlineData("🦒.webp")]
    [InlineData("ÅSE ØRSTED.JPEG")]
    public void Validate_FileNameContainsDanishLettersAndEmoji_Passes(string fileName)
    {
        var imageRequest = new PostImageRequestDTO
        {
            TitleDa = "Rødgrød med fløde 🍓",
            TitleEn = "Red berry pudding with cream 🍓",
            FileData = [1, 2, 3],
            FileName = fileName,
            OrganizationId = 1,
            OriginApp = OriginApp.Foodplanner,
        };
        Assert.Empty(imageRequest.Validate(new ValidationContext(imageRequest)));
    }

    [Theory]
    [InlineData("billede.png🦒")]
    [InlineData("billede.jpgæ")]
    [InlineData("billede.pøng")]
    [InlineData("billede.🦒")]
    public void Validate_FileExtensionContainsDanishLettersOrEmoji_Fails(string fileName)
    {
        var imageRequest = new PostImageRequestDTO
        {
            TitleDa = "Billede",
            FileData = [1, 2, 3],
            FileName = fileName,
            OrganizationId = 1,
            OriginApp = OriginApp.Foodplanner,
        };
        var result = Assert.Single(imageRequest.Validate(new ValidationContext(imageRequest)));
        Assert.Contains(nameof(PostImageRequestDTO.FileName), result.MemberNames);
    }
}