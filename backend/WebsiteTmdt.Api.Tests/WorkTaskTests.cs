using System.IdentityModel.Tokens.Jwt;
using System.IO.Compression;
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

    // Chỉ cần đúng phần đầu file, backend không đọc phần còn lại.
    private static readonly byte[] PdfBytes = "%PDF-1.7 nội dung test"u8.ToArray();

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
        var task = await GetOnlyTaskAsync(staff);
        Assert.Equal(WorkTaskState.Unseen, task.State);

        Assert.Equal(HttpStatusCode.NoContent, await SubmitAsync(staff, task.Id));
        Assert.Equal(WorkTaskState.InReview, (await GetOnlyTaskAsync(staff)).State);

        Assert.Equal(HttpStatusCode.NoContent, await ReturnAsync(admin, task.Id, "  Thiếu ảnh sản phẩm "));
        var returned = await GetOnlyTaskAsync(staff);
        Assert.Equal(WorkTaskState.Unseen, returned.State);
        Assert.Equal("Thiếu ảnh sản phẩm", returned.ReturnReason);

        Assert.Equal(HttpStatusCode.NoContent, await SubmitAsync(staff, task.Id));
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

    [Fact]
    public async Task SeenAndUnseen_ChangeTheCountOfTheAssigneeOnly()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var other = await CreateStaffAsync();
        await CreateTaskAsync(admin, GetUserId(staff));
        var id = (await GetOnlyTaskAsync(staff)).Id;
        Assert.Equal(1, await CountUnseenAsync(staff));
        Assert.Equal(0, await CountUnseenAsync(other));
        Assert.Equal(0, await CountUnseenAsync(admin));

        // Quản trị viên cũng không đánh dấu thay được.
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(other, id, "seen"));
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(admin, id, "seen"));
        Assert.Equal(1, await CountUnseenAsync(staff));

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(staff, id, "seen"));
        Assert.Equal(WorkTaskState.Todo, (await GetOnlyTaskAsync(staff)).State);
        Assert.Equal(0, await CountUnseenAsync(staff));

        Assert.Equal(HttpStatusCode.NoContent, await PostAsync(staff, id, "unseen"));
        Assert.Equal(WorkTaskState.Unseen, (await GetOnlyTaskAsync(staff)).State);
        Assert.Equal(1, await CountUnseenAsync(staff));
    }

    // Nếu đổi được thì người làm rút được việc đang chờ duyệt, hoặc mở lại việc đã duyệt.
    [Theory]
    [InlineData(WorkTaskStatus.InReview)]
    [InlineData(WorkTaskStatus.Done)]
    public async Task SeenAndUnseen_AfterSubmitting_Return409(WorkTaskStatus status)
    {
        var staff = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff), status: status);

        Assert.Equal(HttpStatusCode.Conflict, await PostAsync(staff, id, "seen"));
        Assert.Equal(HttpStatusCode.Conflict, await PostAsync(staff, id, "unseen"));
        Assert.Equal(0, await CountUnseenAsync(staff));
    }

    [Fact]
    public async Task Update_OnlyChangingTheAssigneeMakesTaskUnseen()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var other = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff));

        await UpdateTaskAsync(admin, id, GetUserId(staff), Today);
        Assert.Equal(0, await CountUnseenAsync(staff));

        await UpdateTaskAsync(admin, id, GetUserId(other), Today);
        Assert.Equal(1, await CountUnseenAsync(other));
    }

    [Fact]
    public async Task OverdueUnseenTask_IsInBothFilters()
    {
        var staff = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff), -1, WorkTaskStatus.Unseen);

        var task = Assert.Single(await GetOwnTasksAsync(staff, "state=Overdue"));
        Assert.Equal(WorkTaskState.Overdue, task.State);
        Assert.True(task.IsUnseen);
        Assert.Equal(id, Assert.Single(await GetOwnTasksAsync(staff, "state=Unseen")).Id);
        Assert.Empty(await GetOwnTasksAsync(staff, "state=Todo"));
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

        Assert.Equal(HttpStatusCode.Conflict, await SubmitAsync(staff, id));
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
    public async Task Staff_SeesAllTasksButSubmitsOnlyOwn()
    {
        var staff = await CreateStaffAsync();
        var other = await CreateStaffAsync();
        var admin = await CreateAdminAsync();
        var id = await AddTaskAsync(GetUserId(other), status: WorkTaskStatus.InReview);
        await ReturnAsync(admin, id, "Thiếu số liệu");
        var url = $"assigneeId={GetUserId(other)}";

        // Lý do trả lại là chuyện giữa người làm và quản trị viên.
        Assert.Null(Assert.Single(await GetTasksAsync(staff, url)).ReturnReason);
        Assert.Equal("Thiếu số liệu", Assert.Single(await GetTasksAsync(other, url)).ReturnReason);
        Assert.Equal("Thiếu số liệu", Assert.Single(await GetTasksAsync(admin, url)).ReturnReason);

        // Quản trị viên cũng không gửi kiểm tra thay được.
        Assert.Equal(HttpStatusCode.NotFound, await SubmitAsync(staff, id, PdfBytes));
        Assert.Equal(HttpStatusCode.NotFound, await SubmitAsync(admin, id));
        Assert.Equal(HttpStatusCode.NoContent, await SubmitAsync(other, id));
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

        var all = await GetOwnTasksAsync(staff);
        Assert.Equal([overdueId, reviewId, todayId, laterId, doneId], all.Select(t => t.Id));
        Assert.Equal(
            [WorkTaskState.Overdue, WorkTaskState.InReview, WorkTaskState.Todo, WorkTaskState.Todo, WorkTaskState.Done],
            all.Select(t => t.State));
        Assert.Equal([overdueId], (await GetOwnTasksAsync(staff, "state=Overdue")).Select(t => t.Id));
        Assert.Equal([todayId, laterId], (await GetOwnTasksAsync(staff, "state=Todo")).Select(t => t.Id));
        Assert.Equal([reviewId], (await GetOwnTasksAsync(staff, "state=InReview")).Select(t => t.Id));
        Assert.Equal([doneId], (await GetOwnTasksAsync(staff, "state=Done")).Select(t => t.Id));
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

        Assert.Empty(await GetOwnTasksAsync(staff));
        Assert.Equal("Tên mới", (await GetOnlyTaskAsync(other)).Title);
    }

    [Fact]
    public async Task Files_AnyStaffCanDownload_CustomerCannot()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var other = await CreateStaffAsync();
        var customer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        var word = CreateZip("word/document.xml");
        Assert.Equal(HttpStatusCode.NoContent, await CreateTaskAsync(admin, GetUserId(staff), file: PdfBytes));
        var id = (await GetOnlyTaskAsync(staff)).Id;
        Assert.Equal(HttpStatusCode.NotFound, (await DownloadAsync(other, id, "report")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, await SubmitAsync(staff, id, word));

        var task = await GetOnlyTaskAsync(staff);
        Assert.Equal("Hướng dẫn.pdf", task.AttachmentName);
        Assert.Equal("Báo cáo.docx", task.ReportName);
        var response = await DownloadAsync(other, id);
        Assert.Equal(PdfBytes, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("Hướng dẫn.pdf", response.Content.Headers.ContentDisposition.FileNameStar);
        Assert.Equal(word, await (await DownloadAsync(other, id, "report")).Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await DownloadAsync(customer, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await DownloadAsync(customer, id, "report")).StatusCode);

        // Biết tên file trên ổ đĩa cũng không mở được qua địa chỉ công khai như ảnh.
        await using var db = _database.CreateContext();
        var storedName = await db.WorkTasks
            .Where(t => t.Id == id).Select(t => t.AttachmentStoredName).SingleAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/uploads/tasks/{storedName}")).StatusCode);
    }

    [Fact]
    public async Task Report_IsKeptOrReplacedWhenSubmittingAgain()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var id = await AddTaskAsync(GetUserId(staff));
        var storedFiles = CountStoredFiles();
        var first = CreateZip("word/first.xml");
        var second = CreateZip("word/second.xml");

        Assert.Equal(HttpStatusCode.BadRequest, await SubmitAsync(staff, id, PdfBytes));
        Assert.Equal(WorkTaskState.Todo, (await GetOnlyTaskAsync(staff)).State);
        Assert.Equal(HttpStatusCode.NoContent, await SubmitAsync(staff, id, first));

        // Đã gửi rồi thì không thay lén báo cáo được.
        Assert.Equal(HttpStatusCode.Conflict, await SubmitAsync(staff, id, second));
        Assert.Equal(first, await (await DownloadAsync(admin, id, "report")).Content.ReadAsByteArrayAsync());

        // Gửi lại không kèm file thì giữ báo cáo cũ, kèm file mới thì thay.
        await ReturnAsync(admin, id, "Sửa lại");
        await SubmitAsync(staff, id);
        Assert.Equal(first, await (await DownloadAsync(admin, id, "report")).Content.ReadAsByteArrayAsync());
        await ReturnAsync(admin, id, "Sửa lại lần nữa");
        await SubmitAsync(staff, id, second);
        Assert.Equal(second, await (await DownloadAsync(admin, id, "report")).Content.ReadAsByteArrayAsync());
        Assert.Equal(storedFiles + 1, CountStoredFiles());
    }

    [Fact]
    public async Task Attachment_AcceptsWordAndExcel_RejectsOtherContent()
    {
        var admin = await CreateAdminAsync();
        var adminId = GetUserId(admin);
        var word = CreateZip("word/document.xml");
        Task<HttpStatusCode> Send(byte[] file, string name) =>
            CreateTaskAsync(admin, adminId, file: file, fileName: name);

        Assert.Equal(HttpStatusCode.NoContent, await Send(word, "Mẫu.docx"));
        Assert.Equal(HttpStatusCode.NoContent, await Send(CreateZip("xl/workbook.xml"), "Kho.XLSX"));
        var storedFiles = CountStoredFiles();

        Assert.Equal(HttpStatusCode.BadRequest, await Send("<script></script>"u8.ToArray(), "Giả.pdf"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(CreateZip("virus.exe"), "Giả.docx"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(word, "Sai đuôi.pdf"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(PdfBytes, "trang.html"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send([], "Rỗng.pdf"));
        var tooLarge = new byte[TaskFileStorage.MaxMegabytes * 1024 * 1024 + 1];
        PdfBytes.CopyTo(tooLarge, 0);
        Assert.Equal(HttpStatusCode.BadRequest, await Send(tooLarge, "Quá lớn.pdf"));

        Assert.Equal(2, (await GetTasksAsync(admin, $"assigneeId={adminId}")).Count);
        Assert.Equal(storedFiles, CountStoredFiles());
    }

    [Fact]
    public async Task Update_KeepsReplacesOrRemovesAttachment()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync();
        var staffId = GetUserId(staff);
        await CreateTaskAsync(admin, staffId, file: PdfBytes);
        var id = (await GetOnlyTaskAsync(staff)).Id;
        var storedFiles = CountStoredFiles();

        await UpdateTaskAsync(admin, id, staffId, Today);
        Assert.Equal("Hướng dẫn.pdf", (await GetOnlyTaskAsync(staff)).AttachmentName);

        // Thay file: file cũ bị xóa nên tổng số file không đổi.
        var word = CreateZip("word/document.xml");
        await UpdateTaskAsync(admin, id, staffId, Today, word, "Bản mới.docx");
        Assert.Equal("Bản mới.docx", (await GetOnlyTaskAsync(staff)).AttachmentName);
        Assert.Equal(word, await (await DownloadAsync(staff, id)).Content.ReadAsByteArrayAsync());
        Assert.Equal(storedFiles, CountStoredFiles());

        await UpdateTaskAsync(admin, id, staffId, Today, removeAttachment: true);
        Assert.Null((await GetOnlyTaskAsync(staff)).AttachmentName);
        Assert.Equal(HttpStatusCode.NotFound, (await DownloadAsync(staff, id)).StatusCode);
        Assert.Equal(storedFiles - 1, CountStoredFiles());

        // Đã gửi kiểm tra thì không sửa được, và file gửi kèm lần đó không bị bỏ lại trên ổ đĩa.
        await SubmitAsync(staff, id);
        Assert.Equal(HttpStatusCode.Conflict, await UpdateTaskAsync(admin, id, staffId, Today, PdfBytes));
        Assert.Equal(storedFiles - 1, CountStoredFiles());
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

    private static Task<int> CountUnseenAsync(HttpClient client) =>
        client.GetFromJsonAsync<int>($"{TasksUrl}/unseen-count");

    // Việc duy nhất được giao cho người đang đăng nhập.
    private static async Task<WorkTaskDto> GetOnlyTaskAsync(HttpClient client) =>
        Assert.Single(await GetOwnTasksAsync(client));

    private static Task<List<WorkTaskDto>> GetOwnTasksAsync(HttpClient client, string query = "") =>
        GetTasksAsync(client, $"assigneeId={GetUserId(client)}&{query}");

    private static async Task<HttpStatusCode> CreateTaskAsync(
        HttpClient client, int assigneeId, DateOnly? dueDate = null, string title = "Kiểm kho",
        byte[]? file = null, string fileName = "Hướng dẫn.pdf")
    {
        using var form = CreateForm(title, assigneeId, dueDate ?? Today, file, fileName);
        return (await client.PostAsync(TasksUrl, form)).StatusCode;
    }

    private static async Task<HttpStatusCode> UpdateTaskAsync(
        HttpClient client, int id, int assigneeId, DateOnly dueDate,
        byte[]? file = null, string fileName = "Hướng dẫn.pdf", bool removeAttachment = false)
    {
        using var form = CreateForm("Tên mới", assigneeId, dueDate, file, fileName);
        form.Add(new StringContent(removeAttachment ? "true" : "false"), "removeAttachment");
        return (await client.PutAsync($"{TasksUrl}/{id}", form)).StatusCode;
    }

    private static MultipartFormDataContent CreateForm(
        string title, int assigneeId, DateOnly dueDate, byte[]? file, string fileName)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "title" },
            { new StringContent(assigneeId.ToString()), "assigneeId" },
            { new StringContent(dueDate.ToString("yyyy-MM-dd")), "dueDate" }
        };
        if (file != null)
        {
            form.Add(new ByteArrayContent(file), "attachment", fileName);
        }

        return form;
    }

    // File Word và Excel là file zip có thư mục riêng bên trong. Ở đây chỉ tạo đúng phần đó.
    private static byte[] CreateZip(string entryName)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            zip.CreateEntry(entryName);
        }

        return stream.ToArray();
    }

    private static Task<HttpResponseMessage> DownloadAsync(HttpClient client, int id, string kind = "attachment") =>
        client.GetAsync($"{TasksUrl}/{id}/{kind}");

    // File báo cáo luôn gửi với tên .docx, nên nội dung PDF sẽ bị từ chối.
    private static async Task<HttpStatusCode> SubmitAsync(HttpClient client, int id, byte[]? report = null)
    {
        // HttpClient gửi form rỗng sai chuẩn, nên thêm một ô mà API bỏ qua.
        using var form = new MultipartFormDataContent { { new StringContent(""), "unused" } };
        if (report != null)
        {
            form.Add(new ByteArrayContent(report), "report", "Báo cáo.docx");
        }

        return (await client.PostAsync($"{TasksUrl}/{id}/submit", form)).StatusCode;
    }

    private int CountStoredFiles() => Directory.GetFiles(Path.Combine(_factory.UploadFolder, "tasks")).Length;

    private static async Task<HttpStatusCode> PostAsync(HttpClient client, int id, string action) =>
        (await client.PostAsync($"{TasksUrl}/{id}/{action}", null)).StatusCode;

    private static async Task<HttpStatusCode> ReturnAsync(HttpClient client, int id, string reason) =>
        (await client.PostAsJsonAsync(
            $"{TasksUrl}/{id}/return", new ReturnWorkTaskRequest { Reason = reason })).StatusCode;
}
