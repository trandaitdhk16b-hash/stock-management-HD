namespace WmsDemo.Core.Domain;

public sealed record StaffDailyTaskDto(
    long TaskId,
    string WorkDate,
    Guid AssignedUserId,
    string AssignedUsername,
    string AssignedFullName,
    string AssignedRole,
    string Title,
    string? Description,
    string WarehouseScope,
    string? WorkshopCode,
    DateTimeOffset? Deadline,
    string Status,
    string ScheduleStatus,
    string? ResultNote,
    DateTimeOffset? CompletedAt,
    bool IsLocked,
    Guid CreatedByUserId,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record StaffDailyTaskSummaryDto(
    int Total,
    int OnTimeCount,
    int CompletedLateCount,
    int OverdueCount,
    int InProgressCount);

public sealed record StaffMemberOptionDto(
    Guid UserId,
    string Username,
    string FullName,
    string Role,
    string HomePlantCode);

public sealed record StaffTaskPerfStatDto(
    Guid UserId,
    string Username,
    string FullName,
    string Role,
    int Total,
    int OnTimeCount,
    int CompletedLateCount,
    int OverdueCount,
    int InProgressCount);

public sealed record CreateDailyTaskRequest(
    string WorkDate,
    string Title,
    string? Description = null,
    string? WarehouseScope = "ALL",
    string? WorkshopCode = null,
    DateTimeOffset? Deadline = null,
    string? Status = "COMPLETED",
    string? ResultNote = null,
    Guid? AssignedUserId = null);

public sealed record UpdateDailyTaskRequest(
    string? WorkDate = null,
    string? Title = null,
    string? Description = null,
    string? WarehouseScope = null,
    string? WorkshopCode = null,
    DateTimeOffset? Deadline = null,
    string? Status = null,
    string? ResultNote = null,
    bool? IsLocked = null,
    string? Reason = null);
