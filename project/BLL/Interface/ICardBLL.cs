using project.Models;

namespace project.BLL.Interface
{
    public interface ICardBLL
    {
        Task Add(Card card, int Quantity);
        Task<int> GetTotal();
    }
}
