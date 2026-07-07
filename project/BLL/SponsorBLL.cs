using project.BLL.Interface;
using project.DAL;
using project.DAL.Interface;
using project.Models;
using project.Models.DTO;
using Microsoft.Extensions.Logging;

namespace project.BLL
{
    public class SponsorBLL : ISponsorBLL
    {
        private readonly ISponsorDAL _sponsorDAL;
        private readonly ILogger<SponsorBLL> _logger;

        public SponsorBLL(ISponsorDAL sponsorDAL, ILogger<SponsorBLL> logger)
        {
            _sponsorDAL = sponsorDAL;
            _logger = logger;
        }

        public async Task Add(Sponsor sponsor)
        {
            _logger.LogInformation("BLL: Add sponsor called. SponsorName: {SponsorName}", sponsor?.FirstName);

            if (sponsor == null)
            {
                _logger.LogWarning("BLL: Sponsor is null during Add");
                throw new ArgumentException("Sponsor is null");
            }

            await _sponsorDAL.Add(sponsor);

            _logger.LogInformation("BLL: Sponsor added successfully. SponsorName: {SponsorName}", sponsor.FirstName);
        }

        public async Task Delete(int id)
        {
            _logger.LogInformation("BLL: Delete sponsor called. SponsorId: {SponsorId}", id);

            await _sponsorDAL.Delete(id);

            _logger.LogInformation("BLL: Sponsor deleted successfully. SponsorId: {SponsorId}", id);
        }

        public async Task<List<Sponsor>> Get()
        {
            _logger.LogInformation("BLL: Get all sponsors called");

            var sponsors = await _sponsorDAL.Get();

            _logger.LogInformation("BLL: Retrieved sponsors successfully");

            return sponsors;
        }

        public async Task<Sponsor> Get(int id)
        {
            _logger.LogInformation("BLL: Get sponsor by id called. SponsorId: {SponsorId}", id);

            var sponsor = await _sponsorDAL.Get(id);

            return sponsor;
        }

        public async Task<List<Gift>> GetGifts(int sponsorId)
        {
            _logger.LogInformation("BLL: GetGifts called. SponsorId: {SponsorId}", sponsorId);

            var sponsor = await _sponsorDAL.Get(sponsorId);

            if (sponsor == null)
            {
                _logger.LogWarning("BLL: Sponsor not found while retrieving gifts. SponsorId: {SponsorId}", sponsorId);
                throw new KeyNotFoundException("Sponsor not found");
            }

            var gifts = await _sponsorDAL.GetGifts(sponsorId);

            _logger.LogInformation("BLL: Retrieved gifts for SponsorId: {SponsorId}", sponsorId);

            return gifts;
        }

        public async Task Update(Sponsor sponsor)
        {
            _logger.LogInformation("BLL: Update sponsor called. SponsorId: {SponsorId}", sponsor?.Id);

            if (sponsor == null)
            {
                _logger.LogWarning("BLL: Sponsor is null during Update");
                throw new ArgumentException("Sponsor is null");
            }

            await _sponsorDAL.Update(sponsor);

            _logger.LogInformation("BLL: Sponsor updated successfully. SponsorId: {SponsorId}", sponsor.Id);
        }

        public async Task<List<Sponsor>> FilterSponsors(SponsorFilterDTO filter)
        {
            _logger.LogInformation("BLL: FilterSponsors called");

            if (filter == null)
            {
                _logger.LogWarning("BLL: Filter is null");
                throw new ArgumentException("Filter is null");
            }

            if (string.IsNullOrWhiteSpace(filter.Name) &&
                string.IsNullOrWhiteSpace(filter.Email) &&
                string.IsNullOrWhiteSpace(filter.GiftName))
            {
                _logger.LogWarning("BLL: No filter fields provided for sponsors");
                throw new ArgumentException("At least one filter field must be provided");
            }

            var sponsors = await _sponsorDAL.FilterSponsors(filter);

            _logger.LogInformation("BLL: FilterSponsors completed successfully");

            return sponsors;
        }
    }
}
