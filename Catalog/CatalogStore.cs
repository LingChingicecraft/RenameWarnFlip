using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using WarnFlip.Localization;
using WarnFlip.Storage;

namespace WarnFlip.Catalog;

internal sealed record CatalogCategory(string Id, string Name, IReadOnlyList<string> Items);

/// <summary>
/// 后缀参考目录。
///
/// 数据在 <c>Resources/Extensions/catalog.json</c>：只存分类 id 与条目，与语言无关；
/// 分类显示名从当前语言文件取（<c>Cat_&lt;id&gt;</c>），所以加一门语言不用碰这份数据。
///
/// 文件里的顺序是有意义的——分类内按相关格式相邻排列，不按字母序。
/// 这里原样返回，绝不排序。
/// </summary>
internal static class CatalogStore
{
    private static readonly string CatalogPath =
        Path.Combine(AppContext.BaseDirectory, "Resources", "Extensions", "catalog.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static IReadOnlyList<CatalogCategory> Load()
    {
        try
        {
            using var stream = File.OpenRead(CatalogPath);
            var document = JsonSerializer.Deserialize<CatalogDocument>(stream, Options);

            if (document?.Categories is null)
                return Array.Empty<CatalogCategory>();

            var categories = new List<CatalogCategory>(document.Categories.Count);

            foreach (var entry in document.Categories)
            {
                if (string.IsNullOrEmpty(entry.Id) || entry.Items is null)
                    continue;

                var name = LocalizationService.Get("Cat_" + entry.Id);
                categories.Add(new CatalogCategory(entry.Id, name, entry.Items));
            }

            return categories;
        }
        catch (Exception ex)
        {
            LogService.Error("Catalog", ex);
            return Array.Empty<CatalogCategory>();
        }
    }

    // _convention 等字段在这里没有对应属性，反序列化时会被忽略
    private sealed class CatalogDocument
    {
        public List<CatalogEntry>? Categories { get; set; }
    }

    private sealed class CatalogEntry
    {
        public string? Id { get; set; }
        public List<string>? Items { get; set; }
    }
}
