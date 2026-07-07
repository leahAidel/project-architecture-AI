namespace OrderService.Clients
{
    public interface IProductCatalogClient
    {
        Task<string?> GetGiftName(int giftId);
    }
}
