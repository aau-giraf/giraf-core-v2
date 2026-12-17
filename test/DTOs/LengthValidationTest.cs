using System.ComponentModel.DataAnnotations;

namespace giraf_core_v2.Tests.DTOs;

// [Length] counts UTF-16 code units (string.Length), not the characters a person sees.
// "æ", "ø" and "å" are one unit each, most emoji are two (a surrogate pair), and emoji joined
// with zero-width joiners, such as the family emoji 👨‍👩‍👧‍👦, are many more (11 for that one).
public class LengthValidationTest(ITestOutputHelper output) : TestBase(output)
{
    private static bool IsValid(object dto)
    {
        return Validator.TryValidateObject(dto, new ValidationContext(dto), null, validateAllProperties: true);
    }

    // OrganizationDTO.Name is [Length(3, 255)].
    public static TheoryData<string> OrganizationNamesWithinLength => new()
    {
        "Åse",                                      // 3 characters, 3 units
        "🦒🦒",                                      // 2 characters, 4 units
        "👨‍👩‍👧‍👦",                                     // 1 character, 11 units
        new string('ø', 255),                        // 255 characters, 255 units
        string.Concat(Enumerable.Repeat("🦒", 127)), // 127 characters, 254 units
    };

    public static TheoryData<string> OrganizationNamesOutsideLength => new()
    {
        "Bø",                                        // 2 characters, 2 units
        "🦒",                                        // 1 character, 2 units
        new string('ø', 256),                        // 256 characters, 256 units
        string.Concat(Enumerable.Repeat("🦒", 128)), // 128 characters, 256 units
    };

    [Theory]
    [MemberData(nameof(OrganizationNamesWithinLength))]
    public void Validate_OrganizationNameIsWithinLengthInUtf16Units_Passes(string name)
    {
        Assert.True(IsValid(new OrganizationDTO { Name = name }));
    }

    [Theory]
    [MemberData(nameof(OrganizationNamesOutsideLength))]
    public void Validate_OrganizationNameIsOutsideLengthInUtf16Units_Fails(string name)
    {
        Assert.False(IsValid(new OrganizationDTO { Name = name }));
    }

    // LoginRequestDTO.Password is [Length(8, 255)], so the 8 character minimum is 8 UTF-16 units.
    [Theory]
    [InlineData("🦒🦒🦒🦒")] // 4 characters, 8 units
    [InlineData("👨‍👩‍👧‍👦")]  // 1 character, 11 units
    public void Validate_PasswordIsFewerThanEightVisibleCharacters_Passes(string password)
    {
        Assert.True(IsValid(new LoginRequestDTO { Username = "søren", Password = password }));
    }

    [Fact]
    public void Validate_PasswordIsThreeEmoji_Fails()
    {
        // 3 characters, 6 units.
        Assert.False(IsValid(new LoginRequestDTO { Username = "søren", Password = "🦒🦒🦒" }));
    }
}