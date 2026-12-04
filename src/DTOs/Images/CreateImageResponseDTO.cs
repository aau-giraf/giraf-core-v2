using System.ComponentModel.DataAnnotations;

using Microsoft.Extensions.Validation;

#pragma warning disable ASP0029 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
[ValidatableType]
public class CreateImageResponseDTO : IValidatableObject
{
    public required int ImageId { get; set; }

    [Length(3, 255)]
    public string? TitleDa { get; set; }

    [Length(3, 255)]
    public string? TitleEn { get; set; }

    public required string Base64File { get; set; }

    public int OrganizationId { get; set; }

    public int? CitizenId { get; set; }

    public int? ClassId { get; set; }

    public required string Path { get; set; }

    public DateTime CreatedAt { get; set; }

    public OriginApp OriginApp { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TitleDa is null && TitleEn is null)
            yield return new ValidationResult(
                "Parameters 'TitleDa' and 'TitleEn' cannot both be null!", new[] { nameof(PostImageRequestDTO) }
            );
    }
}