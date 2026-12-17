using System.ComponentModel.DataAnnotations;

namespace giraf_core_v2.Tests.DTOs;

public class UpdatePasswordDTOTest(ITestOutputHelper output) : TestBase(output)
{
    [Theory]
    [InlineData("12345678", "87654321")]
    [InlineData("Gammeltpassword", "nytpassword")]
    [InlineData("Password1", "password1")]
    [InlineData("ÆØÅæøå12", "æøåÆØÅ12")]
    [InlineData("rødgrød🦒", "rødgrød🐘")]
    [InlineData("hemmeligt👍", "hemmeligt👍🏽")] // A skin tone modifier makes it a different password.
    public void Validate_PassesWhenPasswordsAreDifferent(string oldPassword, string newPassword)
    {
        var dto = new UpdatePasswordRequestDTO
        {
            OldPassword = oldPassword,
            NewPassword = newPassword
        };
        Assert.Empty(dto.Validate(new ValidationContext(dto)));
    }

    [Theory]
    [InlineData("KnapSåHemmeligt1234567890")]
    [InlineData("Superhemmeligt:)123")]
    [InlineData("æøå!#%&/()")]
    [InlineData("🦒🦒🦒🦒")]
    [InlineData("hemmeligt👨‍👩‍👧‍👦")]
    public void Validate_FailsWhenPasswordsAreEqual(string password)
    {
        var dto = new UpdatePasswordRequestDTO
        {
            OldPassword = password,
            NewPassword = password
        };
        var result = Assert.Single(dto.Validate(new ValidationContext(dto)));
        Assert.Contains(nameof(UpdatePasswordRequestDTO.NewPassword), result.MemberNames);
    }
}