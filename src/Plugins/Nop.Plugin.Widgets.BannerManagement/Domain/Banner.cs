using Nop.Core;

namespace Nop.Plugin.Widgets.BannerManagement.Domain;

public class Banner : BaseEntity
{
    public string Title { get; set; }

    public string Description { get; set; }

    public int PictureId { get; set; }

    public string ButtonText { get; set; }

    public string RedirectUrl { get; set; }

    public BannerLinkType LinkType { get; set; }

    public int? LinkEntityId { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; }

    public BannerPageName PageName { get; set; }

    public bool ShowOnHomePage { get; set; }

    public int? CategoryId { get; set; }

    public int? ProductId { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public DateTime UpdatedOnUtc { get; set; }
}