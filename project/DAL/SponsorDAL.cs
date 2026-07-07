using Microsoft.EntityFrameworkCore;
using project.DAL.Interface;
using project.Models;
using project.Models.DTO;
using System.Data;

namespace project.DAL
{
    public class SponsorDAL : ISponsorDAL
    {
        private readonly ProjectDbContext _dbContext;

        public SponsorDAL(ProjectDbContext projectDbContext)
        {
            _dbContext = projectDbContext;
        }

        public async Task<List<Sponsor>> Get()
        {
            try
            {
                return await _dbContext.Sponsors
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching sponsors");
            }
        }

        public async Task<Sponsor?> Get(int id)
        {
            try
            {
                var sponsor = await _dbContext.Sponsors
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (sponsor == null)
                    throw new KeyNotFoundException("Sponsor not found");

                return sponsor;
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching sponsor");
            }
        }

        public async Task Add(Sponsor sponsor)
        {
            await _dbContext.Sponsors.AddAsync(sponsor);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while saving sponsor");
            }
        }

        public async Task Delete(int id)
        {
            var sponsor = await _dbContext.Sponsors.FindAsync(id);
            if (sponsor == null)
                throw new KeyNotFoundException("Sponsor not found");

            bool cardsExist = await _dbContext.Cards
                .AnyAsync(c => c.Gift.SponsorId == id);

            //בדיקה האם נרכשו כבר כרטיסים למתנה שתרם - א"א למחוק  
            if (cardsExist) throw new InvalidOperationException("This sponsor cannot be deleted because at least one of their gifts already has tickets assigned.");

            _dbContext.Sponsors.Remove(sponsor);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while deleting sponsor");
            }
        }

        public async Task Update(Sponsor sponsor)
        {
            var existingSponsor = await _dbContext.Sponsors.FindAsync(sponsor.Id);

            if (existingSponsor == null)
                throw new KeyNotFoundException("Sponsor not found");
            existingSponsor.FirstName = sponsor.FirstName;
            existingSponsor.LastName = sponsor.LastName;
            existingSponsor.Phone = sponsor.Phone;
            existingSponsor.Email = sponsor.Email;
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while updating sponsor");
            }
        }

        public async Task<List<Gift>> GetGifts(int sponsorId)
        {
            var sponsorExists = await _dbContext.Sponsors
                    .AnyAsync(s => s.Id == sponsorId);

            if (!sponsorExists)
                throw new KeyNotFoundException("Sponsor not found");

            try
            {
                return await _dbContext.Gifts
                    .Where(g => g.SponsorId == sponsorId)
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception)
            {
                throw new DataException("Database error while fetching sponsor gifts");
            }
        }
        public async Task<List<Sponsor>> FilterSponsors(SponsorFilterDTO filter)
        {
            try
            {
                var query = _dbContext.Sponsors
                    .Include(s => s.Gifts)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(filter.Name))
                {
                    query = query.Where(s =>
                        s.FirstName.Contains(filter.Name) ||
                        s.LastName.Contains(filter.Name));
                }

                if (!string.IsNullOrWhiteSpace(filter.Email))
                {
                    query = query.Where(s => s.Email.Contains(filter.Email));
                }

                if (!string.IsNullOrWhiteSpace(filter.GiftName))
                {
                    query = query.Where(s =>
                        s.Gifts.Any(g => g.Name.Contains(filter.GiftName)));
                }

                var result = await query.AsNoTracking().ToListAsync();

                if (!result.Any())
                    throw new KeyNotFoundException("No sponsors found matching the filter");

                return result;
            }
            catch (Exception)
            {
                throw new DataException("Database error while filtering sponsors");
            }
        }
    }
}
