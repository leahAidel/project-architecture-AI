using ProductCatalogService.Models;

namespace ProductCatalogService.BLL.Interface
{
    public interface IGiftBLL
    {
        Task<List<Gift>> Get();
        Task<Gift?> Get(int id);
    }
}
