using Microsoft.EntityFrameworkCore;
using project.DAL.Interface;
using 
    project.Models;

namespace project.DAL
{
    public class UserDAL : IUserDAL
    {
        private readonly ProjectDbContext _dbContext;

        public UserDAL(ProjectDbContext context)
        {
            _dbContext = context;
        }

        public async Task Add(User user)
        {
            await _dbContext.Users.AddAsync(user);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<User?> GetByEmail(string email)
        {
            return await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<List<Card>> GetCards(int userId)
        {
            var cards = await _dbContext.Cards
                .Include(c => c.Gift)
                .Where(c => c.UserId == userId)
                .ToListAsync();

            return cards;
        }
        //?????????????????????????????????????????????????
        public async Task Update(User user)
        {
            _dbContext.Users.Update(user);
            await _dbContext.SaveChangesAsync();
        }
    }
}
