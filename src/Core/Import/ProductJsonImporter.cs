using System.Text.Json;
using Core.Dto;

namespace Core.Import;

public static class ProductJsonImporter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static ImportResult<ProductDto> Load(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            var items = JsonSerializer.Deserialize<List<ProductDto>>(json, SerializerOptions) ?? new();

            return new ImportResult<ProductDto>(items, new List<string>());
        }
        catch (Exception ex)
        {
            return new ImportResult<ProductDto>(
                new List<ProductDto>(),
                new List<string> { $"Помилка читання JSON: {ex.Message}" });
        }
    }
}