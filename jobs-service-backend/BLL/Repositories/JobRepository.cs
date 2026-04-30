using jobs_service_backend.Data;
using jobs_service_backend.Data.Entities;
using jobs_service_backend.Data.Enums;
using jobs_service_backend.DTOs.Jobs;
using Microsoft.EntityFrameworkCore;

namespace jobs_service_backend.BLL.Repositories.Repositories
{
    public class JobRepository : IJobRepository
    {
        private readonly AppDbContext _context;

        public JobRepository(AppDbContext context)
        {
            _context = context;
        }

        
public async Task<(IEnumerable<Job> Jobs, int TotalCount)> GetAllPublicJobsAsync(List<JobStatus>? statuses, bool newestFirst, int pageNumber, int pageSize)
{
    var query = _context.Jobs
        .AsNoTracking()
        .Include(j => j.Tags)
        .Where(j => !j.IsPrivate && j.IsActive);

    if (statuses != null && statuses.Count > 0)
        query = query.Where(j => statuses.Contains(j.Status));

    query = newestFirst
        ? query.OrderByDescending(j => j.CreatedAt)
        : query.OrderBy(j => j.CreatedAt);

    var totalCount = await query.CountAsync();
    var jobs = await query
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (jobs, totalCount);
}

public async Task<(IEnumerable<Job> Jobs, int TotalCount)> SearchJobsAsync(JobSearchFiltersDto filters, int pageNumber, int pageSize)
{
    var query = _context.Jobs
        .AsNoTracking()
        .Include(j => j.Tags)
        .Where(j => j.IsActive)
        .AsQueryable();

    if (!string.IsNullOrEmpty(filters.FreeText))
        query = query.Where(j => j.Title.Contains(filters.FreeText)
                              || j.CompanyName.Contains(filters.FreeText)
                              || j.Description.Contains(filters.FreeText));

    if (!string.IsNullOrEmpty(filters.Location))
        query = query.Where(j => j.Location.Contains(filters.Location));

    if (filters.Field.HasValue)
        query = query.Where(j => j.Field == filters.Field.Value);

    if (filters.TagIds != null && filters.TagIds.Any())
        query = query.Where(j => j.Tags.Any(t => filters.TagIds.Contains(t.TagId)));

    if (filters.Statuses != null && filters.Statuses.Count > 0)
        query = query.Where(j => filters.Statuses.Contains(j.Status));

    query = filters.NewestFirst
        ? query.OrderByDescending(j => j.CreatedAt)
        : query.OrderBy(j => j.CreatedAt);

    var totalCount = await query.CountAsync();
    var jobs = await query
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (jobs, totalCount);
}

        public async Task<Job?> GetJobByIdAsync(int id)
        {
            return await _context.Jobs
                .Include(j => j.Tags)
                .FirstOrDefaultAsync(j => j.JobId == id && j.IsActive);
        }

        public async Task<Job?> GetJobByIdIncludingInactiveAsync(int id)
        {
            return await _context.Jobs
                .Include(j => j.Tags)
                .FirstOrDefaultAsync(j => j.JobId == id);
        }

        public async Task<Job> CreateJobAsync(Job job, List<int> tagIds)
        {
            if (tagIds != null && tagIds.Any())
            {
                var tags = await _context.Tags.Where(t => tagIds.Contains(t.TagId)).ToListAsync();
                job.Tags = tags;
            }

            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();
            return job;
        }

        public async Task UpdateJobAsync(Job job, List<int> tagIds)
        {
            var existingJob = await _context.Jobs
                .Include(j => j.Tags)
                .FirstOrDefaultAsync(j => j.JobId == job.JobId);

            if (existingJob != null)
            {
                _context.Entry(existingJob).CurrentValues.SetValues(job);
                
                existingJob.Tags.Clear();
                if (tagIds != null && tagIds.Any())
                {
                    var tags = await _context.Tags.Where(t => tagIds.Contains(t.TagId)).ToListAsync();
                    foreach (var tag in tags) existingJob.Tags.Add(tag);
                }

                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteJobAsync(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job != null)
            {
                job.IsActive = false; 
                await _context.SaveChangesAsync();
            }
        }
    }
}