using project.BLL.Interface;
using project.Clients;
using project.DAL.Interface;
using project.Models;
using Microsoft.Extensions.Logging;

namespace project.BLL
{
    public class CardBLL : ICardBLL
    {
        private readonly ICardDAL _cardDAL;
        private readonly IGiftDAl _giftDAL;
        private readonly IInventoryServiceClient _inventoryServiceClient;
        private readonly ILogger<CardBLL> _logger;

        public CardBLL(ICardDAL cardDAL, IGiftDAl giftDAL, IInventoryServiceClient inventoryServiceClient, ILogger<CardBLL> logger)
        {
            _cardDAL = cardDAL;
            _giftDAL = giftDAL;
            _inventoryServiceClient = inventoryServiceClient;
            _logger = logger;
        }

        public async Task Add(Card card, int quantity)
        {
            _logger.LogInformation("BLL: Add cards called. UserId: {UserId}, GiftId: {GiftId}, Quantity: {Quantity}",
                card.UserId, card.GiftId, quantity);

            if (quantity <= 0)
            {
                _logger.LogWarning("BLL: Invalid quantity for card purchase. UserId: {UserId}, Quantity: {Quantity}",
                    card.UserId, quantity);

                throw new ArgumentException("Quantity must be greater than 0");
            }

            // Pre-check via InventoryService. The monolith's own check/decrement
            // below remains the authoritative, final safety check for now.
            await _inventoryServiceClient.ValidateAvailability(card.GiftId, quantity);

            await _giftDAL.DecrementAvailableTickets(card.GiftId, quantity);

            for (int i = 0; i < quantity; i++)
            {
                var newCard = new Card
                {
                    UserId = card.UserId,
                    GiftId = card.GiftId
                };

                await _cardDAL.Add(newCard);
            }

            await _cardDAL.Save();

            _logger.LogInformation("BLL: Cards added successfully. UserId: {UserId}, GiftId: {GiftId}, Quantity: {Quantity}",
                card.UserId, card.GiftId, quantity);
        }

        public async Task<int> GetTotal()
        {
            _logger.LogInformation("BLL: GetTotal called");

            var total = await _cardDAL.GetTotal();

            if (total < 0)
            {
                _logger.LogError("BLL: Total income is negative. Value: {Total}", total);
                throw new InvalidOperationException("Total income cannot be negative");
            }

            _logger.LogInformation("BLL: GetTotal completed successfully. Total: {Total}", total);

            return total;
        }
    }
}
