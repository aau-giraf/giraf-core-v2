using System.Text;

namespace giraf_core_v2.Tests.DTOs;

public class ValidEmailAttributeTest(ITestOutputHelper output) : TestBase(output)
{
    [Theory]
    [InlineData("GammelGris@single.dk")]
    [InlineData("Morten@Eelau.com")]
    [InlineData("Tove@Andersen.ai")]
    [InlineData("no-replay@hotmail.dom")]
    [InlineData("numsetrold@lækkermor.dk")]
    [InlineData("LækreMødre@IDitOmråde.dk")]
    [InlineData("Markus@8ruun.dk")]
    public void IsValid_AcceptsValidEmails(string email)
    {
        Assert.True(new ValidEmailAttribute().IsValid(email));
    }

    [Theory]
    [InlineData("NotAnEmail")]
    [InlineData("an@Email.m")]
    [InlineData("()@Email.mk")]
    [InlineData("prut@mk.k")]
    [InlineData("@mail.dk")]
    [InlineData("test@")]
    public void IsValid_RejectsInvalidEmails(string email)
    {
        Assert.False(new ValidEmailAttribute().IsValid(email));
    }

    [Fact]
    public void IsValid_AcceptsNull()
    {
        // null is handled by [Required]
        Assert.True(new ValidEmailAttribute().IsValid(null));
    }

    // ---------- Danish letters (æøå) and emoji ---------- \\

    [Theory]
    [InlineData("ÅSE@ØRSTED.DK")]
    [InlineData("søren@æblehaven.dk")]
    [InlineData("æøå@æøå.æøå")]
    public void IsValid_EmailContainsDanishLetters_ReturnsTrue(string email)
    {
        Assert.True(new ValidEmailAttribute().IsValid(email));
    }

    // The regex only allows letters (\p{L}), digits and a few symbols, and emoji are not letters.
    [Theory]
    [InlineData("giraf🦒@giraf.dk")]
    [InlineData("søren@🦒.dk")]
    [InlineData("søren@giraf.🦒🦒")]
    [InlineData("👨‍👩‍👧‍👦@familie.dk")]
    public void IsValid_EmailContainsEmoji_ReturnsFalse(string email)
    {
        Assert.False(new ValidEmailAttribute().IsValid(email));
    }

    // Documents current behaviour: "å" can be written as one character (U+00E5) or as "a" followed by a
    // combining ring (U+0061 U+030A). The ring is a mark (\p{Mn}), not a letter (\p{L}), so the regex rejects
    // the second form, even though both look the same and the first form is accepted.
    [Fact]
    public void IsValid_EmailHasDecomposedDanishLetter_ReturnsFalse()
    {
        const string composedEmail = "åse@ørsted.dk"; // "åse@ørsted.dk"
        const string decomposedEmail = "åse@ørsted.dk"; // "åse@ørsted.dk", with "å" written as "a" + combining ring above
        Assert.Equal(composedEmail, decomposedEmail.Normalize(NormalizationForm.FormC));

        Assert.True(new ValidEmailAttribute().IsValid(composedEmail));
        Assert.False(new ValidEmailAttribute().IsValid(decomposedEmail));
    }
}