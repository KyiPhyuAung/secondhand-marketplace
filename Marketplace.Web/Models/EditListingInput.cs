using System.ComponentModel.DataAnnotations;
namespace Marketplace.Web.Models;
public class EditListingInput
{
    [Range(0, 2)] public int Audience { get; set; }
    [Required, StringLength(200)] public string Title { get; set; } = "";
    [Required, StringLength(100)] public string Brand { get; set; } = "";
    [Required, StringLength(150)] public string Model { get; set; } = "";
    [Required, StringLength(80)] public string Condition { get; set; } = "";
    [Range(typeof(decimal), "1", "1000000000000")] public decimal ExpectedPrice { get; set; }
    [StringLength(10000)] public string? Description { get; set; }
}
