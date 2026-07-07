using project.BLL.Interface;
using project.DAL.Interface;
using project.Models;
using Microsoft.Extensions.Logging;

namespace project.BLL
{
    public class RaffleBLL : IRaffleBLL
    {
        private readonly IRaffleDAL _raffleDAL;
        private readonly ILogger<RaffleBLL> _logger;

        public RaffleBLL(IRaffleDAL raffleDAL, ILogger<RaffleBLL> logger)
        {
            _raffleDAL = raffleDAL;
            _logger = logger;
        }

        public async Task DrawWinners(Raffle raffle)
        {
            _logger.LogWarning("BLL: DrawWinners started. GiftId: {GiftId}", raffle.GiftId);

            var gift = await _raffleDAL.GetGiftWithBuyers(raffle.GiftId);

            if (gift.IsDrawn)
            {
                _logger.LogWarning("BLL: DrawWinners failed - Gift already drawn. GiftId: {GiftId}", raffle.GiftId);
                throw new InvalidOperationException("Gift already drawn");
            }

            if (gift.Cards == null || !gift.Cards.Any())
            {
                _logger.LogWarning("BLL: DrawWinners failed - No buyers. GiftId: {GiftId}", raffle.GiftId);
                throw new InvalidOperationException("No buyers for this gift");
            }

            if (gift.Amount > gift.Cards.Count)
            {
                _logger.LogWarning("BLL: DrawWinners failed - Not enough buyers. GiftId: {GiftId}", raffle.GiftId);
                throw new InvalidOperationException("Not enough buyers for this gift");
            }

            var random = new Random();

            var availableUsers = gift.Cards
                .Select(c => c.User)
                .ToList();

            _logger.LogInformation("BLL: Drawing {Amount} winners out of {Count} buyers for GiftId: {GiftId}",
                gift.Amount, availableUsers.Count, gift.Id);

            for (int i = 0; i < gift.Amount; i++)
            {
                int index = random.Next(availableUsers.Count);
                var winner = availableUsers[index];

                var newRaffle = new Raffle
                {
                    GiftId = gift.Id,
                    WinnerId = winner.Id
                };

                await _raffleDAL.AddRaffle(newRaffle);

                _logger.LogInformation("BLL: Winner selected. GiftId: {GiftId}, WinnerId: {WinnerId}",
                    gift.Id, winner.Id);

                availableUsers.RemoveAt(index);
            }

            gift.IsDrawn = true;
            await _raffleDAL.Save();

            _logger.LogWarning("BLL: DrawWinners completed successfully. GiftId: {GiftId}", gift.Id);
        }
    }
}
