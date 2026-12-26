# Thiết kế database

> Trạng thái: bản 12, cập nhật 26/12/2026: cột `Status` của `WorkTasks` nhận thêm giá trị `Unseen`, không đổi cấu trúc bảng; `WorkTasks` có thêm `ReturnReason`, 4 cột cho file giao việc và file báo cáo, và các trạng thái mới để quản trị viên duyệt. Dựa trên `docs/use-case.md` bản 23. Đã tạo database trên máy: EF Core tạo bảng từ code bằng migration.

## 1. Đọc trước khi xem bảng

| Khái niệm | Nghĩa |
|---|---|
| Khóa chính (PK) | Cột phân biệt từng dòng, không trùng nhau. Ở đây thường là `Id` tự tăng |
| Khóa ngoại (FK) | Cột trỏ tới dòng ở bảng khác, ví dụ `Products.CategoryId` trỏ tới `Categories.Id` |
| Quan hệ 1-n | Một dòng bên này ứng với nhiều dòng bên kia, ví dụ một danh mục có nhiều sản phẩm |
| Quan hệ n-n | Cả hai bên đều "nhiều", cần một bảng ở giữa. Ví dụ một người ở nhiều nhóm chat và một nhóm có nhiều người |
| Unique | Giá trị không được trùng |
| Null | Được phép để trống |

Quy ước chung:

- Tên bảng và cột dùng tiếng Anh.
- Tiền dùng `decimal(18,0)`, đơn vị VND, không có số lẻ.
- Thời điểm dùng `datetime2`, lưu theo giờ UTC. Giao diện đổi sang giờ Việt Nam khi hiển thị.
- Chữ dùng `nvarchar` để lưu được tiếng Việt có dấu.
- Trạng thái lưu bằng chữ tiếng Anh, ví dụ `Pending`, để mở SSMS đọc được ngay. Trong C# nó là `enum`.

## 2. Tài khoản

### AspNetUsers

ASP.NET Core Identity tạo sẵn bảng này. Dưới đây chỉ ghi các cột mình dùng tới.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK. Mặc định của Identity là chuỗi, mình đổi sang số cho ngắn và dễ đọc |
| Email, UserName | nvarchar(256) | Có | Dùng email làm tên đăng nhập. Backend bắt buộc nhập và không cho trùng |
| PasswordHash | nvarchar(max) | Có | Mật khẩu đã băm, Identity tự xử lý. Để trống khi tài khoản được tạo bằng Google |
| LockoutEnd | datetimeoffset | Có | Khóa tài khoản tới thời điểm này. Dùng khi quản trị viên khóa khách hoặc nhân viên (khóa vô thời hạn, giá trị là 31/12/9999), và khi khóa tạm 5 phút vì nhập sai mật khẩu 5 lần |
| SecurityStamp | nvarchar(max) | Có | Mã Identity tự tạo và tự đổi khi mật khẩu đổi. Dùng để làm vé đăng nhập cũ hết hiệu lực |
| FullName | nvarchar(100) | Không | **Cột tự thêm** |
| AvatarUrl | nvarchar(500) | Có | **Cột tự thêm**. Đường dẫn ảnh đại diện, file ảnh nằm trong thư mục `uploads/avatars` của backend. Để trống là chưa có ảnh |
| Bio | nvarchar(300) | Có | **Cột tự thêm**. Vài dòng tự giới thiệu |
| ShowPurchases | bit | Không | **Cột tự thêm**. Cho khách khác xem sản phẩm đã mua. Mặc định tắt |
| CreatedAt | datetime2 | Không | **Cột tự thêm** |

Khi đăng nhập đúng, người dùng nhận một vé đăng nhập (JWT) có hạn 8 giờ. Vé này không lưu trong database. Trong vé có ghi `SecurityStamp`, mỗi lần gọi API backend so với database, khác nhau thì phải đăng nhập lại. Nhờ vậy đổi mật khẩu xong thì các máy khác bị thoát.

### AspNetRoles và AspNetUserRoles

Hai bảng này cũng do Identity tạo sẵn, dùng để biết ai là khách hàng, nhân viên hay quản trị viên.

| Bảng | Cột chính | Lưu gì |
|---|---|---|
| AspNetRoles | Id, Name | Ba vai trò: `Customer`, `Staff`, `Admin` |
| AspNetUserRoles | UserId, RoleId | Ai có vai trò nào |

Ví dụ:

| Người dùng | Vai trò trong `AspNetUserRoles` |
|---|---|
| Khách hàng | `Customer` |
| Nhân viên | `Staff` |
| Quản trị viên | `Staff` và `Admin` |

Quản trị viên được gán cả `Staff` và `Admin`, nên tự động làm được mọi việc của nhân viên.

**Vì sao không có bảng nhân viên và quản trị riêng?** Ai cũng dùng chung một kiểu tài khoản, chỉ khác vai trò. Nếu tách bảng thì phải làm đăng nhập nhiều lần, và khi nhân viên lên quản trị viên phải chuyển dữ liệu sang bảng khác. Dùng chung thì chỉ cần thêm một vai trò.

Tài khoản chỉ bị khóa, không bị xóa, để đơn hàng, công việc và tin nhắn cũ vẫn còn người liên quan.

### AspNetUserLogins

Bảng này cũng do Identity tạo sẵn, cho biết tài khoản nào đã liên kết với Google.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| LoginProvider | nvarchar(450) | Không | PK. Luôn là `Google` |
| ProviderKey | nvarchar(450) | Không | PK. Mã tài khoản Google. Không dùng email vì email có thể đổi |
| ProviderDisplayName | nvarchar(max) | Có | Tên để hiển thị |
| UserId | int | Không | FK tới `AspNetUsers` |

## 3. Bán hàng

### Categories

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| Name | nvarchar(100) | Không | Unique |

### Products

Thông tin chung của sản phẩm. Giá và tồn kho nằm ở bảng `ProductVariants` ngay bên dưới.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| CategoryId | int | Không | FK tới `Categories` |
| Name | nvarchar(200) | Không | |
| Description | nvarchar(max) | Có | |
| ProducerName | nvarchar(200) | Không | Tên cơ sở sản xuất |
| Unit | nvarchar(20) | Không | Đơn vị tính: gói, hộp, chai. Dùng để hiện giá kiểu "100.000 đ / gói" |
| ImageUrl | nvarchar(500) | Có | Đường dẫn ảnh. File ảnh không nằm trong database |
| IsHidden | bit | Không | `1` là ẩn cả sản phẩm |
| CreatedAt | datetime2 | Không | |

- **Một ảnh cho mỗi sản phẩm** là lựa chọn hiện tại. Sau này cần nhiều ảnh thì thêm bảng `ProductImages`.
- **Ẩn thay vì xóa**, vì sản phẩm có thể đã nằm trong đơn hàng cũ.
- **Không xóa được danh mục còn sản phẩm.** Khóa ngoại sẽ chặn lại.

### ProductVariants

Phân loại hàng, giống chỗ chọn size S, M, L trên Shopee. Tên thường gặp trong lập trình là "variant", nghĩa là biến thể.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| ProductId | int | Không | FK tới `Products` |
| Name | nvarchar(100) | Không | Tên phân loại, ví dụ "100g". Không trùng trong cùng một sản phẩm |
| Price | decimal(18,0) | Không | Giá hiện tại, không âm |
| StockQuantity | int | Không | Số lượng còn lại, không âm |
| IsHidden | bit | Không | `1` là ẩn riêng phân loại này |
| RowVersion | rowversion | Không | Xem giải thích bên dưới |

Ví dụ minh họa, không phải dữ liệu thật:

| ProductId | Name | Price | StockQuantity |
|---|---|---|---|
| 1 (Chè xanh) | 100g | 50.000 | 30 |
| 1 (Chè xanh) | 500g | 220.000 | 12 |
| 2 (Mật ong) | Mặc định | 150.000 | 8 |

**Vì sao là một bảng mà không phải một cột trong `Products`?** Mỗi phân loại có giá và tồn kho riêng. Một cột ghi "100g, 500g" không cho biết gói nào giá bao nhiêu, còn mấy gói.

**Sản phẩm không có phân loại** vẫn có đúng một dòng tên "Mặc định", và giao diện không hiện phần chọn. Nhờ vậy giá và tồn kho luôn nằm ở một chỗ, code đặt hàng chỉ có một cách xử lý.

Mỗi sản phẩm chỉ có một kiểu phân loại. Chưa hỗ trợ kết hợp hai kiểu, ví dụ vừa chọn khối lượng vừa chọn loại hộp.

**`RowVersion` để làm gì?** SQL Server tự đổi giá trị này mỗi khi dòng bị sửa. Ví dụ nhân viên mở form khi còn 10 gói, trong lúc đó khách mua 2, rồi nhân viên bấm lưu. Nếu không kiểm tra, số 10 cũ sẽ ghi đè lên số 8 đúng. Nhờ `RowVersion`, hệ thống biết dữ liệu vừa đổi và báo tải lại.

### CustomerAddresses

Sổ địa chỉ của khách. Mỗi dòng là một địa chỉ, một khách có thể có nhiều dòng.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| CustomerId | int | Không | FK tới `AspNetUsers`, địa chỉ này của khách nào |
| ReceiverName | nvarchar(100) | Không | Tên người nhận |
| ReceiverPhone | nvarchar(20) | Không | Dùng chữ để không mất số 0 ở đầu |
| ReceiverAddress | nvarchar(500) | Không | |
| AddressDetail | nvarchar(200) | Có | Ghi chú địa chỉ: số nhà, tầng, phòng. Để riêng vì bản đồ không có phần này |
| Latitude, Longitude | decimal(9,6) | Có | Vĩ độ và kinh độ của ghim trên bản đồ. Để trống khi khách chỉ gõ địa chỉ |
| IsDefault | bit | Không | `1` là địa chỉ mặc định, được chọn sẵn khi đặt hàng |

- **Mỗi khách có tối đa một địa chỉ mặc định.** Database chặn bằng unique index chỉ xét các dòng có `IsDefault = 1`.
- **Đơn hàng không trỏ tới bảng này** mà chép lại tên, số điện thoại, địa chỉ, ghi chú địa chỉ và tọa độ. Nhờ vậy khách sửa hay xóa trong sổ thì đơn cũ vẫn giữ địa chỉ lúc đặt.

### Orders

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK, cũng là mã đơn hiện cho khách |
| CustomerId | int | Không | FK tới `AspNetUsers` |
| ReceiverName | nvarchar(100) | Không | Người nhận, có thể khác người đặt |
| ReceiverPhone | nvarchar(20) | Không | Dùng chữ để không mất số 0 ở đầu |
| ReceiverAddress | nvarchar(500) | Không | |
| AddressDetail | nvarchar(200) | Có | Ghi chú địa chỉ: số nhà, tầng, phòng. Để riêng vì bản đồ không có phần này |
| Latitude, Longitude | decimal(9,6) | Có | Vĩ độ và kinh độ của ghim trên bản đồ. Để trống khi khách chỉ gõ địa chỉ |
| Note | nvarchar(500) | Có | |
| Subtotal | decimal(18,0) | Không | Tiền hàng. Báo cáo doanh thu cộng cột này |
| ShippingFee | decimal(18,0) | Không | Phí giao hàng. Chưa làm phần này nên tạm thời luôn là 0 |
| TotalAmount | decimal(18,0) | Không | `Subtotal + ShippingFee`, backend tự tính |
| Status | nvarchar(20) | Không | Xem bảng trạng thái |
| CancelReason | nvarchar(500) | Có | Lý do hủy. Nhân viên bắt buộc nhập, khách có thể bỏ trống |
| CreatedAt | datetime2 | Không | Lúc đặt hàng |
| CompletedAt | datetime2 | Có | Lúc chuyển sang "Hoàn thành", dùng cho báo cáo doanh thu |
| RowVersion | rowversion | Không | Phát hiện hai người cùng đổi trạng thái một đơn |

| Giá trị `Status` | Hiển thị |
|---|---|
| `Pending` | Chờ xác nhận |
| `Confirmed` | Đã xác nhận |
| `Shipping` | Đang giao |
| `Completed` | Hoàn thành |
| `Cancelled` | Đã hủy |

Việc ai được chuyển trạng thái nào do code backend kiểm tra. Nếu sau này đổi quy định hủy đơn của nhân viên thì không phải sửa bảng.

Chỉ có COD nên chưa cần cột phương thức thanh toán.

### OrderItems

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| OrderId | int | Không | FK tới `Orders` |
| ProductVariantId | int | Không | FK tới `ProductVariants`, cho biết khách mua phân loại nào |
| UnitPrice | decimal(18,0) | Không | Giá **lúc mua**, không âm |
| Quantity | int | Không | Lớn hơn 0 |

Cặp `OrderId` và `ProductVariantId` là unique: một phân loại chỉ có một dòng trong mỗi đơn. Mua cả gói 100g và 500g thì có hai dòng.

**Vì sao lưu giá khi đã có `ProductVariantId`?** Giá có thể đổi. Khách mua chè giá 100.000 đ, tháng sau giá lên 120.000 đ thì đơn cũ vẫn phải hiện 100.000 đ.

**Tên sản phẩm và phân loại** không lưu ở đây mà lấy từ `ProductVariants` và `Products`. Vì vậy nếu đổi tên, đơn cũ sẽ hiện tên mới. Khi bán một mặt hàng hoặc khối lượng khác, hãy thêm mới thay vì đổi tên cái cũ.

### OrderStatusHistories

Ghi lại mỗi lần đơn đổi trạng thái: ai đổi, lúc nào.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| OrderId | int | Không | FK tới `Orders` |
| FromStatus | nvarchar(20) | Có | Trạng thái cũ. Để trống ở dòng đầu tiên, lúc khách đặt hàng |
| ToStatus | nvarchar(20) | Không | Trạng thái mới |
| ChangedById | int | Không | FK tới `AspNetUsers`, người đổi |
| ChangedAt | datetime2 | Không | |

**Vì sao lưu trong database mà không ghi ra file log?** Đây là dữ liệu nghiệp vụ: nhân viên cần xem ngay trong trang chi tiết đơn. Lưu ở database thì tìm theo đơn được, và được ghi trong cùng transaction với việc đổi trạng thái nên không bị lệch. File log dành cho lỗi kỹ thuật để người lập trình đọc, và có thể bị xóa định kỳ.

Bảng này chỉ thêm dòng mới, không sửa và không xóa.

## 4. Chat nội bộ

Cả ba loại chat dùng chung ba bảng, khác nhau ở cột `Type`. Nhờ vậy phần gửi và đọc tin nhắn chỉ phải viết một lần.

### Conversations

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| Type | nvarchar(20) | Không | `Direct` (chat riêng), `Group` (nhóm), `Announcement` (Thông báo) |
| Name | nvarchar(100) | Có | Tên nhóm hoặc "Thông báo". Chat riêng để trống và hiện tên người kia |
| CreatedById | int | Có | FK tới `AspNetUsers`. Với nhóm, đây là người được đổi tên và xóa nhóm. Kênh Thông báo để trống |
| DirectKey | nvarchar(30) | Có | Chỉ chat riêng mới có. Unique khi có giá trị |
| CreatedAt | datetime2 | Không | |

**`DirectKey` để làm gì?** Để mỗi cặp chỉ có một cuộc trò chuyện. Ghép Id của hai người, số nhỏ đứng trước: người 8 và người 3 luôn thành `3_8`, dù ai mở chat trước. Database không cho trùng, nên hai người bấm cùng lúc cũng không tạo ra hai cuộc trò chuyện.

**Kênh Thông báo** là một dòng duy nhất, tạo sẵn khi cài đặt. Database chỉ cho phép một dòng có loại này. "Luôn được ghim" là cách giao diện sắp xếp, không cần cột riêng.

### ConversationMembers

Bảng ở giữa của quan hệ n-n giữa người dùng và cuộc trò chuyện.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| ConversationId | int | Không | PK, FK tới `Conversations` |
| UserId | int | Không | PK, FK tới `AspNetUsers` |
| JoinedAt | datetime2 | Không | |
| LastReadMessageId | int | Có | Id tin nhắn mới nhất người này đã đọc. Để trống là chưa đọc tin nào |

Khóa chính gồm hai cột ghép lại, nên một người không thể vào cùng một nhóm hai lần. Người tạo nhóm cũng có một dòng ở đây.

**Số tin chưa đọc** không lưu sẵn mà được đếm: các tin trong cuộc trò chuyện có `Id` lớn hơn `LastReadMessageId` và không phải do mình gửi. Khi mở cuộc trò chuyện, hệ thống cập nhật cột này thành tin mới nhất.

`LastReadMessageId` chỉ là một con số để so sánh, không đặt làm khóa ngoại cho đơn giản.

**Kênh Thông báo:** khi tạo tài khoản nhân viên hoặc quản trị viên, hệ thống tự thêm một dòng cho người đó ở kênh này, để đếm được thông báo chưa đọc của từng người.

**Người mới vào** nhóm hoặc kênh Thông báo vẫn xem được tin cũ, nhưng `LastReadMessageId` được đặt sẵn là tin mới nhất để tin cũ không bị tính là chưa đọc.

**Rời nhóm hoặc bị xóa khỏi nhóm** là xóa dòng của người đó. Tin nhắn họ đã gửi vẫn còn. Người tạo không rời nhóm được, chỉ xóa cả nhóm, để nhóm luôn có người quản lý.

### Messages

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| ConversationId | int | Không | FK tới `Conversations` |
| SenderId | int | Không | FK tới `AspNetUsers` |
| Content | nvarchar(2000) | Không | Chỉ có văn bản |
| SentAt | datetime2 | Không | |

Có index trên `ConversationId` và `Id` để tải tin nhắn của một cuộc trò chuyện nhanh hơn. Index giống mục lục của cuốn sách.

Xóa nhóm thì thành viên và tin nhắn của nhóm bị xóa theo.

## 5. Quản lý công việc

### WorkTasks

Tên là `WorkTask` thay vì `Task`, vì C# đã có sẵn lớp `Task` dùng cho `async`.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| Title | nvarchar(200) | Không | Tên việc |
| Description | nvarchar(2000) | Có | Ghi chú ngắn. Web chỉ cho nhập tối đa 500 ký tự, nội dung dài thì để trong file |
| AttachmentName | nvarchar(255) | Có | Tên gốc của file giao việc, dùng để hiển thị và đặt tên lúc tải về |
| AttachmentStoredName | nvarchar(50) | Có | Tên của file đó trên ổ đĩa, do hệ thống tự đặt |
| ReportName | nvarchar(255) | Có | Tên gốc của file báo cáo |
| ReportStoredName | nvarchar(50) | Có | Tên của file báo cáo trên ổ đĩa |
| AssigneeId | int | Không | FK tới `AspNetUsers`, người làm |
| CreatedById | int | Không | FK tới `AspNetUsers`, quản trị viên giao việc |
| DueDate | date | Không | Hạn, chỉ tính theo ngày |
| Status | nvarchar(20) | Không | `Unseen` (Chưa xem), `Todo` (Chưa hoàn thành), `InReview` (Đang kiểm tra), `Done` (Đã hoàn thành) |
| ReturnReason | nvarchar(500) | Có | Lý do của lần trả lại gần nhất. Để trống là chưa bị trả lại |
| CreatedAt | datetime2 | Không | |

- **Hai khóa ngoại cùng trỏ tới một bảng**, vì người giao và người làm là hai vai khác nhau trong cùng một việc.
- **Mỗi việc có một người làm, một người có thể có nhiều việc.** Đây là quan hệ 1-n. Việc cần nhiều người thì tách thành nhiều việc, như vậy luôn rõ ai chịu trách nhiệm.
- **File không nằm trong database**, chỉ có tên. File nằm trong thư mục `uploads/tasks` của backend và chỉ nhân viên tải được, qua API.
- **Mỗi file có hai tên**, vì hai người có thể nộp file trùng tên. Tên trên ổ đĩa là chuỗi ngẫu nhiên nên không ghi đè nhau.
- **"Quá hạn" không phải một trạng thái.** Hệ thống tự tính khi hạn đã qua mà việc chưa xong.

## 6. Lịch sử hoạt động

### ActivityLogs

Ghi lại ai đã làm gì và lúc nào, để nhân viên và quản trị viên xem ở trang Lịch sử.

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| Id | int | Không | PK |
| CreatedAt | datetime2 | Không | Lúc làm. Có index vì trang Lịch sử luôn lọc theo ngày |
| UserId | int | Không | FK tới `AspNetUsers`, người làm |
| UserRole | nvarchar(20) | Không | Vai trò **lúc làm**: `Customer`, `Staff`, `Admin`. Lưu lại vì vai trò có thể đổi |
| Action | nvarchar(30) | Không | Hành động, ví dụ `LoggedIn`, `ProductUpdated`, `AccountLocked` |
| TargetId | int | Có | Mã của tài khoản, sản phẩm, danh mục hoặc công việc bị tác động, tùy theo `Action` |
| Detail | nvarchar(500) | Có | Mô tả ngắn, ví dụ "Chè xanh, 100g: tồn kho 30 → 25" |

- **Đơn hàng không ghi ở đây**, vì `OrderStatusHistories` đã có ai đổi và lúc nào. Trang Lịch sử đọc cả hai bảng rồi trộn theo thời gian, nên không lưu trùng.
- **`TargetId` không phải khóa ngoại**, vì nó trỏ tới nhiều bảng khác nhau và danh mục có thể đã bị xóa.
- **Không ghi thông tin thừa:** không có mật khẩu, vé đăng nhập, số điện thoại, địa chỉ, lý do trả lại công việc. Với tài khoản chỉ lưu mã, tên và email được tra ra lúc xem.
- **Nhật ký được lưu cùng transaction với thao tác**, nên thao tác bị lỗi thì không có nhật ký.
- Bảng này chỉ thêm dòng mới. Web không có chức năng sửa hay xóa.

## 7. Sơ đồ quan hệ

Ký hiệu `||--o{` nghĩa là một dòng bên trái ứng với không, một hoặc nhiều dòng bên phải. GitHub hiện sơ đồ này thành hình.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "có"
    AspNetUsers ||--o{ AspNetUserLogins : "liên kết"
    AspNetRoles ||--o{ AspNetUserRoles : "được gán"
    Categories ||--o{ Products : "có"
    Products ||--|{ ProductVariants : "có phân loại"
    ProductVariants ||--o{ OrderItems : "được mua trong"
    Orders ||--|{ OrderStatusHistories : "có lịch sử"
    AspNetUsers ||--o{ OrderStatusHistories : "đổi"
    Orders ||--|{ OrderItems : "gồm"
    AspNetUsers ||--o{ Orders : "đặt"
    AspNetUsers ||--o{ CustomerAddresses : "lưu"
    AspNetUsers ||--o{ WorkTasks : "được giao"
    AspNetUsers ||--o{ WorkTasks : "tạo"
    AspNetUsers |o--o{ Conversations : "tạo"
    AspNetUsers ||--o{ ConversationMembers : "tham gia"
    Conversations ||--o{ ConversationMembers : "có"
    Conversations ||--o{ Messages : "chứa"
    AspNetUsers ||--o{ Messages : "gửi"
    AspNetUsers ||--o{ ActivityLogs : "thực hiện"

    AspNetUsers {
        int Id PK
        nvarchar Email
        nvarchar UserName
        nvarchar PasswordHash
        datetimeoffset LockoutEnd
        nvarchar SecurityStamp
        nvarchar FullName
        nvarchar AvatarUrl
        nvarchar Bio
        bit ShowPurchases
        datetime2 CreatedAt
    }
    AspNetRoles {
        int Id PK
        nvarchar Name
    }
    AspNetUserRoles {
        int UserId PK, FK
        int RoleId PK, FK
    }
    AspNetUserLogins {
        nvarchar LoginProvider PK
        nvarchar ProviderKey PK
        int UserId FK
    }
    Categories {
        int Id PK
        nvarchar Name UK
    }
    Products {
        int Id PK
        int CategoryId FK
        nvarchar Name
        nvarchar Description
        nvarchar ProducerName
        nvarchar Unit
        nvarchar ImageUrl
        bit IsHidden
        datetime2 CreatedAt
    }
    ProductVariants {
        int Id PK
        int ProductId FK
        nvarchar Name
        decimal Price
        int StockQuantity
        bit IsHidden
        rowversion RowVersion
    }
    CustomerAddresses {
        int Id PK
        int CustomerId FK
        nvarchar ReceiverName
        nvarchar ReceiverPhone
        nvarchar ReceiverAddress
        nvarchar AddressDetail
        decimal Latitude
        decimal Longitude
        bit IsDefault
    }
    Orders {
        int Id PK
        int CustomerId FK
        nvarchar ReceiverName
        nvarchar ReceiverPhone
        nvarchar ReceiverAddress
        nvarchar AddressDetail
        decimal Latitude
        decimal Longitude
        nvarchar Note
        decimal Subtotal
        decimal ShippingFee
        decimal TotalAmount
        nvarchar Status
        nvarchar CancelReason
        datetime2 CreatedAt
        datetime2 CompletedAt
        rowversion RowVersion
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int ProductVariantId FK
        decimal UnitPrice
        int Quantity
    }
    OrderStatusHistories {
        int Id PK
        int OrderId FK
        nvarchar FromStatus
        nvarchar ToStatus
        int ChangedById FK
        datetime2 ChangedAt
    }
    WorkTasks {
        int Id PK
        nvarchar Title
        nvarchar Description
        nvarchar AttachmentName
        nvarchar AttachmentStoredName
        nvarchar ReportName
        nvarchar ReportStoredName
        int AssigneeId FK
        int CreatedById FK
        date DueDate
        nvarchar Status
        nvarchar ReturnReason
        datetime2 CreatedAt
    }
    Conversations {
        int Id PK
        nvarchar Type
        nvarchar Name
        int CreatedById FK
        nvarchar DirectKey UK
        datetime2 CreatedAt
    }
    ConversationMembers {
        int ConversationId PK, FK
        int UserId PK, FK
        datetime2 JoinedAt
        int LastReadMessageId
    }
    Messages {
        int Id PK
        int ConversationId FK
        int SenderId FK
        nvarchar Content
        datetime2 SentAt
    }
    ActivityLogs {
        int Id PK
        datetime2 CreatedAt
        int UserId FK
        nvarchar UserRole
        nvarchar Action
        int TargetId
        nvarchar Detail
    }
```

Khi xóa dữ liệu:

| Xóa | Kết quả |
|---|---|
| Nhóm chat | Thành viên và tin nhắn bị xóa theo |
| Danh mục còn sản phẩm | Bị chặn |
| Sản phẩm hoặc phân loại đã có trong đơn | Bị chặn, chỉ ẩn được |
| Địa chỉ trong sổ | Xóa hẳn, đơn cũ không bị ảnh hưởng |
| Tài khoản, đơn hàng, nhật ký hoạt động | Không có chức năng xóa |

## 8. Đối chiếu với use case

| Use case | Dữ liệu dùng tới |
|---|---|
| KH01, KH02, KH03 | `Products`, `ProductVariants`, `Categories` |
| KH04, KH05 | `AspNetUsers`, `AspNetUserRoles`, `AspNetUserLogins` |
| KH06 | Không cần bảng, giỏ lưu trên trình duyệt |
| KH07 | Tạo `Orders`, `OrderItems`, `OrderStatusHistories`; trừ `ProductVariants.StockQuantity`. Đọc `CustomerAddresses` để chọn địa chỉ |
| KH13 | `CustomerAddresses`, lọc theo `CustomerId` |
| KH14 | `Latitude`, `Longitude` của `CustomerAddresses` và `Orders` |
| KH15 | `AspNetUsers`; đổi mật khẩu thì `PasswordHash` và `SecurityStamp` cùng đổi |
| KH16 | `AspNetUsers`; khi `ShowPurchases` bật thì đọc thêm `Orders` đã `Completed`, `OrderItems`, `ProductVariants`, `Products` |
| KH08, KH12 | `Orders`, `OrderItems`, lọc theo `CustomerId` |
| KH09, NV03 | `Orders.Status`, `Orders.CancelReason`, `OrderStatusHistories`; cộng lại tồn kho theo `OrderItems` |
| KH10 | `Products`, `ProductVariants`, `Categories`. Không lưu lịch sử chatbot |
| KH11 | Không cần bảng, dùng một file trong backend |
| NV01, NV02 | `Orders`, `OrderItems`, `OrderStatusHistories` |
| NV04, NV05, NV06 | `Categories`, `Products`, `ProductVariants` |
| NV07, NV08 | `WorkTasks`, mặc định lọc theo `AssigneeId` |
| NV09 | `Conversations` loại `Direct`, `ConversationMembers`, `Messages` |
| NV10, NV11 | `Conversations` loại `Group`, `ConversationMembers`, `Messages` |
| NV12, QT05 | `Conversations` loại `Announcement`, `ConversationMembers`, `Messages` |
| QT01 | Tổng `Orders.Subtotal` của các đơn có trạng thái `Completed`, lọc theo `CompletedAt` |
| QT02 | `AspNetUsers`, `AspNetUserRoles`, cột `LockoutEnd`; thêm `ConversationMembers` cho kênh Thông báo |
| QT03, QT04, QT07 | `WorkTasks` |
| NV13 | `AspNetUsers`, `AspNetUserRoles` |
| NV14 | `ActivityLogs` và `OrderStatusHistories`, kèm `AspNetUsers` để lấy tên |

Những quy tắc database không tự kiểm tra được, backend phải lo:

- Người được giao việc và người trong chat phải là nhân viên, không phải khách hàng.
- Mỗi sản phẩm có ít nhất một phân loại.
- Chat riêng có đúng hai thành viên.
- Chỉ quản trị viên gửi tin vào kênh Thông báo.
- Chuyển trạng thái đơn đúng thứ tự và đúng người.
