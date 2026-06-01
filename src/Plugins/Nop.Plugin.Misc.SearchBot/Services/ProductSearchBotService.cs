using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nop.Core;
using Nop.Services.Catalog;
using Nop.Services.Media;
using Nop.Services.Seo;

namespace Nop.Plugin.Misc.SearchBot.Services;

/// <summary>Attributes extracted by Groq from the user's natural language prompt.</summary>
internal sealed class ExtractedAttributes
{
    [JsonPropertyName("keywords")]
    public string   Keywords { get; set; }

    [JsonPropertyName("category")]
    public string   Category { get; set; }

    [JsonPropertyName("color")]
    public string   Color    { get; set; }

    [JsonPropertyName("priceMin")]
    public decimal? PriceMin { get; set; }

    [JsonPropertyName("priceMax")]
    public decimal? PriceMax { get; set; }
}

/// <summary>
/// NLP product search service.
/// Flow:
///   1. Send prompt to Groq â†’ extract {category, keywords, color, priceMin, priceMax}
///   2. Smart category resolve (exact / contains / plural / word-overlap)
///   3. DB query by category + price (pool of up to 200)
///   4. Fallback: if DB returns 0, retry across ALL products by keyword
///   5. In-memory filter by keyword (AND then OR) + soft color filter
///   6. Return up to 5 real catalog products
/// </summary>
public class ProductSearchBotService : IProductSearchBotService
{
    private const string GroqEndpoint = "https://api.groq.com/openai/v1/chat/completions";

    private readonly IHttpClientFactory               _httpClientFactory;
    private readonly IProductService                  _productService;
    private readonly ICategoryService                 _categoryService;
    private readonly IPictureService                  _pictureService;
    private readonly IUrlRecordService                _urlRecordService;
    private readonly IStoreContext                    _storeContext;
    private readonly IConfiguration                   _configuration;
    private readonly ILogger<ProductSearchBotService> _logger;

    public ProductSearchBotService(
        IHttpClientFactory httpClientFactory,
        IProductService productService,
        ICategoryService categoryService,
        IPictureService pictureService,
        IUrlRecordService urlRecordService,
        IStoreContext storeContext,
        IConfiguration configuration,
        ILogger<ProductSearchBotService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _productService    = productService;
        _categoryService   = categoryService;
        _pictureService    = pictureService;
        _urlRecordService  = urlRecordService;
        _storeContext      = storeContext;
        _configuration     = configuration;
        _logger            = logger;
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    // Public entry point
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    public async Task<SearchBotResponse> SearchAsync(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return Fail("Please enter a search query.");

        // Step 1 â€” Extract attributes via Groq
        ExtractedAttributes attrs;
        try
        {
            attrs = await ExtractAttributesAsync(prompt);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[SearchBot] Groq failed â€” using stripped raw prompt.");
            attrs = new ExtractedAttributes { Keywords = StripFillerWords(prompt) };
        }

        _logger.LogInformation(
            "[SearchBot] Extracted â†’ category={C}, keywords={K}, color={Col}, priceMin={Min}, priceMax={Max}",
            attrs.Category, attrs.Keywords, attrs.Color, attrs.PriceMin, attrs.PriceMax);

        if (string.IsNullOrWhiteSpace(attrs.Keywords) &&
            string.IsNullOrWhiteSpace(attrs.Category) &&
            string.IsNullOrWhiteSpace(attrs.Color)    &&
            attrs.PriceMin is null && attrs.PriceMax is null)
            return Fail(SearchBotDefaults.FallbackMessage);

        var store = await _storeContext.GetCurrentStoreAsync();

        // Step 2 â€” Resolve category â†’ IDs
        // Groq sometimes puts product types in "keywords" instead of "category" so try both
        var categoryIds = await ResolveCategoryIdsAsync(attrs.Category);
        if (categoryIds.Count == 0 && !string.IsNullOrWhiteSpace(attrs.Keywords))
        {
            var fromKw = await ResolveCategoryIdsAsync(attrs.Keywords);
            if (fromKw.Count > 0)
            {
                _logger.LogInformation("[SearchBot] Category resolved from keyword '{K}'", attrs.Keywords);
                categoryIds    = fromKw;
                attrs.Keywords = null; // category covers it
            }
        }

        // Step 3 â€” DB query: category + price range
        var rawProducts = await _productService.SearchProductsAsync(
            pageIndex: 0, pageSize: 200,
            categoryIds: categoryIds.Count > 0 ? categoryIds : null,
            storeId: store.Id,
            visibleIndividuallyOnly: true,
            priceMin: attrs.PriceMin,
            priceMax: attrs.PriceMax,
            showHidden: false);

        _logger.LogInformation("[SearchBot] DB (category pass) â†’ {Count} products", rawProducts.Count);

        // Step 4 â€” Fallback: category matched nothing in the catalog
        //          e.g. Groq said "apparel" but the store has no category with that name
        //          â†’ fetch all products and rely on keyword in-memory filter
        if (rawProducts.Count == 0)
        {
            var fallbackKw = !string.IsNullOrWhiteSpace(attrs.Keywords)
                ? attrs.Keywords
                : attrs.Category;

            if (!string.IsNullOrWhiteSpace(fallbackKw))
            {
                _logger.LogInformation(
                    "[SearchBot] Category pass empty â€” retrying all products with keyword '{K}'", fallbackKw);
                attrs.Keywords = fallbackKw;
                attrs.Category = null;

                rawProducts = await _productService.SearchProductsAsync(
                    pageIndex: 0, pageSize: 200,
                    storeId: store.Id,
                    visibleIndividuallyOnly: true,
                    priceMin: attrs.PriceMin,
                    priceMax: attrs.PriceMax,
                    showHidden: false);

                _logger.LogInformation("[SearchBot] All-products pool â†’ {Count}", rawProducts.Count);
            }
        }

        // Step 5 â€” In-memory keyword filter
        IEnumerable<Core.Domain.Catalog.Product> filtered = rawProducts;

        if (!string.IsNullOrWhiteSpace(attrs.Keywords))
        {
            var kwWords = attrs.Keywords.Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // AND: all words must appear somewhere in name/description
            var andPass = rawProducts.Where(p =>
                kwWords.All(w =>
                    p.Name.Contains(w, StringComparison.OrdinalIgnoreCase) ||
                    (p.ShortDescription ?? "").Contains(w, StringComparison.OrdinalIgnoreCase) ||
                    (p.FullDescription  ?? "").Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();

            filtered = andPass.Count > 0
                ? andPass
                // OR fallback: any word matches
                : rawProducts.Where(p =>
                    kwWords.Any(w =>
                        p.Name.Contains(w, StringComparison.OrdinalIgnoreCase) ||
                        (p.ShortDescription ?? "").Contains(w, StringComparison.OrdinalIgnoreCase) ||
                        (p.FullDescription  ?? "").Contains(w, StringComparison.OrdinalIgnoreCase)));
        }

        // Step 5b â€” Soft color filter (skip if it eliminates all results)
        if (!string.IsNullOrWhiteSpace(attrs.Color))
        {
            var color        = attrs.Color.Trim();
            var colorMatches = filtered.Where(p =>
                p.Name.Contains(color, StringComparison.OrdinalIgnoreCase) ||
                (p.ShortDescription ?? "").Contains(color, StringComparison.OrdinalIgnoreCase) ||
                (p.FullDescription  ?? "").Contains(color, StringComparison.OrdinalIgnoreCase)).ToList();

            if (colorMatches.Count > 0)
            {
                _logger.LogInformation("[SearchBot] Color '{C}' filter â†’ {N} products", color, colorMatches.Count);
                filtered = colorMatches;
            }
            else
            {
                _logger.LogInformation("[SearchBot] Color '{C}' matched 0 â€” soft filter skipped", color);
            }
        }

        var products = filtered.Take(SearchBotDefaults.MaxResults).ToList();
        _logger.LogInformation("[SearchBot] Final results: {Count}", products.Count);

        if (products.Count == 0)
            return Fail(SearchBotDefaults.FallbackMessage);

        // Step 6 â€” Map to lightweight DTOs (real catalog data only)
        var results = new List<BotProductResult>(products.Count);
        foreach (var p in products)
        {
            var pic = (await _pictureService.GetPicturesByProductIdAsync(p.Id, 1)).FirstOrDefault();
            string imageUrl;
            if (pic is not null)
            {
                var (url, _) = await _pictureService.GetPictureUrlAsync(pic, 120);
                imageUrl = url;
            }
            else
            {
                imageUrl = await _pictureService.GetDefaultPictureUrlAsync(120);
            }

            var seName = await _urlRecordService.GetSeNameAsync(p);
            results.Add(new BotProductResult
            {
                Id         = p.Id,
                Name       = p.Name,
                ImageUrl   = imageUrl,
                Price      = p.Price.ToString("C"),
                ProductUrl = $"/product/{(string.IsNullOrEmpty(seName) ? p.Id.ToString() : seName)}"
            });
        }

        return new SearchBotResponse { Success = true, Products = results };
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    // Groq API â€” extract structured attributes from prompt
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private async Task<ExtractedAttributes> ExtractAttributesAsync(string prompt)
    {
        var apiKey = _configuration[SearchBotDefaults.OpenAiApiKeyPath];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("[SearchBot] No Groq API key â€” using stripped raw prompt.");
            return new ExtractedAttributes { Keywords = StripFillerWords(prompt) };
        }

        const string systemPrompt = """
            You are a product search assistant for an e-commerce store.
            Analyze the user query and return ONLY valid JSON â€” no markdown, no explanation.
            JSON fields:
            {
              "keywords": "specific product name or brand â€” null if the query is a generic category",
              "category": "generic product type (books, phones, laptops, shoes, cameras, jewelry, clothing, computers, tablets, accessories) â€” null if a specific product is named",
              "color":    "exact color word only if the user mentioned one â€” null otherwise",
              "priceMin": numeric lower price bound â€” null if not stated,
              "priceMax": numeric upper price bound â€” null if not stated
            }
            Rules:
            - Strip filler words: show, me, find, get, all, some, any, please, i, want, looking, for, give, need, best, top, cheap, good, latest, new, old, available, a, an, the, of, with, under, over, between, and.
            - Generic types â†’ "category": books, phones, laptops, cameras, shoes, clothing, jewelry, computers, tablets.
            - Named/brand products â†’ "keywords": "Nike running shoes", "Samsung Galaxy S24", "Harry Potter".
            - Both can be set: "red Nike shoes" â†’ keywords="Nike shoes", color="red", category=null.
            - Price: "under $50"â†’priceMax=50; "between $20 and $100"â†’priceMin=20,priceMax=100; "over $200"â†’priceMin=200.
            - If nothing is identifiable, return all fields as null.
            - NEVER invent product names or data not present in the user query.
            """;

        var body = new
        {
            model                 = SearchBotDefaults.OpenAiModel,
            temperature           = 0,
            max_completion_tokens = 250,
            messages              = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = prompt }
            }
        };

        using var client = _httpClientFactory.CreateClient("SearchBot.OpenAI");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        using var cts      = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var httpResponse   = await client.PostAsJsonAsync(GroqEndpoint, body, cts.Token);
        httpResponse.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await httpResponse.Content.ReadAsStreamAsync(cts.Token), cancellationToken: cts.Token);

        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "{}";

        _logger.LogDebug("[SearchBot] Groq raw: {Content}", content);

        return JsonSerializer.Deserialize<ExtractedAttributes>(
            content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new ExtractedAttributes { Keywords = StripFillerWords(prompt) };
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    // Smart category resolver â€” no hardcoded synonym maps
    // Strategy (in priority order):
    //   1. Exact name match
    //   2. Contains either way  ("phone" â†” "Cell Phones")
    //   3. Singular/plural      ("laptop" â†” "Laptops")
    //   4. Word-level overlap   ("cell" overlaps "Cell Phones")
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private async Task<List<int>> ResolveCategoryIdsAsync(string searchTerm)
    {
        var ids = new List<int>();
        if (string.IsNullOrWhiteSpace(searchTerm)) return ids;

        var term = searchTerm.Trim();
        var cats = await _categoryService.GetAllCategoriesAsync();

        // 1. Exact
        var match = cats.FirstOrDefault(c =>
            string.Equals(c.Name, term, StringComparison.OrdinalIgnoreCase));

        // 2. Contains either way
        match ??= cats.FirstOrDefault(c =>
            c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            term.Contains(c.Name, StringComparison.OrdinalIgnoreCase));

        // 3. Singular â†” plural
        if (match is null)
        {
            var variants = new List<string> { term + "s" };
            if (term.EndsWith("s", StringComparison.OrdinalIgnoreCase) && term.Length > 2)
                variants.Add(term[..^1]);

            match = cats.FirstOrDefault(c =>
                variants.Any(v =>
                    c.Name.Contains(v, StringComparison.OrdinalIgnoreCase) ||
                    v.Contains(c.Name, StringComparison.OrdinalIgnoreCase)));
        }

        // 4. Word-level overlap
        if (match is null)
        {
            var sw = term.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            match = cats.FirstOrDefault(c =>
            {
                var cw = c.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return sw.Any(s => cw.Any(w =>
                    w.StartsWith(s, StringComparison.OrdinalIgnoreCase) ||
                    s.StartsWith(w, StringComparison.OrdinalIgnoreCase)));
            });
        }

        if (match is not null)
        {
            _logger.LogInformation("[SearchBot] '{Term}' â†’ category '{Name}' (Id={Id})", term, match.Name, match.Id);
            ids.Add(match.Id);
        }
        else
        {
            _logger.LogInformation("[SearchBot] '{Term}' â†’ no category match", term);
        }

        return ids;
    }

    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    // Utilities
    // â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static SearchBotResponse Fail(string message) =>
        new() { Success = false, Message = message, Products = [] };

    /// <summary>Strips English stop/filler words â€” used as Groq fallback.</summary>
    private static string StripFillerWords(string input)
    {
        var fillers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "all","types","type","of","the","a","an","available","show","me",
            "find","get","search","list","give","i","want","need","looking","for",
            "some","any","please","best","top","cheap","good","latest","new","old",
            "products","product","items","item","things","thing","related","with",
            "under","over","between","and","dollars","dollar","usd"
        };
        var words = input.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                         .Where(w => !fillers.Contains(w)).ToArray();
        return words.Length > 0 ? string.Join(" ", words) : input;
    }
}
