namespace Kursora.Catalog.Application.Dtos.SectionDtos;

public class CreateSectionRequest
{
    public string Title { get; set; } = string.Empty;
    public int Order { get; set; }
}
