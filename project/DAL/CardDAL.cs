using Microsoft.EntityFrameworkCore;
using project.DAL.Interface;
using project.Models;
using System.Data;

namespace project.DAL
{
    public class CardDAL : ICardDAL
    {
        private readonly ProjectDbContext _dbContext;

        public CardDAL(ProjectDbContext projectDbContext)
        {
            _dbContext = projectDbContext;
        }
 
        public async Task Add(Card card)
        {
            bool userExists = await _dbContext.Users
                .AnyAsync(u => u.Id == card.UserId);

            bool giftExists = await _dbContext.Gifts
                .AnyAsync(g => g.Id == card.GiftId);

            if (!userExists)
                throw new KeyNotFoundException("User does not exist");

            if (!giftExists)
                throw new KeyNotFoundException("Gift does not exist");

            await _dbContext.Cards.AddAsync(card);
        }

        public async Task Save()
        {
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while saving card");
            }
        }

        public async Task DeleteAll()
        {
            _dbContext.Cards.RemoveRange(_dbContext.Cards);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while deleting cards");
            }
        }

        public async Task<int> GetTotal()
        {
            try
            {
                var total = await _dbContext.Cards
                    .Include(c => c.Gift)
                    .SumAsync(c => c.Gift.Price);

                return total;
            }
            catch (Exception)
            {
                throw new DataException("Database error while calculating total");
            }
        }
    }
}
