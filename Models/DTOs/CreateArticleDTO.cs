using System.ComponentModel.DataAnnotations;

public class CreateArticleDto
{
    [Required]
    public string Headline { get; set; }

    [Required]
    public string ContentSummary { get; set; }

    [Required]
    public string Content { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Please enter a valid Category ID.")]
    public int CategoryId { get; set; }

    // Optional fields
    public string? ImageUrl { get; set; }

    public IFormFile? ImageFile { get; set; } = null;
}


