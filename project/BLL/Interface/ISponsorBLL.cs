using project.Models;
using project.Models.DTO;

namespace project.BLL.Interface
{
    public interface ISponsorBLL
    {
        Task<List<Sponsor>> Get();
        Task<Sponsor> Get(int id);
        Task<List<Gift>> GetGifts(int sponsorId);
        Task Delete(int id);
        Task Add(Sponsor sponsor);
        Task Update(Sponsor sponsor);
        Task<List<Sponsor>> FilterSponsors(SponsorFilterDTO filter);
    }
}
