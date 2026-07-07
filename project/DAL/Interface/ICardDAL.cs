using project.Models;

namespace project.DAL.Interface
{
    public interface ICardDAL
    {
        Task Add(Card card);
        Task Save();
        Task DeleteAll();
        Task<int> GetTotal();
    }
}
