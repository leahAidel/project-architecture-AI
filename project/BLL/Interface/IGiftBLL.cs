using project.Models;
using project.Models.DTO;
using project.Models;

namespace project.BLL.Interface
{
    public interface IGiftBLL
    {
        Task<List<Gift>> Get();
        Task<Gift> Get(int Id);
        Task Add(Gift gift);
        Task Update(Gift gift);
        Task Delete(int Id);
        Task<List<User>> GetUsers(int giftId);
        Task<List<User>> GetWinners(int giftId);
        Task<List<Gift>> FilterGifts(GiftFilterDTO filter);
        Task ResetSystem();
        Task<List<Gift>> GetSortedByBuyers();
        Task<List<Gift>> GetSortedByPrice();
    }
}
