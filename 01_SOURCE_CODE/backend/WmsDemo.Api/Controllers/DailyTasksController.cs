using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/daily-tasks")]
public sealed class DailyTasksController(DailyTasksRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetTasks(
        [FromQuery(Name = "user_id")] Guid? userId,
        [FromQuery(Name = "work_date")] string? workDate,
        [FromQuery(Name = "from_date")] string? fromDate,
        [FromQuery(Name = "to_date")] string? toDate,
        [FromQuery] string? warehouse,
        [FromQuery(Name = "schedule_status")] string? scheduleStatus,
        [FromQuery] string? q,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        bool isAdmin = RbacPolicy.IsAdmin(caller.Role);
        var (summary, items, staffOptions, staffStats) = await repo.GetTasksAsync(
            caller.UserId, isAdmin, userId, workDate, warehouse, scheduleStatus, q, ct, fromDate, toDate);

        return Ok(new
        {
            is_admin = isAdmin,
            summary,
            items,
            staff_options = staffOptions,
            staff_stats = staffStats
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask(
        [FromBody] CreateDailyTaskRequest req,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (req is null || string.IsNullOrWhiteSpace(req.Title))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc nhập nội dung công việc."));
        }

        try
        {
            StaffDailyTaskDto created = await repo.CreateTaskAsync(req, caller.UserId, RbacPolicy.IsAdmin(caller.Role), ct);
            return Created($"/api/v1/daily-tasks/{created.TaskId}", created);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpPatch("{task_id:long}")]
    public async Task<IActionResult> UpdateTask(
        [FromRoute(Name = "task_id")] long taskId,
        [FromBody] UpdateDailyTaskRequest req,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        try
        {
            StaffDailyTaskDto? updated = await repo.UpdateTaskAsync(taskId, req, caller.UserId, RbacPolicy.IsAdmin(caller.Role), ct);
            return updated is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy đầu việc #{taskId}."))
                : Ok(updated);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpDelete("{task_id:long}")]
    public async Task<IActionResult> DeleteTask(
        [FromRoute(Name = "task_id")] long taskId,
        [FromQuery] string? reason = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdmin(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenAdminOnly, "Chỉ Quản trị viên mới được phép xóa công việc hàng ngày."));
        }

        try
        {
            bool deleted = await repo.DeleteTaskAsync(taskId, caller.UserId, true, reason, ct);
            return deleted
                ? Ok(new { deleted = true, task_id = taskId })
                : NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy đầu việc #{taskId}."));
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }
}
