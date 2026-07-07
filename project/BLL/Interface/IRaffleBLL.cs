using project.Models;

namespace project.BLL.Interface
{
    public interface IRaffleBLL
    {
        Task DrawWinners(Raffle raffle);
    }
}
