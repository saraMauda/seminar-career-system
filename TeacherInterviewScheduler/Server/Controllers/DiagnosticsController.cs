using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingService.BLL.Services;
using SchedulingService.DTOs.ReadModels;

namespace SchedulingService.Controllers;

[ApiController]
[Authorize]
[Route("api/diagnostics")]
public sealed class DiagnosticsController : ControllerBase
{
    private readonly IJobProjectionQuery _jobProjectionQuery;

    public DiagnosticsController(IJobProjectionQuery jobProjectionQuery)
    {
        _jobProjectionQuery = jobProjectionQuery;
    }

    /// <summary>
    /// Verifies job data availability from the local JobProjections read model (event-synchronized).
    /// </summary>
    [HttpGet("jobs/{jobId:int}")]
    public async Task<IActionResult> CheckJobProjectionAvailability(
        [FromRoute] int jobId,
        CancellationToken cancellationToken)
    {
        if (jobId <= 0)
            return BadRequest("jobId must be greater than 0.");

        var job = await _jobProjectionQuery.GetJobAsync(jobId, cancellationToken);
        if (job is null)
            return NotFound("Job not found in local JobProjections (awaiting sync or inactive).");

        return Ok(job);
    }
}
