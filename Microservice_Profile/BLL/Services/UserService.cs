using MassTransit;
using Microsoft.EntityFrameworkCore;
using student_profile.BLL.Services;
using student_profile.Data.Context;
using student_profile.Data.Models;
using student_profile.DTOs;

namespace student_profile.BLL;

public interface IUserService
{
    Task<UserDto?> GetByIdAsync(Guid userId, CancellationToken ct = default);
    Task<UserDto> CreateAsync(UserDto user, CancellationToken ct = default);
}

public class UserService : IUserService
{
    private readonly AppDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext context, IPublishEndpoint publishEndpoint, ILogger<UserService> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task<UserDto?> GetByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var entity = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        return entity is null ? null : new UserDto { Id = entity.Id };
    }

    public async Task<UserDto> CreateAsync(UserDto user, CancellationToken ct = default)
    {
        var entity = new User
        {
            Id = user.Id == Guid.Empty ? Guid.NewGuid() : user.Id
        };

        _context.Users.Add(entity);
        await _context.SaveChangesAsync(ct);

        user.Id = entity.Id;

        var emptyProfile = new StudentProfileDto
        {
            UserId = entity.Id,
            Name = string.Empty,
            Email = string.Empty,
            Phone = string.Empty,
            Address = string.Empty
        };
        await StudentProfileSnapshotPublishing.TryPublishAsync(_publishEndpoint, _logger, emptyProfile, ct);

        return user;
    }
}

