using Microsoft.EntityFrameworkCore;
using project.DAL.Interface;
using project.Models;
using project.Models.DTO;
using System.Data;

namespace project.DAL
{
    public class GiftDAL : IGiftDAl
    {
        private readonly ProjectDbContext _dbContext;

        public GiftDAL(ProjectDbContext projectDbContext)
        {
            _dbContext = projectDbContext;
        }

        public async Task<List<Gift>> Get()
        {
            try
            {
                return await _dbContext.Gifts
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching gifts");
            }
        }

        public async Task<Gift?> Get(int id)
        {
            try
            {
                var gift = await _dbContext.Gifts
                    .FirstOrDefaultAsync(g => g.Id == id);

                if (gift == null)
                    throw new KeyNotFoundException("Gift not found");

                return gift;
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching gift");
            }
        }
        public async Task Add(Gift gift)
        {
            bool sponsorExists = await _dbContext.Sponsors
            .AnyAsync(s => s.Id == gift.SponsorId);

            if (!sponsorExists)
                throw new KeyNotFoundException("Sponsor does not exist");

            await _dbContext.Gifts.AddAsync(gift);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while saving gift");
            }
        }
        public async Task Delete(int id)
        {
            var gift = await _dbContext.Gifts.FindAsync(id);
            if (gift == null)
                throw new KeyNotFoundException("Gift not found");

            //בדיקה שאין למתנה כרטיסים
            bool cards = await _dbContext.Cards
                .AnyAsync(c => c.GiftId == id);
            if (cards)
            {
                throw new InvalidOperationException("This gift already has tickets assigned and cannot be deleted");
            }
            _dbContext.Gifts.Remove(gift);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while deleting gift");
            }
        }

        public async Task Update(Gift gift)
        {
            //בדיקה שקיימת כזו מתנה
            var existingGift = await _dbContext.Gifts.FindAsync(gift.Id);

            if (existingGift == null)
                throw new KeyNotFoundException("Gift not found");

            if (existingGift.IsDrawn)
                throw new InvalidOperationException("Cannot update a drawn gift");

            bool sponsorExists = await _dbContext.Sponsors
             .AnyAsync(s => s.Id == gift.SponsorId);

            if (!sponsorExists)
                throw new KeyNotFoundException("Sponsor does not exist");

            existingGift.Name = gift.Name;
            existingGift.Description = gift.Description;
            existingGift.Amount = gift.Amount;
            existingGift.SponsorId = gift.SponsorId;
            existingGift.ImageUrl = gift.ImageUrl;
            existingGift.Price = gift.Price;
            existingGift.Category = gift.Category;
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while updating gift");
            }
        }
        //רוכשים למתנה
        public async Task<List<User>> GetUsers(int giftId)
        {
            // בדיקה שהמתנה קיימת
            var giftExists = await _dbContext.Gifts
                .AnyAsync(g => g.Id == giftId);

            if (!giftExists)
                throw new KeyNotFoundException("Gift not found");

            try
            {
                return await _dbContext.Cards
                    .Where(c => c.GiftId == giftId)
                    .Include(c => c.User)
                    .Select(c => c.User)
                    .Distinct()
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching buyers");
            }
        }
        public async Task<List<User>> GetWinners(int giftId)
        {
            try
            {
                var gift = await _dbContext.Gifts
                    .Include(g => g.Winners)
                    .ThenInclude(r => r.Winner)
                    .FirstOrDefaultAsync(g => g.Id == giftId);

                if (gift == null)
                    throw new KeyNotFoundException("Gift not found");

                if (!gift.IsDrawn)
                    throw new InvalidOperationException("Gift has not been drawn yet");

                return gift.Winners
                    .Select(r => r.Winner)
                    .Distinct()
                    .ToList();
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching winners");
            }
        }

        public async Task<List<Gift>> FilterGifts(GiftFilterDTO giftFilter)
        {
            try
            {
                var query = _dbContext.Gifts
                    .Include(g => g.sponsor)
                    .Include(g => g.Cards)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(giftFilter.GiftName))
                {
                    query = query.Where(g =>
                        g.Name.Contains(giftFilter.GiftName));
                }

                if (!string.IsNullOrWhiteSpace(giftFilter.SponsorName))
                {
                    query = query.Where(g =>
                        g.sponsor.FirstName.Contains(giftFilter.SponsorName) ||
                        g.sponsor.LastName.Contains(giftFilter.SponsorName));
                }

                if (giftFilter.BuyersCount != null)
                {
                    query = query.Where(g =>
                        g.Cards.Count == giftFilter.BuyersCount);
                }

                var result = await query
                    .AsNoTracking()
                    .ToListAsync();

                if (!result.Any())
                    throw new KeyNotFoundException("No gifts found matching search criteria");

                return result;

            }
            catch (Exception)
            {
                throw new DataException("Database error while filtering gifts");
            }
        }

        public async Task ResetAllDrawStatus()
        {
            var gifts = await _dbContext.Gifts.ToListAsync();
            foreach (var gift in gifts)
            {
                gift.IsDrawn = false;
            }

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while resetting system");
            }
        }
        public async Task<List<Gift>> GetSortedByBuyers()
        {
            try
            {
                return await _dbContext.Gifts
                    .Include(g => g.Cards)
                    .OrderByDescending(g => g.Cards.Count)
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while sorting gifts by buyers");
            }
        }
        public async Task<List<Gift>> GetSortedByPrice()
        {
            try
            {
                return await _dbContext.Gifts
                    .OrderByDescending(g => g.Price)
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while sorting gifts by price");
            }
        }

        public async Task DecrementAvailableTickets(int giftId, int quantity)
        {
            var gift = await _dbContext.Gifts.FindAsync(giftId);

            if (gift == null)
                throw new KeyNotFoundException("Gift not found");

            if (gift.AvailableTickets < quantity)
                throw new InvalidOperationException("Not enough tickets available for this gift");

            gift.AvailableTickets -= quantity;
        }
    }
}