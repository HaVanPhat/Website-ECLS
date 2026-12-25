using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test sổ địa chỉ: luôn có đúng một địa chỉ mặc định, và không đụng được vào sổ của người khác.
[Collection(nameof(DatabaseCollection))]
public class AddressServiceTests
{
    private readonly TestDatabase _database;

    public AddressServiceTests(TestDatabase database)
    {
        _database = database;
    }

    [Fact]
    public async Task Create_OnlyFirstAddressBecomesDefault()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        await AddAsync(customerId, "Cơ quan");

        var addresses = await GetAllAsync(customerId);
        Assert.Equal(["Nhà", "Cơ quan"], addresses.Select(a => a.ReceiverName));
        Assert.Equal([true, false], addresses.Select(a => a.IsDefault));
    }

    [Fact]
    public async Task SetDefault_ReplacesOldDefault()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        await AddAsync(customerId, "Cơ quan");
        var officeId = (await GetAllAsync(customerId)).Single(a => a.ReceiverName == "Cơ quan").Id;

        Assert.True(await RunAsync(s => s.SetDefaultAsync(customerId, officeId)));

        Assert.Equal(officeId, (await GetAllAsync(customerId)).Single(a => a.IsDefault).Id);
    }

    [Fact]
    public async Task Update_ChangesContentAndKeepsDefault()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        var id = (await GetAllAsync(customerId)).Single().Id;

        Assert.True(await RunAsync(s => s.UpdateAsync(customerId, id, NewRequest("  Nhà mới  "))));

        var address = (await GetAllAsync(customerId)).Single();
        Assert.Equal("Nhà mới", address.ReceiverName);
        Assert.True(address.IsDefault);
    }

    [Fact]
    public async Task Update_CanAddAndRemoveAddressDetail()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        var id = (await GetAllAsync(customerId)).Single().Id;

        var request = NewRequest("Nhà");
        request.AddressDetail = "  Tầng 2, phòng 201 ";
        await RunAsync(s => s.UpdateAsync(customerId, id, request));
        Assert.Equal("Tầng 2, phòng 201", (await GetAllAsync(customerId)).Single().AddressDetail);

        // Xóa trắng ô ghi chú thì lưu là null.
        request.AddressDetail = "  ";
        await RunAsync(s => s.UpdateAsync(customerId, id, request));
        Assert.Null((await GetAllAsync(customerId)).Single().AddressDetail);
    }

    [Fact]
    public async Task Update_CanAddAndRemovePin()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        var id = (await GetAllAsync(customerId)).Single().Id;

        var request = NewRequest("Nhà");
        request.Latitude = 21.594212m;
        request.Longitude = 105.848234m;
        await RunAsync(s => s.UpdateAsync(customerId, id, request));
        var pinned = (await GetAllAsync(customerId)).Single();
        Assert.Equal(21.594212m, pinned.Latitude);
        Assert.Equal(105.848234m, pinned.Longitude);

        await RunAsync(s => s.UpdateAsync(customerId, id, NewRequest("Nhà")));
        Assert.Null((await GetAllAsync(customerId)).Single().Latitude);
    }

    [Theory]
    [InlineData(21.5, 105.8, true)]
    [InlineData(null, null, true)]
    [InlineData(21.5, null, false)]
    [InlineData(null, 105.8, false)]
    [InlineData(91.0, 105.8, false)]
    [InlineData(21.5, 181.0, false)]
    public void Request_ChecksPin(double? latitude, double? longitude, bool expected)
    {
        var request = NewRequest("Nhà");
        request.Latitude = (decimal?)latitude;
        request.Longitude = (decimal?)longitude;

        Assert.Equal(expected, Validator.TryValidateObject(request, new ValidationContext(request), null, true));
    }

    [Fact]
    public async Task Delete_DefaultAddress_NewestRemainingBecomesDefault()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        await AddAsync(customerId, "Cơ quan");
        await AddAsync(customerId, "Nhà bà ngoại");
        var defaultId = (await GetAllAsync(customerId)).Single(a => a.IsDefault).Id;

        Assert.True(await RunAsync(s => s.DeleteAsync(customerId, defaultId)));

        var addresses = await GetAllAsync(customerId);
        Assert.Equal(2, addresses.Count);
        Assert.Equal("Nhà bà ngoại", addresses.Single(a => a.IsDefault).ReceiverName);
    }

    [Fact]
    public async Task Delete_LastAddress_LeavesEmptyList()
    {
        var customerId = await _database.AddUserAsync();
        await AddAsync(customerId, "Nhà");
        var id = (await GetAllAsync(customerId)).Single().Id;

        Assert.True(await RunAsync(s => s.DeleteAsync(customerId, id)));

        Assert.Empty(await GetAllAsync(customerId));
    }

    [Fact]
    public async Task OtherCustomersAddress_CannotBeSeenOrChanged()
    {
        var ownerId = await _database.AddUserAsync();
        var otherId = await _database.AddUserAsync();
        await AddAsync(ownerId, "Nhà");
        await AddAsync(otherId, "Nhà người khác");
        var id = (await GetAllAsync(ownerId)).Single().Id;

        Assert.False(await RunAsync(s => s.UpdateAsync(otherId, id, NewRequest("Bị sửa"))));
        Assert.False(await RunAsync(s => s.DeleteAsync(otherId, id)));
        Assert.False(await RunAsync(s => s.SetDefaultAsync(otherId, id)));

        Assert.Equal("Nhà", (await GetAllAsync(ownerId)).Single().ReceiverName);
        var otherAddress = (await GetAllAsync(otherId)).Single();
        Assert.Equal("Nhà người khác", otherAddress.ReceiverName);
        // Gọi hỏng thì địa chỉ mặc định của người gọi cũng không được mất.
        Assert.True(otherAddress.IsDefault);
    }

    // Lớp chặn cuối ở database, phòng khi code có lỗi.
    [Fact]
    public async Task Database_RejectsTwoDefaultAddresses()
    {
        var customerId = await _database.AddUserAsync();
        await using var db = _database.CreateContext();
        for (var i = 0; i < 2; i++)
        {
            db.CustomerAddresses.Add(new CustomerAddress
            {
                CustomerId = customerId,
                ReceiverName = "Nhà",
                ReceiverPhone = "0912345678",
                ReceiverAddress = "Số 1, đường Test",
                IsDefault = true
            });
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static SaveAddressRequest NewRequest(string receiverName) => new()
    {
        ReceiverName = receiverName,
        ReceiverPhone = "0912345678",
        ReceiverAddress = "Số 1, đường Test"
    };

    private async Task AddAsync(int customerId, string receiverName)
    {
        await using var db = _database.CreateContext();
        await new AddressService(db).CreateAsync(customerId, NewRequest(receiverName));
    }

    private async Task<List<AddressDto>> GetAllAsync(int customerId)
    {
        await using var db = _database.CreateContext();
        return await new AddressService(db).GetAllAsync(customerId);
    }

    private async Task<bool> RunAsync(Func<AddressService, Task<bool>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new AddressService(db));
    }
}
