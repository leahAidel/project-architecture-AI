using BffService.Models.External;

namespace BffService.Clients
{
    public interface IProductCatalogClient
    {
        Task<GiftResponse?> GetGift(int id);
    }
}
