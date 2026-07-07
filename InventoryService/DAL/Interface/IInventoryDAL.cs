using InventoryService.Models;

namespace InventoryService.DAL.Interface
{
    public interface IInventoryDAL
    {
        Task<InventoryItem?> Get(int giftId);
        Task<InventoryReservation?> GetReservation(int orderId);
        Task<InventoryReservation> ReserveOrReject(int orderId, int giftId, int quantity);
    }
}
