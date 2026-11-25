// 8 лаб + додаткове 1

using Core.Domain;

namespace Core.Abstractions
{
    public interface ICatalogImporter
    {
        IAsyncEnumerable<Product> LoadStreamAsync(string path, CancellationToken ct = default);
    }
}
