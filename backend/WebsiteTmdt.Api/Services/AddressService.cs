using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Logic sổ địa chỉ của khách. Hàm nào cũng lọc theo customerId,
// nên địa chỉ của người khác coi như không tồn tại.
public class AddressService
{
    private readonly AppDbContext _db;

    public AddressService(AppDbContext db)
    {
        _db = db;
    }

    // Địa chỉ mặc định đứng đầu, sau đó là địa chỉ mới thêm.
    public async Task<List<AddressDto>> GetAllAsync(int customerId)
    {
        return await _db.CustomerAddresses
            .Where(a => a.CustomerId == customerId)
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.Id)
            .Select(a => new AddressDto
            {
                Id = a.Id,
                ReceiverName = a.ReceiverName,
                ReceiverPhone = a.ReceiverPhone,
                ReceiverAddress = a.ReceiverAddress,
                AddressDetail = a.AddressDetail,
                Latitude = a.Latitude,
                Longitude = a.Longitude,
                IsDefault = a.IsDefault
            })
            .ToListAsync();
    }

    public async Task CreateAsync(int customerId, SaveAddressRequest request)
    {
        _db.CustomerAddresses.Add(new CustomerAddress
        {
            CustomerId = customerId,
            ReceiverName = request.ReceiverName.Trim(),
            ReceiverPhone = request.ReceiverPhone,
            ReceiverAddress = request.ReceiverAddress.Trim(),
            AddressDetail = OrderService.CleanText(request.AddressDetail),
            Latitude = request.Latitude,
            Longitude = request.Longitude
        });
        await _db.SaveChangesAsync();
        await EnsureDefaultAsync(customerId);
    }

    // Update, Delete và SetDefault trả false khi không tìm thấy địa chỉ.
    public async Task<bool> UpdateAsync(int customerId, int id, SaveAddressRequest request)
    {
        var receiverName = request.ReceiverName.Trim();
        var receiverAddress = request.ReceiverAddress.Trim();
        var addressDetail = OrderService.CleanText(request.AddressDetail);

        var updatedRows = await _db.CustomerAddresses
            .Where(a => a.CustomerId == customerId && a.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.ReceiverName, receiverName)
                .SetProperty(a => a.ReceiverPhone, request.ReceiverPhone)
                .SetProperty(a => a.ReceiverAddress, receiverAddress)
                .SetProperty(a => a.AddressDetail, addressDetail)
                .SetProperty(a => a.Latitude, request.Latitude)
                .SetProperty(a => a.Longitude, request.Longitude));
        return updatedRows > 0;
    }

    public async Task<bool> DeleteAsync(int customerId, int id)
    {
        var deletedRows = await _db.CustomerAddresses
            .Where(a => a.CustomerId == customerId && a.Id == id)
            .ExecuteDeleteAsync();
        if (deletedRows == 0)
        {
            return false;
        }

        await EnsureDefaultAsync(customerId);
        return true;
    }

    // Một câu lệnh SQL vừa bật địa chỉ này vừa tắt các địa chỉ còn lại,
    // nên không có lúc nào khách có hai địa chỉ mặc định.
    public async Task<bool> SetDefaultAsync(int customerId, int id)
    {
        var updatedRows = await _db.CustomerAddresses
            .Where(a => a.CustomerId == customerId
                && _db.CustomerAddresses.Any(x => x.CustomerId == customerId && x.Id == id))
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.IsDefault, a => a.Id == id));
        return updatedRows > 0;
    }

    // Địa chỉ đầu tiên tự thành mặc định. Xóa địa chỉ mặc định thì địa chỉ mới nhất còn lại lên thay.
    private async Task EnsureDefaultAsync(int customerId)
    {
        var addresses = _db.CustomerAddresses.Where(a => a.CustomerId == customerId);
        if (await addresses.AnyAsync(a => a.IsDefault))
        {
            return;
        }

        var newestId = await addresses.MaxAsync(a => (int?)a.Id);
        if (newestId != null)
        {
            await SetDefaultAsync(customerId, newestId.Value);
        }
    }
}
