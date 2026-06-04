namespace Nop.Plugin.Misc.SearchBot.Services;

/// <summary>Result item for each matched product.</summary>
public sealed class BotProductResult
{
    public int    Id                 { get; init; }
    public string Name               { get; init; }
    public string ImageUrl           { get; init; }
    public string Price              { get; init; }
    public string Description        { get; init; }
    public string ProductUrl         { get; init; }
    /// <summary>
    /// True when the product has non-readonly attributes (e.g. size, colour).
    /// AddProductToCart_Catalog always redirects for such products; the chatbot
    /// should show "Select Options" instead of "Add to cart".
    /// </summary>
    public bool   RequiresSelection  { get; init; }    /// <summary>False when the product is managed-stock with zero quantity.</summary>
    public bool   InStock            { get; init; }}

/// <summary>Overall response from the search bot.</summary>
public sealed class SearchBotResponse
{
    public bool                           Success  { get; init; }
    public string                         Message  { get; init; }
    public IReadOnlyList<BotProductResult> Products { get; init; } = [];
}

/// <summary>
/// Processes a natural-language prompt, extracts product attributes via OpenAI,
/// and queries the nopCommerce catalog.
/// </summary>
public interface IProductSearchBotService
{
    /// <summary>
    /// Searches the product catalog based on a user's natural-language prompt.
    /// Returns up to 5 matching products, or a fallback message.
    /// </summary>
    Task<SearchBotResponse> SearchAsync(string prompt);
}
