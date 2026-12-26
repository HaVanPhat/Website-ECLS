using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Công việc nội bộ. Đường đi của một việc: mới giao là Unseen, người làm đã xem thì sang Todo,
// gửi kiểm tra thì sang InReview, quản trị viên duyệt thì sang Done, trả lại thì về Unseen.
public class WorkTaskService
{
    // Việc còn phải làm. Chỉ các trạng thái này mới sửa được, gửi kiểm tra được và tính quá hạn.
    private static readonly WorkTaskStatus[] OpenStatuses = [WorkTaskStatus.Unseen, WorkTaskStatus.Todo];

    private readonly AppDbContext _db;
    private readonly ActivityLogger _activityLogger;
    private readonly TaskFileStorage _fileStorage;

    public WorkTaskService(AppDbContext db, ActivityLogger activityLogger, TaskFileStorage fileStorage)
    {
        _db = db;
        _activityLogger = activityLogger;
        _fileStorage = fileStorage;
    }

    // Hạn tính theo ngày ở Việt Nam, không theo ngày của máy chủ.
    private static DateOnly Today => VietnamTime.ToDate(DateTime.UtcNow);

    public async Task<PagedResult<WorkTaskDto>> GetListAsync(WorkTaskQuery query, int userId, bool isAdmin)
    {
        var today = Today;
        var tasks = _db.WorkTasks.AsQueryable();

        if (query.AssigneeId != null)
        {
            tasks = tasks.Where(t => t.AssigneeId == query.AssigneeId);
        }

        tasks = query.State switch
        {
            // Gồm cả việc quá hạn mà chưa xem, để khớp với số thông báo.
            WorkTaskState.Unseen => tasks.Where(t => t.Status == WorkTaskStatus.Unseen),
            WorkTaskState.Todo => tasks.Where(t => t.Status == WorkTaskStatus.Todo && t.DueDate >= today),
            WorkTaskState.Overdue => tasks.Where(t => OpenStatuses.Contains(t.Status) && t.DueDate < today),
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
                AttachmentName = t.AttachmentName,
                ReportName = t.ReportName,
                AssigneeId = t.AssigneeId,
                AssigneeName = t.Assignee.FullName,
                CreatedByName = t.CreatedBy.FullName,
                DueDate = t.DueDate,
                State = t.Status == WorkTaskStatus.Done ? WorkTaskState.Done
                    : t.Status == WorkTaskStatus.InReview ? WorkTaskState.InReview
                    : t.DueDate < today ? WorkTaskState.Overdue
                    : t.Status == WorkTaskStatus.Unseen ? WorkTaskState.Unseen
                    : WorkTaskState.Todo,
                IsUnseen = t.Status == WorkTaskStatus.Unseen,
                ReturnReason = isAdmin || t.AssigneeId == userId ? t.ReturnReason : null,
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

    // Số việc chưa xem của chính người này, hiện trên nút Quản trị và mục Công việc.
    public async Task<int> CountUnseenAsync(int userId)
    {
        return await _db.WorkTasks.CountAsync(t => t.AssigneeId == userId && t.Status == WorkTaskStatus.Unseen);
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

        var (fileResult, storedName) = await SaveFileAsync(request.Attachment);
        if (fileResult != WorkTaskResult.Success)
        {
            return fileResult;
        }

        var task = new WorkTask
        {
            Title = request.Title.Trim(),
            Description = CleanDescription(request),
            AttachmentName = storedName == null ? null : GetOriginalName(request.Attachment!),
            AttachmentStoredName = storedName,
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
            .Select(t => new { t.DueDate, t.AttachmentStoredName })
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

        var (fileResult, storedName) = await SaveFileAsync(request.Attachment);
        if (fileResult != WorkTaskResult.Success)
        {
            return fileResult;
        }

        var changesAttachment = storedName != null || request.RemoveAttachment;
        var attachmentName = storedName == null ? null : GetOriginalName(request.Attachment!);
        var title = request.Title.Trim();
        var description = CleanDescription(request);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var updated = await _db.WorkTasks
            .Where(t => t.Id == id && OpenStatuses.Contains(t.Status))
            .ExecuteUpdateAsync(set =>
            {
                set.SetProperty(t => t.Title, title)
                    .SetProperty(t => t.Description, description)
                    // Đổi sang người khác thì người mới chưa xem việc này.
                    .SetProperty(t => t.Status,
                        t => t.AssigneeId == request.AssigneeId!.Value ? t.Status : WorkTaskStatus.Unseen)
                    .SetProperty(t => t.AssigneeId, request.AssigneeId!.Value)
                    .SetProperty(t => t.DueDate, request.DueDate!.Value);
                if (changesAttachment)
                {
                    set.SetProperty(t => t.AttachmentName, attachmentName)
                        .SetProperty(t => t.AttachmentStoredName, storedName);
                }
            });
        if (updated == 0)
        {
            // Việc không được sửa thì file vừa lưu cũng thừa.
            _fileStorage.Delete(storedName);
            return WorkTaskResult.WrongStatus;
        }

        _activityLogger.Add(ActivityAction.TaskUpdated, id, title);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        // Lưu xong mới xóa file cũ, để lỗi giữa chừng thì việc vẫn còn file.
        if (changesAttachment)
        {
            _fileStorage.Delete(current.AttachmentStoredName);
        }

        return WorkTaskResult.Success;
    }

    // Trả null khi không có việc này, việc không có file, hoặc file không còn trên ổ đĩa.
    public async Task<(Stream Content, string Name)?> OpenFileAsync(int id, bool isReport)
    {
        var file = await _db.WorkTasks
            .Where(t => t.Id == id)
            .Select(t => new
            {
                Name = isReport ? t.ReportName : t.AttachmentName,
                StoredName = isReport ? t.ReportStoredName : t.AttachmentStoredName
            })
            .SingleOrDefaultAsync();
        if (file?.StoredName == null)
        {
            return null;
        }

        var content = _fileStorage.OpenRead(file.StoredName);
        return content == null ? null : (content, file.Name!);
    }

    // Người làm tự chuyển việc của mình qua lại giữa "Chưa xem" và "Chưa hoàn thành".
    // Không ghi nhật ký, vì đây chỉ là đánh dấu cho riêng họ.
    public async Task<WorkTaskResult> SetSeenAsync(int id, int userId, bool isSeen)
    {
        var tasks = _db.WorkTasks.Where(t => t.Id == id && t.AssigneeId == userId);
        if (!await tasks.AnyAsync())
        {
            return WorkTaskResult.NotFound;
        }

        var status = isSeen ? WorkTaskStatus.Todo : WorkTaskStatus.Unseen;
        var updated = await tasks
            .Where(t => OpenStatuses.Contains(t.Status))
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.Status, status));

        return updated == 0 ? WorkTaskResult.WrongStatus : WorkTaskResult.Success;
    }

    // Người làm báo đã làm xong, có thể kèm file báo cáo. Chưa đánh dấu đã xem vẫn gửi được.
    // Việc của người khác thì coi như không tìm thấy, kể cả với quản trị viên.
    public async Task<WorkTaskResult> SubmitAsync(int id, int userId, IFormFile? report)
    {
        var current = await _db.WorkTasks
            .Where(t => t.Id == id && t.AssigneeId == userId)
            .Select(t => new { t.ReportStoredName })
            .SingleOrDefaultAsync();
        if (current == null)
        {
            return WorkTaskResult.NotFound;
        }

        var (fileResult, storedName) = await SaveFileAsync(report);
        if (fileResult != WorkTaskResult.Success)
        {
            return fileResult;
        }

        var reportName = storedName == null ? null : GetOriginalName(report!);
        var result = await ChangeStatusAsync(
            _db.WorkTasks.Where(t => t.Id == id && t.AssigneeId == userId),
            OpenStatuses, WorkTaskStatus.InReview, ActivityAction.TaskSubmitted,
            set =>
            {
                if (storedName != null)
                {
                    set.SetProperty(t => t.ReportName, reportName).SetProperty(t => t.ReportStoredName, storedName);
                }
            });

        // Có file mới: gửi được thì xóa báo cáo cũ, không gửi được thì xóa chính file mới.
        if (storedName != null)
        {
            _fileStorage.Delete(result == WorkTaskResult.Success ? current.ReportStoredName : storedName);
        }

        return result;
    }

    public async Task<WorkTaskResult> ApproveAsync(int id)
    {
        return await ChangeStatusAsync(
            _db.WorkTasks.Where(t => t.Id == id),
            [WorkTaskStatus.InReview], WorkTaskStatus.Done, ActivityAction.TaskApproved);
    }

    // Về "Chưa xem" để người làm nhận được thông báo.
    // Lý do được giữ tới lần trả lại sau, để lúc duyệt lại còn biết lần trước cần sửa gì.
    public async Task<WorkTaskResult> ReturnAsync(int id, string reason)
    {
        return await ChangeStatusAsync(
            _db.WorkTasks.Where(t => t.Id == id),
            [WorkTaskStatus.InReview], WorkTaskStatus.Unseen, ActivityAction.TaskReturned,
            set => set.SetProperty(t => t.ReturnReason, reason.Trim()));
    }

    // setMore là các cột cần đổi thêm cùng lúc với trạng thái.
    private async Task<WorkTaskResult> ChangeStatusAsync(
        IQueryable<WorkTask> taskQuery, WorkTaskStatus[] from, WorkTaskStatus to,
        ActivityAction action, Action<UpdateSettersBuilder<WorkTask>>? setMore = null)
    {
        var task = await taskQuery.Select(t => new { t.Id, t.Title }).SingleOrDefaultAsync();
        if (task == null)
        {
            return WorkTaskResult.NotFound;
        }

        // Kiểm tra trạng thái ngay trong câu UPDATE. Hai người cùng bấm thì chỉ một người thành công.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var updated = await taskQuery
            .Where(t => from.Contains(t.Status))
            .ExecuteUpdateAsync(set =>
            {
                set.SetProperty(t => t.Status, to);
                setMore?.Invoke(set);
            });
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

    // Không chọn file cũng là thành công, khi đó StoredName là null.
    private async Task<(WorkTaskResult Result, string? StoredName)> SaveFileAsync(IFormFile? file)
    {
        if (file == null)
        {
            return (WorkTaskResult.Success, null);
        }

        if (file.Length > TaskFileStorage.MaxMegabytes * 1024 * 1024)
        {
            return (WorkTaskResult.FileTooLarge, null);
        }

        var storedName = await _fileStorage.SaveAsync(file);
        return (storedName == null ? WorkTaskResult.InvalidFile : WorkTaskResult.Success, storedName);
    }

    // Bỏ phần thư mục nếu có, và cắt tên quá dài từ phía trước để giữ lại đuôi file.
    private static string GetOriginalName(IFormFile file)
    {
        var name = file.FileName.Split('/', '\\')[^1];
        return name.Length > 255 ? name[^255..] : name;
    }

    private static string? CleanDescription(SaveWorkTaskRequest request)
    {
        return string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }
}
