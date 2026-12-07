using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services
{
    public class ForumService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly ILogger<ForumService> _logger;

        public ForumService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }
        public ForumService(ApplicationDbContext dbContext, ILogger<ForumService> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<Forum> GetAsync(int id)
        {
            try
            {
                return await _dbContext.Forums.FindAsync(id);
            }
            catch (Exception e)
            {
                _logger.LogError("Forum {ForumId} not found", id);
                throw;
            }
        }

        public async Task<List<Forum>> GetAllAsync()
        {
            try
            {
                return await _dbContext.Forums.ToListAsync();
            }
            catch
            {
                _logger.LogError("Failed to get forums list");
                throw;
            }
        }

        public async Task AddAsync(Forum forum)
        {
            try
            {
                _dbContext.Forums.Add(forum);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning("Failed to add forum with id {ForumId}", forum.Id);
                throw;
            }
        }

        public async Task UpdateAsync(Forum forum)
        {
            Forum oldForum = await GetAsync(forum.Id);

            oldForum.Name = forum.Name;
            oldForum.Description = forum.Description;
            oldForum.DiscussionThreads =  forum.DiscussionThreads;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to update forum {ForumId}", forum.Id);
                throw;
            }
        }
    }

}
