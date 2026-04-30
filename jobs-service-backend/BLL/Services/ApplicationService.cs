using AutoMapper;
using jobs_service_backend.BLL.Repositories.Repositories;
using jobs_service_backend.BLL.Services;
using jobs_service_backend.Data.Entities;
using jobs_service_backend.Data.Enums;
using jobs_service_backend.DTOs;
using jobs_service_backend.DTOs.Common;
using MassTransit;
using Microservices.Contracts.Events;

namespace jobs_service_backend.BLL.Repositories.Services
{
    public class ApplicationService : IApplicationService
    {
        private readonly IApplicationRepository _repository;
        private readonly IJobRepository _jobRepository;
        private readonly IStudentProfileSnapshotReader _profileSnapshotReader;
        private readonly IMapper _mapper;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ILogger<ApplicationService> _logger;

        public ApplicationService(
            IApplicationRepository repository,
            IJobRepository jobRepository,
            IStudentProfileSnapshotReader profileSnapshotReader,
            IMapper mapper,
            IPublishEndpoint publishEndpoint,
            ILogger<ApplicationService> logger)
        {
            _repository = repository;
            _jobRepository = jobRepository;
            _profileSnapshotReader = profileSnapshotReader;
            _mapper = mapper;
            _publishEndpoint = publishEndpoint;
            _logger = logger;
        }

        public async Task<PaginatedListDto<StudentApplicationsListDto>> GetMyApplicationsAsync(Guid studentId, List<ApplicationStatus>? statuses, bool newestFirst, int pageNumber, int pageSize)
        {
            var (pn, ps) = Pagination.Normalize(pageNumber, pageSize);
            var (applications, totalCount) = await _repository.GetMyApplicationsAsync(studentId, statuses, newestFirst, pn, ps);
            var dtos = _mapper.Map<IEnumerable<StudentApplicationsListDto>>(applications);
            return new PaginatedListDto<StudentApplicationsListDto>(dtos, totalCount, pn, ps);
        }

        public async Task<PaginatedListDto<JobApplicationsListDto>> GetApplicationsForJobAsync(int jobId, List<ApplicationStatus>? statuses, bool newestFirst, int pageNumber, int pageSize)
        {
            var (pn, ps) = Pagination.Normalize(pageNumber, pageSize);
            var (applications, totalCount) = await _repository.GetApplicationsForJobAsync(jobId, statuses, newestFirst, pn, ps);

            var applicationList = applications.ToList();
            var dtos = _mapper.Map<List<JobApplicationsListDto>>(applicationList);

            var profileCache = new Dictionary<Guid, StudentProfileDto>();
            for (var i = 0; i < applicationList.Count; i++)
            {
                var studentId = applicationList[i].StudentId;
                if (!profileCache.TryGetValue(studentId, out var profile))
                {
                    profile = await GetStudentProfileFromReadModelAsync(studentId, applicationList[i].JobId);
                    profileCache[studentId] = profile;
                }

                dtos[i].Student = profile;
            }

            return new PaginatedListDto<JobApplicationsListDto>(dtos, totalCount, pn, ps);
        }

        private async Task<StudentProfileDto> GetStudentProfileFromReadModelAsync(Guid studentId, int jobId)
        {
            var local = await _profileSnapshotReader.TryGetAsync(studentId);
            if (local is null)
            {
                _logger.LogWarning("ServiceName={ServiceName} ActionName={ActionName} EventType={EventType} Missing StudentProfileSnapshot StudentId={StudentId} JobId={JobId}", "JobsService", nameof(GetStudentProfileFromReadModelAsync), "ReadModelQuery", studentId, jobId);
            }
            return local ?? new StudentProfileDto();
        }

        public async Task<StudentApplicationsListDto> ApplyToJobAsync(CreateApplicationDto dto, Guid studentId)
        {
            if (await _repository.IsAlreadyAppliedAsync(studentId, dto.JobId))
                throw new InvalidOperationException("You have already applied to this job.");

            var job = await _jobRepository.GetJobByIdAsync(dto.JobId);
            if (job == null || !job.IsActive)
                throw new InvalidOperationException("The job does not exist or is not open for applications.");
            if (job.Deadline.HasValue && job.Deadline.Value < DateTime.UtcNow)
                throw new InvalidOperationException("The application deadline for this job has passed.");

            var application = _mapper.Map<Application>(dto);
            application.StudentId = studentId;

            var created = await _repository.ApplyToJobAsync(application);
            try
            {
                await _publishEndpoint.Publish(
                    new ApplicationSubmittedEvent(
                        created.ApplicationId,
                        created.JobId,
                        created.StudentId,
                        created.AppliedAt));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to publish ApplicationSubmittedEvent for ApplicationId={ApplicationId}", created.ApplicationId);
            }

            return _mapper.Map<StudentApplicationsListDto>(created);
        }

        public async Task<bool> UpdateApplicationStatusAsync(UpdateApplicationStatusDto dto)
        {
            return await _repository.UpdateApplicationStatusAsync(dto);
        }

        public async Task<bool> UpdateNotesAsync(int applicationId, string? notes)
        {
            return await _repository.UpdateNotesAsync(applicationId, notes);
        }
    }
}
