using project.Models;
using project.Models.DTO;

namespace project.DAL.Interface
{
    public interface IGiftDAl
    {
        Task<List<Gift>> Get();
        Task<Gift?> Get(int id);
        Task Add(Gift gift);
        Task Delete(int Id);
        Task Update(Gift gift);
        Task<List<User>> GetUsers(int giftId);
        Task<List<User>> GetWinners(int giftId);
        Task<List<Gift>> FilterGifts(GiftFilterDTO filter);
        Task ResetAllDrawStatus();
        Task<List<Gift>> GetSortedByBuyers();
        Task<List<Gift>> GetSortedByPrice();
        Task DecrementAvailableTickets(int giftId, int quantity);
    }
}
