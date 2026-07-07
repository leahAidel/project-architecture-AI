using ProductCatalogService.BLL.Interface;
using ProductCatalogService.DAL.Interface;
using ProductCatalogService.Models;

namespace ProductCatalogService.BLL
{
    public class GiftBLL : IGiftBLL
    {
        private readonly IGiftDAL _giftDAL;

        public GiftBLL(IGiftDAL giftDAL)
        {
            _giftDAL = giftDAL;
        }

        public async Task<List<Gift>> Get() => await _giftDAL.Get();

        public async Task<Gift?> Get(int id) => await _giftDAL.Get(id);
    }
}
