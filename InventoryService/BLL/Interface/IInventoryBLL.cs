using InventoryService.Models;
using InventoryService.Models.DTO;

namespace InventoryService.BLL.Interface
{
    public interface IInventoryBLL
    {
        Task<InventoryItem?> Get(int giftId);
        Task<InventoryValidationResponseDTO> Validate(int giftId, int requestedQuantity);
        Task<InventoryReservation> ReserveOrReject(int orderId, int giftId, int quantity);
    }
}
