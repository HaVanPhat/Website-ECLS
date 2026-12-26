using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test giao việc qua API thật: ai thấy việc nào, ai được đổi trạng thái, nhãn quá hạn và nhật ký.
[Collection(nameof(DatabaseCollection))]
public class WorkTaskTests : IClassFixture<ApiFactory>
{
    private const string TasksUrl = "/api/admin/tasks";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly DateOnly Today = VietnamTime.ToDate(DateTime.UtcNow);

    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public WorkTaskTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _factory = factory;
    }

    [Fact]
    public async Task Submit_Return_Submit_Approve_FollowsTheWholeFlow()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        Assert.Equal(HttpStatusCode.NoContent, await CreateTaskAsync(admin, GetUserId(staff)));
        var task = Assert.Single(await GetTasksAsync(staff));
        Assert.Equal(WorkTaskState.Todo, task.State);

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(staff, task.Id, "submit"));
        Assert.Equal(WorkTaskState.InReview, (await GetOnlyTaskAsync(staff)).State);

        Assert.Equal(HttpStatusCode.NoContent, await ReturnAsync(admin, task.Id, "  Thiếu ảnh sản phẩm "));
        var returned = await GetOnlyTaskAsync(staff);
        Assert.Equal(WorkTaskState.Todo, returned.State);
        Assert.Equal("Thiếu ảnh sản phẩm", returned.ReturnReason);

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(staff, task.Id, "submit"));
        Assert.Equal("Thiếu ảnh sản phẩm", (await GetOnlyTaskAsync(staff)).ReturnReason);
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(admin, task.Id, "approve"));
        Assert.Equal(WorkTaskState.Done, (await GetOnlyTaskAsync(staff)).State);

        await using var db = _database.CreateContext();
        var logs = await db.ActivityLogs
            .Where(l => l.TargetId == task.Id && l.Detail == task.Title)
            .OrderBy(l => l.Id)
            .ToListAsync();
        Assert.Equal(
            [
                ActivityAction.TaskCreated, ActivityAction.TaskSubmitted, ActivityAction.TaskReturned,
                ActivityAction.TaskSubmitted, ActivityAction.TaskApproved
            ],
            logs.Select(l => l.Action));
        Assert.Equal(AccountRole.Staff, logs[1].UserRole);
        Assert.Equal(AccountRole.Admin, logs[4].UserRole);
    }

    // Đây là quy định chính: nhân viên không tự đánh dấu hoàn thành.
    [Fact]
    public async Task Staff_CannotApproveOwnTask()
    {
        var staff = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff), status: WorkTaskStatus.InReview);

        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(staff, id, "approve"));
        Assert.Equal(HttpStatusCode.Forbidden, await ReturnAsync(staff, id, "Tự trả lại"));
        Assert.Equal(WorkTaskState.InReview, (await GetOnlyTaskAsync(staff)).State);
    }

    [Fact]
    public async Task Approve_WhenNotSubmitted_Returns409()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff));

        Assert.Equal(HttpStatusCode.Conflict, await PostAsync(admin, id, "approve"));
        Assert.Equal(HttpStatusCode.Conflict, await ReturnAsync(admin, id, "Chưa làm"));
        Assert.Equal(WorkTaskState.Todo, (await GetOnlyTaskAsync(staff)).State);
    }

    [Theory]
    [InlineData(WorkTaskStatus.InReview)]
    [InlineData(WorkTaskStatus.Done)]
    public async Task SubmitAndUpdate_AfterSubmitting_Return409(WorkTaskStatus status)
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff), status: status);

        Assert.Equal(HttpStatusCode.Conflict, await PostAsync(staff, id, "submit"));
        Assert.Equal(HttpStatusCode.Conflict, await UpdateTaskAsync(admin, id, GetUserId(staff), Today));
    }

    [Fact]
    public async Task ApproveAndReturn_AtTheSameTime_OnlyOneSucceeds()
    {
        var admin = await CreateAdminAsync();
        var otherAdmin = await CreateAdminAsync();
        var id = await AddTaskAsync(GetUserId(admin), status: WorkTaskStatus.InReview);

        var results = await Task.WhenAll(PostAsync(admin, id, "approve"), ReturnAsync(otherAdmin, id, "Sửa lại"));

        Assert.Single(results, HttpStatusCode.NoContent);
        Assert.Single(results, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Staff_OnlySeesAndSubmitsOwnTasks()
    {
        var staff = await CreateStaffAsync();
        var other = await CreateStaffAsync();
        var admin = await CreateAdminAsync();
        var ownId = await AddTaskAsync(GetUserId(staff));
        var otherId = await AddTaskAsync(GetUserId(other));

        // Có gửi mã của người khác thì vẫn chỉ ra việc của mình.
        Assert.Equal([ownId], (await GetTasksAsync(staff, $"assigneeId={GetUserId(other)}")).Select(t => t.Id));
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(staff, otherId, "submit"));
        // Quản trị viên thấy việc này nhưng cũng không gửi kiểm tra thay được.
        Assert.Equal([otherId], (await GetTasksAsync(admin, $"assigneeId={GetUserId(other)}")).Select(t => t.Id));
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(admin, otherId, "submit"));
    }

    [Fact]
    public async Task List_FiltersByStateAndSortsByDueDate()
    {
        var staff = await CreateStaffAsync();
        var userId = GetUserId(staff);
        var doneId = await AddTaskAsync(userId, -5, WorkTaskStatus.Done);
        var laterId = await AddTaskAsync(userId, 3);
        var todayId = await AddTaskAsync(userId, 0);
        // Đã gửi kiểm tra thì không tính là quá hạn nữa.
        var reviewId = await AddTaskAsync(userId, -1, WorkTaskStatus.InReview);
        var overdueId = await AddTaskAsync(userId, -2);

        var all = await GetTasksAsync(staff);
        Assert.Equal([overdueId, reviewId, todayId, laterId, doneId], all.Select(t => t.Id));
        Assert.Equal(
            [WorkTaskState.Overdue, WorkTaskState.InReview, WorkTaskState.Todo, WorkTaskState.Todo, WorkTaskState.Done],
            all.Select(t => t.State));
        Assert.Equal([overdueId], (await GetTasksAsync(staff, "state=Overdue")).Select(t => t.Id));
        Assert.Equal([todayId, laterId], (await GetTasksAsync(staff, "state=Todo")).Select(t => t.Id));
        Assert.Equal([reviewId], (await GetTasksAsync(staff, "state=InReview")).Select(t => t.Id));
        Assert.Equal([doneId], (await GetTasksAsync(staff, "state=Done")).Select(t => t.Id));
    }

    [Fact]
    public async Task Create_WhenDataIsInvalid_Returns400()
    {
        var admin = await CreateAdminAsync();
        var staffId = GetUserId(await CreateStaffAsync());
        var customerId = GetUserId(await _factory.CreateClientWithRolesAsync(AppRoles.Customer));
        var lockedId = GetUserId(await CreateStaffAsync());
        await admin.PostAsync($"/api/admin/accounts/{lockedId}/lock", null);

        Assert.Equal(HttpStatusCode.BadRequest, await CreateTaskAsync(admin, customerId));
        Assert.Equal(HttpStatusCode.BadRequest, await CreateTaskAsync(admin, lockedId));
        Assert.Equal(HttpStatusCode.BadRequest, await CreateTaskAsync(admin, staffId, Today.AddDays(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, await CreateTaskAsync(admin, staffId, title: "   "));

        var assignees = await admin.GetFromJsonAsync<List<AssigneeDto>>(TasksUrl + "/assignees");
        var ids = assignees!.Select(a => a.Id).ToList();
        Assert.Contains(staffId, ids);
        Assert.Contains(GetUserId(admin), ids);
        Assert.DoesNotContain(customerId, ids);
        Assert.DoesNotContain(lockedId, ids);
    }

    [Fact]
    public async Task Return_WithoutReason_Returns400()
    {
        var admin = await CreateAdminAsync();
        var id = await AddTaskAsync(GetUserId(admin), status: WorkTaskStatus.InReview);

        Assert.Equal(HttpStatusCode.BadRequest, await ReturnAsync(admin, id, "   "));
    }

    [Fact]
    public async Task Update_CanKeepOldDueDateAndMoveTaskToAnotherPerson()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var other = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff), -3);

        // Hạn cũ đã qua: giữ nguyên thì được, đổi sang một ngày khác trong quá khứ thì không.
        Assert.Equal(HttpStatusCode.NoContent, await UpdateTaskAsync(admin, id, GetUserId(other), Today.AddDays(-3)));
        Assert.Equal(HttpStatusCode.BadRequest, await UpdateTaskAsync(admin, id, GetUserId(other), Today.AddDays(-2)));
        Assert.Equal(HttpStatusCode.NotFound, await UpdateTaskAsync(admin, int.MaxValue, GetUserId(other), Today));

        Assert.Empty(await GetTasksAsync(staff));
        Assert.Equal("Tên mới", (await GetOnlyTaskAsync(other)).Title);
    }

    private Task<HttpClient> CreateAdminAsync() =>
        _factory.CreateClientWithRolesAsync(AppRoles.Staff, AppRoles.Admin);

    private Task<HttpClient> CreateStaffAsync() => _factory.CreateClientWithRolesAsync(AppRoles.Staff);

    // Mã người dùng nằm sẵn trong vé đăng nhập của client.
    private static int GetUserId(HttpClient client)
    {
        var token = client.DefaultRequestHeaders.Authorization!.Parameter;
        return int.Parse(new JwtSecurityTokenHandler().ReadJwtToken(token).Subject);
    }

    // Ghi thẳng vào database để tạo được việc đã quá hạn, điều mà API không cho.
    private async Task<int> AddTaskAsync(
        int assigneeId, int daysFromToday = 1, WorkTaskStatus status = WorkTaskStatus.Todo)
    {
        await using var db = _database.CreateContext();
        var task = new WorkTask
        {
            Title = "Việc test",
            AssigneeId = assigneeId,
            CreatedById = assigneeId,
            DueDate = Today.AddDays(daysFromToday),
            Status = status
        };
        db.WorkTasks.Add(task);
        await db.SaveChangesAsync();
        return task.Id;
    }

    private static async Task<List<WorkTaskDto>> GetTasksAsync(HttpClient client, string query = "")
    {
        var page = await client.GetFromJsonAsync<PagedResult<WorkTaskDto>>($"{TasksUrl}?{query}", JsonOptions);
        return page!.Items;
    }

    private static async Task<WorkTaskDto> GetOnlyTaskAsync(HttpClient client) =>
        Assert.Single(await GetTasksAsync(client));

    private static async Task<HttpStatusCode> CreateTaskAsync(
        HttpClient client, int assigneeId, DateOnly? dueDate = null, string title = "Kiểm kho")
    {
        var request = new SaveWorkTaskRequest { Title = title, AssigneeId = assigneeId, DueDate = dueDate ?? Today };
        return (await client.PostAsJsonAsync(TasksUrl, request)).StatusCode;
    }

    private static async Task<HttpStatusCode> UpdateTaskAsync(
        HttpClient client, int id, int assigneeId, DateOnly dueDate)
    {
        var request = new SaveWorkTaskRequest { Title = "Tên mới", AssigneeId = assigneeId, DueDate = dueDate };
        return (await client.PutAsJsonAsync($"{TasksUrl}/{id}", request)).StatusCode;
    }

    private static async Task<HttpStatusCode> PostAsync(HttpClient client, int id, string action) =>
        (await client.PostAsync($"{TasksUrl}/{id}/{action}", null)).StatusCode;

    private static async Task<HttpStatusCode> ReturnAsync(HttpClient client, int id, string reason) =>
        (await client.PostAsJsonAsync(
            $"{TasksUrl}/{id}/return", new ReturnWorkTaskRequest { Reason = reason })).StatusCode;
}
