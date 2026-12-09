using System.ComponentModel.DataAnnotations;
namespace Marketplace.Web.Models;

// Form-only model. Never bind database entities or navigation properties from POST.
public sealed class CreateListingInput
{
    [Required(ErrorMessage = "Enter a listing title."), StringLength(200)]
    public string? Title { get; set; }
    [Required(ErrorMessage = "Choose a category."), StringLength(80)]
    public string? Category { get; set; }
    [Required(ErrorMessage = "Enter the device brand."), StringLength(100)]
    public string? Brand { get; set; }
    [Required(ErrorMessage = "Enter the device model."), StringLength(150)]
    public string? Model { get; set; }
    [Required(ErrorMessage = "Choose the device condition."), StringLength(80)]
    public string? Condition { get; set; }
    [Required(ErrorMessage = "Enter the asking price in MMK.")]
    [Range(typeof(decimal), "1", "1000000000000", ErrorMessage = "Price must be between 1 and 1,000,000,000,000 MMK.")]
    public decimal? ExpectedPrice { get; set; }
    [StringLength(1200)]
    public string? Description { get; set; }
    [Range(0, 2, ErrorMessage = "Choose a valid listing audience.")]
    public int Audience { get; set; }
    public List<CreateListingSpecInput> Specifications { get; set; } = new();
}

public sealed class CreateListingSpecInput
{
    [StringLength(100)] public string? Name { get; set; }
    [StringLength(500)] public string? Value { get; set; }
}
