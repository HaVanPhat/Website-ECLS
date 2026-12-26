using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Công việc nội bộ. Đường đi của một việc: Todo, người làm gửi kiểm tra thì sang InReview,
// quản trị viên duyệt thì sang Done, trả lại thì về Todo.
public class WorkTaskService
{
    private readonly AppDbContext _db;
    private readonly ActivityLogger _activityLogger;

    public WorkTaskService(AppDbContext db, ActivityLogger activityLogger)
    {
        _db = db;
        _activityLogger = activityLogger;
    }

    // Hạn tính theo ngày ở Việt Nam, không theo ngày của máy chủ.
    private static DateOnly Today => VietnamTime.ToDate(DateTime.UtcNow);

    public async Task<PagedResult<WorkTaskDto>> GetListAsync(WorkTaskQuery query, int userId, bool isAdmin)
    {
        // Nhân viên chỉ thấy việc của mình, dù có gửi AssigneeId của người khác.
        var assigneeId = isAdmin ? query.AssigneeId : userId;
        var today = Today;
        var tasks = _db.WorkTasks.AsQueryable();

        if (assigneeId != null)
        {
            tasks = tasks.Where(t => t.AssigneeId == assigneeId);
        }

        tasks = query.State switch
        {
            WorkTaskState.Todo => tasks.Where(t => t.Status == WorkTaskStatus.Todo && t.DueDate >= today),
            WorkTaskState.Overdue => tasks.Where(t => t.Status == WorkTaskStatus.Todo && t.DueDate < today),
            WorkTaskState.InReview => tasks.Where(t => t.Status == WorkTaskStatus.InReview),
            WorkTaskState.Done => tasks.Where(t => t.Status == WorkTaskStatus.Done),
            _ => tasks
        };

        var totalItems = await tasks.CountAsync();

        // Việc đã xong xuống cuối, còn lại thì hạn gần nhất ở trên.
        var items = await tasks
            .OrderBy(t => t.Status == WorkTaskStatus.Done)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new WorkTaskDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                AssigneeId = t.AssigneeId,
                AssigneeName = t.Assignee.FullName,
                CreatedByName = t.CreatedBy.FullName,
                DueDate = t.DueDate,
                State = t.Status == WorkTaskStatus.Done ? WorkTaskState.Done
                    : t.Status == WorkTaskStatus.InReview ? WorkTaskState.InReview
                    : t.DueDate < today ? WorkTaskState.Overdue
                    : WorkTaskState.Todo,
                ReturnReason = t.ReturnReason,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<WorkTaskDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems
        };
    }

    public async Task<List<AssigneeDto>> GetAssigneesAsync()
    {
        return await AssignableUsers()
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Select(u => new AssigneeDto { Id = u.Id, FullName = u.FullName, Email = u.Email! })
            .ToListAsync();
    }

    public async Task<WorkTaskResult> CreateAsync(SaveWorkTaskRequest request, int userId)
    {
        if (request.DueDate < Today)
        {
            return WorkTaskResult.DueDateInPast;
        }

        if (!await AssignableUsers().AnyAsync(u => u.Id == request.AssigneeId))
        {
            return WorkTaskResult.InvalidAssignee;
        }

        var task = new WorkTask
        {
            Title = request.Title.Trim(),
            Description = CleanDescription(request),
            AssigneeId = request.AssigneeId!.Value,
            CreatedById = userId,
            DueDate = request.DueDate!.Value
        };

        // Phải lưu việc trước để có Id cho nhật ký, nên cần transaction bọc hai lần lưu.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        _db.WorkTasks.Add(task);
        await _db.SaveChangesAsync();
        _activityLogger.Add(ActivityAction.TaskCreated, task.Id, task.Title);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return WorkTaskResult.Success;
    }

    // Chỉ sửa được việc chưa gửi kiểm tra, để yêu cầu không đổi trong lúc đang duyệt.
    public async Task<WorkTaskResult> UpdateAsync(int id, SaveWorkTaskRequest request)
    {
        var current = await _db.WorkTasks
            .Where(t => t.Id == id)
            .Select(t => new { t.DueDate })
            .SingleOrDefaultAsync();
        if (current == null)
        {
            return WorkTaskResult.NotFound;
        }

        // Giữ nguyên hạn cũ thì được, nhờ vậy vẫn sửa được nội dung của việc đã quá hạn.
        if (request.DueDate != current.DueDate && request.DueDate < Today)
        {
            return WorkTaskResult.DueDateInPast;
        }

        if (!await AssignableUsers().AnyAsync(u => u.Id == request.AssigneeId))
        {
            return WorkTaskResult.InvalidAssignee;
        }

        var title = request.Title.Trim();
        var description = CleanDescription(request);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var updated = await _db.WorkTasks
            .Where(t => t.Id == id && t.Status == WorkTaskStatus.Todo)
            .ExecuteUpdateAsync(set => set
                .SetProperty(t => t.Title, title)
                .SetProperty(t => t.Description, description)
                .SetProperty(t => t.AssigneeId, request.AssigneeId!.Value)
                .SetProperty(t => t.DueDate, request.DueDate!.Value));
        if (updated == 0)
        {
            return WorkTaskResult.WrongStatus;
        }

        _activityLogger.Add(ActivityAction.TaskUpdated, id, title);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return WorkTaskResult.Success;
    }

    // Người làm báo đã làm xong. Việc của người khác thì coi như không tìm thấy, kể cả với quản trị viên.
    public async Task<WorkTaskResult> SubmitAsync(int id, int userId)
    {
        return await ChangeStatusAsync(
            _db.WorkTasks.Where(t => t.Id == id && t.AssigneeId == userId),
            WorkTaskStatus.Todo, WorkTaskStatus.InReview, ActivityAction.TaskSubmitted);
    }

    public async Task<WorkTaskResult> ApproveAsync(int id)
    {
        return await ChangeStatusAsync(
            _db.WorkTasks.Where(t => t.Id == id),
            WorkTaskStatus.InReview, WorkTaskStatus.Done, ActivityAction.TaskApproved);
    }

    public async Task<WorkTaskResult> ReturnAsync(int id, string reason)
    {
        return await ChangeStatusAsync(
            _db.WorkTasks.Where(t => t.Id == id),
            WorkTaskStatus.InReview, WorkTaskStatus.Todo, ActivityAction.TaskReturned, reason.Trim());
    }

    private async Task<WorkTaskResult> ChangeStatusAsync(
        IQueryable<WorkTask> taskQuery, WorkTaskStatus from, WorkTaskStatus to,
        ActivityAction action, string? returnReason = null)
    {
        var task = await taskQuery.Select(t => new { t.Id, t.Title }).SingleOrDefaultAsync();
        if (task == null)
        {
            return WorkTaskResult.NotFound;
        }

        // Kiểm tra trạng thái ngay trong câu UPDATE. Hai người cùng bấm thì chỉ một người thành công.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var updated = await taskQuery
            .Where(t => t.Status == from)
            .ExecuteUpdateAsync(set => set
                .SetProperty(t => t.Status, to)
                // Không trả lại thì giữ lý do cũ, để lúc duyệt lại còn biết lần trước cần sửa gì.
                .SetProperty(t => t.ReturnReason, t => returnReason ?? t.ReturnReason));
        if (updated == 0)
        {
            return WorkTaskResult.WrongStatus;
        }

        // Không ghi lý do trả lại vào nhật ký, vì mọi nhân viên đều xem được trang Lịch sử.
        _activityLogger.Add(action, task.Id, task.Title);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return WorkTaskResult.Success;
    }

    // Nhân viên và quản trị viên không bị khóa. Quản trị viên cũng có vai trò Staff nên chỉ cần xét Staff.
    private IQueryable<AppUser> AssignableUsers()
    {
        var staffIds = from userRole in _db.UserRoles
            join role in _db.Roles on userRole.RoleId equals role.Id
            where role.Name == AppRoles.Staff
            select userRole.UserId;

        return _db.Users.Where(u => staffIds.Contains(u.Id) && u.LockoutEnd != AppUser.LockedForever);
    }

    private static string? CleanDescription(SaveWorkTaskRequest request)
    {
        return string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }
}
