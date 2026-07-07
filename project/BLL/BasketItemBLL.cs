using project.BLL.Interface;
using project.DAL.Interface;
using project.Models;
using Microsoft.Extensions.Logging;

namespace project.BLL
{
    public class BasketItemBLL : IBasketItemBLL
    {
        private readonly IBasketItemDAL _basketItemDAL;
        private readonly IGiftDAl _giftDAl;
        private readonly ILogger<BasketItemBLL> _logger;

        public BasketItemBLL(IBasketItemDAL basketItemDAL, IGiftDAl giftDAl, ILogger<BasketItemBLL> logger)
        {
            _basketItemDAL = basketItemDAL;
            _giftDAl = giftDAl;
            _logger = logger;
        }

        public async Task<List<BasketItem>> Get(int userId)
        {
            _logger.LogInformation("BLL: Get basket items for UserId: {UserId}", userId);

            var items = await _basketItemDAL.Get(userId);

            _logger.LogInformation("BLL: Retrieved basket items for UserId: {UserId}", userId);

            return items;
        }

        public async Task AddToBasket(int userId, int giftId)
        {
            _logger.LogInformation("BLL: AddToBasket called. UserId: {UserId}, GiftId: {GiftId}",
                userId, giftId);

            await _basketItemDAL.AddItem(userId, giftId);

            _logger.LogInformation("BLL: AddToBasket completed. UserId: {UserId}, GiftId: {GiftId}",
                userId, giftId);
        }

        public async Task ClearBasket(int userId)
        {
            _logger.LogWarning("BLL: ClearBasket called for UserId: {UserId}", userId);

            await _basketItemDAL.ClearBasket(userId);

            _logger.LogInformation("BLL: ClearBasket completed for UserId: {UserId}", userId);
        }

        public async Task DeleteItem(int userId, int giftId)
        {
            _logger.LogInformation("BLL: DeleteItem called. UserId: {UserId}, GiftId: {GiftId}",
                userId, giftId);

            await _basketItemDAL.DeleteItem(userId, giftId);

            _logger.LogInformation("BLL: DeleteItem completed. UserId: {UserId}, GiftId: {GiftId}",
                userId, giftId);
        }

        public async Task UpdateQuantity(int userId, int giftId, string action)
        {
            _logger.LogInformation("BLL: UpdateQuantity called. UserId: {UserId}, GiftId: {GiftId}, Action: {Action}",
                userId, giftId, action);

            await _basketItemDAL.UpdateQuantity(userId, giftId, action);

            _logger.LogInformation("BLL: UpdateQuantity completed. UserId: {UserId}, GiftId: {GiftId}, Action: {Action}",
                userId, giftId, action);
        }
    }
}
