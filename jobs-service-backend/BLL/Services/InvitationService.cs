using AutoMapper;
using jobs_service_backend.BLL.Repositories.Repositories;
using jobs_service_backend.DTOs.Common;
using jobs_service_backend.DTOs.Invitations;

namespace jobs_service_backend.BLL.Repositories.Services
{
    /// <summary>
    /// Default implementation of <see cref="IInvitationService"/> using EF repositories and AutoMapper.
    /// </summary>
    public class InvitationService : IInvitationService
    {
        private readonly IInvitationRepository _repository;
        private readonly IMapper _mapper;

        public InvitationService(IInvitationRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task SendInvitationsAsync(int jobId, List<Guid> studentIds)
        {
            await _repository.SendInvitationsAsync(jobId, studentIds);

            // TODO: send email notifications to invited students
        }

        /// <inheritdoc />
        public async Task<PaginatedListDto<InvitationDto>> GetMyInvitationsAsync(Guid studentId, int pageNumber, int pageSize)
        {
            var (pn, ps) = Pagination.Normalize(pageNumber, pageSize);
            var (invitations, totalCount) = await _repository.GetMyInvitationsAsync(studentId, pn, ps);
            var dtos = _mapper.Map<IEnumerable<InvitationDto>>(invitations);
            return new PaginatedListDto<InvitationDto>(dtos, totalCount, pn, ps);
        }

        /// <inheritdoc />
        public async Task<PaginatedListDto<InvitationDto>> GetMyNewInvitationsAsync(Guid studentId, int pageNumber, int pageSize)
        {
            var (pn, ps) = Pagination.Normalize(pageNumber, pageSize);
            var (invitations, totalCount) = await _repository.GetMyNewInvitationsAsync(studentId, pn, ps);
            var dtos = _mapper.Map<IEnumerable<InvitationDto>>(invitations);
            return new PaginatedListDto<InvitationDto>(dtos, totalCount, pn, ps);
        }

        /// <inheritdoc />
        public Task<bool> MarkInvitationViewedAsync(int invitationId, Guid studentId) =>
            _repository.MarkInvitationViewedAsync(invitationId, studentId);
    }
}
