using BffService.Models.External;

namespace BffService.Clients
{
    public interface IInventoryServiceClient
    {
        Task<InventoryResponse?> GetInventory(int giftId);
    }
}
