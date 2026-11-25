using Core.Abstractions;
using Core.Domain;
using Core.Events;

namespace Core.Services;

public sealed class CatalogService(ICatalogStore store)
{
    private readonly ICatalogStore _store = store ?? throw new ArgumentNullException(nameof(store));

    public event EventHandler<CatalogChangedEventArgs>? Changed;

    private void OnChanged(Product p, CatalogChangeKind kind, int delta) =>
        Changed?.Invoke(this, new CatalogChangedEventArgs(p.Id, kind, delta, p.Quantity));

    public Product Add(string sku, string name, string unit, int quantity)
    {
        var product = Product.Create(Guid.NewGuid().ToString("N")[..8], sku, name, unit, quantity);
        _store.Add(product);

        OnChanged(product, CatalogChangeKind.Added, quantity);

        return product;
    }

    public void Receive(string id, int quantity)
    {
        var product = _store.GetById(id)
                    ?? throw new InvalidOperationException($"Немає запису з id={id}.");

        product.RegisterArrival(quantity);
        _store.Update(product);

        OnChanged(product, CatalogChangeKind.Received, quantity);
    }

    public IReadOnlyList<Product> All() => _store.List();

    public Product? Find(string id) => _store.GetById(id);

    public IReadOnlyList<Product> FindAll(Func<Product, bool> predicate) =>
        _store.List().Where(predicate).ToList();

    public IReadOnlyList<Product> FindBy(Func<Product, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _store.FindBy(predicate);
    }

    public int ImportProducts(IEnumerable<(string sku, string name, string unit, int quantity)> items, Action<string> reportSkipped)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(reportSkipped);

        int importedCount = 0;
        foreach (var item in items)
        {
            try
            {
                var product = Product.Create(Guid.NewGuid().ToString("N")[..8], item.sku, item.name, item.unit, item.quantity);
                _store.Add(product);
                OnChanged(product, CatalogChangeKind.Added, item.quantity);
                importedCount++;
            }
            catch (Exception ex)
            {
                reportSkipped($"Пропущено рядок [SKU: {item.sku}, Назва: {item.name}]: {ex.Message}");
            }
        }
        return importedCount;
    }

    public async Task<int> ImportAsync(ICatalogImporter importer, string path, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);

        var itemsList = new List<Product>();
        await foreach (var item in importer.LoadStreamAsync(path, ct))
        {
            itemsList.Add(item);
        }

        var added = 0;
        for (int i = 0; i < itemsList.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var item = itemsList[i];

            if (_store.GetById(item.Id) is not null)
            {
                progress?.Report((i + 1) * 100 / itemsList.Count);
                continue;
            }

            _store.Add(item);
            OnChanged(item, CatalogChangeKind.Added, item.Quantity);
            added++;

            progress?.Report((i + 1) * 100 / itemsList.Count);
        }

        return added;
    }
}