using AutoMapper;
using project.BLL.Interface;
using project.DAL;
using project.DAL.Interface;
using project.Models;
using project.Models.DTO;
using Microsoft.Extensions.Logging;

namespace project.BLL
{
    public class GiftBLL : IGiftBLL
    {
        private readonly IGiftDAl _giftDAL;
        private readonly ISponsorDAL _sponsorDAL;
        private readonly ICardDAL _cardDAL;
        private readonly IRaffleDAL _raffleDAL;
        private readonly ILogger<GiftBLL> _logger;

        public GiftBLL(IGiftDAl giftDAL, ISponsorDAL sponsorDAL, ICardDAL cardDAL, IRaffleDAL raffleDAL, ILogger<GiftBLL> logger)
        {
            _giftDAL = giftDAL;
            _sponsorDAL = sponsorDAL;
            _cardDAL = cardDAL;
            _raffleDAL = raffleDAL;
            _logger = logger;
        }

        public async Task Add(Gift gift)
        {
            _logger.LogInformation("BLL: Add gift called. GiftName: {GiftName}", gift?.Name);

            if (gift == null)
            {
                _logger.LogWarning("BLL: Gift is null during Add");
                throw new ArgumentException("Gift is null");
            }

            if (gift.Amount <= 0)
            {
                _logger.LogWarning("BLL: Invalid Amount for GiftName: {GiftName}", gift.Name);
                throw new ArgumentException("Amount must be grater than zero");
            }

            if (gift.Price <= 0)
            {
                _logger.LogWarning("BLL: Invalid Price for GiftName: {GiftName}", gift.Name);
                throw new ArgumentException("Price must be grater than zero");
            }

            if (!Enum.IsDefined(typeof(Gift.GiftCategory), gift.Category))
            {
                _logger.LogWarning("BLL: Invalid Category for GiftName: {GiftName}", gift.Name);
                throw new ArgumentException("Invalid gift category");
            }

            await _giftDAL.Add(gift);

            _logger.LogInformation("BLL: Gift added successfully. GiftName: {GiftName}", gift.Name);
        }

        public async Task Delete(int id)
        {
            _logger.LogInformation("BLL: Delete gift called. GiftId: {GiftId}", id);

            await _giftDAL.Delete(id);

            _logger.LogInformation("BLL: Gift deleted successfully. GiftId: {GiftId}", id);
        }

        public async Task<List<Gift>> Get()
        {
            _logger.LogInformation("BLL: Get all gifts called");

            var gifts = await _giftDAL.Get();

            _logger.LogInformation("BLL: Retrieved gifts successfully");

            return gifts;
        }

        public async Task<Gift> Get(int id)
        {
            _logger.LogInformation("BLL: Get gift by id called. GiftId: {GiftId}", id);

            var gift = await _giftDAL.Get(id);

            return gift;
        }

        public async Task Update(Gift gift)
        {
            _logger.LogInformation("BLL: Update gift called. GiftId: {GiftId}", gift?.Id);

            if (gift == null)
            {
                _logger.LogWarning("BLL: Gift is null during Update");
                throw new ArgumentException("Gift is null");
            }

            await _giftDAL.Update(gift);

            _logger.LogInformation("BLL: Gift updated successfully. GiftId: {GiftId}", gift.Id);
        }

        public async Task<List<User>> GetUsers(int giftId)
        {
            _logger.LogInformation("BLL: GetUsers called. GiftId: {GiftId}", giftId);

            var users = await _giftDAL.GetUsers(giftId);

            _logger.LogInformation("BLL: Retrieved users for GiftId: {GiftId}", giftId);

            return users;
        }

        public async Task<List<User>> GetWinners(int giftId)
        {
            _logger.LogInformation("BLL: GetWinners called. GiftId: {GiftId}", giftId);

            var winners = await _giftDAL.GetWinners(giftId);

            return winners;
        }

        public async Task<List<Gift>> FilterGifts(GiftFilterDTO giftFilter)
        {
            _logger.LogInformation("BLL: FilterGifts called");

            if (giftFilter == null)
            {
                _logger.LogWarning("BLL: Filter data is null");
                throw new ArgumentException("Search data is null");
            }

            bool hasGiftName = !string.IsNullOrWhiteSpace(giftFilter.GiftName);
            bool hasSponsorName = !string.IsNullOrWhiteSpace(giftFilter.SponsorName);
            bool hasBuyersCount = giftFilter.BuyersCount.HasValue;

            if (!hasGiftName && !hasSponsorName && !hasBuyersCount)
            {
                _logger.LogWarning("BLL: No filter fields provided");
                throw new ArgumentException("At least one search field must be provided");
            }

            if (hasBuyersCount && giftFilter.BuyersCount < 0)
            {
                _logger.LogWarning("BLL: BuyersCount cannot be negative");
                throw new ArgumentException("Buyers count cannot be negative");
            }

            var gifts = await _giftDAL.FilterGifts(giftFilter);

            _logger.LogInformation("BLL: FilterGifts completed successfully");

            return gifts;
        }

        public async Task ResetSystem()
        {
            _logger.LogWarning("BLL: ResetSystem called");

            var gifts = await _giftDAL.Get();
            if (gifts == null || !gifts.Any())
            {
                _logger.LogWarning("BLL: ResetSystem failed - no gifts in system");
                throw new InvalidOperationException("System contains no gifts to reset");
            }

            await _raffleDAL.DeleteAll();
            await _cardDAL.DeleteAll();
            await _giftDAL.ResetAllDrawStatus();

            _logger.LogInformation("BLL: ResetSystem completed successfully");
        }

        public async Task<List<Gift>> GetSortedByBuyers()
        {
            _logger.LogInformation("BLL: GetSortedByBuyers called");

            var gifts = await _giftDAL.GetSortedByBuyers();

            if (gifts == null || !gifts.Any())
            {
                _logger.LogWarning("BLL: No gifts found in GetSortedByBuyers");
                throw new KeyNotFoundException("No gifts found");
            }

            return gifts;
        }

        public async Task<List<Gift>> GetSortedByPrice()
        {
            _logger.LogInformation("BLL: GetSortedByPrice called");

            var gifts = await _giftDAL.GetSortedByPrice();

            if (gifts == null || !gifts.Any())
            {
                _logger.LogWarning("BLL: No gifts found in GetSortedByPrice");
                throw new KeyNotFoundException("No gifts found");
            }

            return gifts;
        }
    }
}
