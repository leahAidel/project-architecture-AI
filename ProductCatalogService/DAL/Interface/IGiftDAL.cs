using ProductCatalogService.Models;

namespace ProductCatalogService.DAL.Interface
{
    public interface IGiftDAL
    {
        Task<List<Gift>> Get();
        Task<Gift?> Get(int id);
        Task SeedIfEmptyAsync();
    }
}
