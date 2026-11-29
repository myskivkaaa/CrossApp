using System.Net;
using System.Text.Json.Serialization;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    private sealed record ProblemPayload(
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("detail")] string? Detail,
        [property: JsonPropertyName("errors")] Dictionary<string, string[]>? Errors);

    public async Task<List<ProductModel>> ListAsync(
        string? search = null,
        string? sortBy = null,
        bool desc = false,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");
        }
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            queryParams.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
            queryParams.Add($"desc={desc.ToString().ToLowerInvariant()}");
        }

        var url = queryParams.Count > 0
            ? $"api/v1/products?{string.Join("&", queryParams)}"
            : "api/v1/products";

        return await http.GetFromJsonAsync<List<ProductModel>>(url, ct) ?? [];
    }

    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/v1/products/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/v1/products", model, ct);

    public Task<ApiResult> UpdateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/v1/products/{Uri.EscapeDataString(model.Id)}", model, ct);

    private static async Task<ApiResult> ReadProblemAsync(
        HttpResponseMessage response,
        string fallbackMessage,
        CancellationToken ct)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemPayload>(ct);
            var message = !string.IsNullOrWhiteSpace(problem?.Detail)
                ? problem.Detail
                : !string.IsNullOrWhiteSpace(problem?.Title)
                    ? problem.Title
                    : fallbackMessage;

            return new ApiResult(false, message, problem?.Errors);
        }
        catch
        {
            return new ApiResult(false, fallbackMessage);
        }
    }

    private async Task<ApiResult> SendAsync(
        HttpMethod method,
        string url,
        ProductModel model,
        CancellationToken ct)
    {
        try
        {
            var payload = new
            {
                model.Sku,
                model.Name,
                model.Unit,
                model.Quantity
            };

            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(payload)
            };

            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => await ReadProblemAsync(
                    response,
                    "Запис не знайдено — можливо, його вже видалили.",
                    ct),
                HttpStatusCode.BadRequest => await ReadProblemAsync(
                    response,
                    "Дані не пройшли перевірку.",
                    ct),
                HttpStatusCode.Conflict => await ReadProblemAsync(
                    response,
                    "Конфлікт бізнес-правил під час збереження запису.",
                    ct),
                _ => await ReadProblemAsync(
                    response,
                    $"Сервер повернув {(int)response.StatusCode}.",
                    ct)
            };
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/v1/products/{Uri.EscapeDataString(id)}", ct);
            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => await ReadProblemAsync(
                    response,
                    "Запис не знайдено — можливо, його вже видалили.",
                    ct),
                HttpStatusCode.Conflict => await ReadProblemAsync(
                    response,
                    "Неможливо видалити запис через конфлікт бізнес-правил.",
                    ct),
                _ => await ReadProblemAsync(
                    response,
                    $"Сервер повернув {(int)response.StatusCode}.",
                    ct)
            };
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}
