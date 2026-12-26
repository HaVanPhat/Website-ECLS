# Danh sách use case

> Trạng thái: bản 23, cập nhật 26/12/2026: thêm trạng thái "Chưa xem" và số việc chưa xem trên menu (NV07, H15); công việc phải được quản trị viên duyệt mới hoàn thành (NV08, QT07, H13); ghim file giao việc và nộp file báo cáo, mọi nhân viên xem được (NV07, NV08, H14). Dùng để thiết kế database. Các quyết định ở mục 7 đều đã chốt.

**Use case** là một việc mà người dùng làm được trên hệ thống để đạt một mục đích, ví dụ "Đặt hàng". Nó mô tả người dùng làm gì, chưa nói tới code hay bảng dữ liệu.

## 1. Vai trò

| Vai trò | Là ai | Cách có tài khoản |
|---|---|---|
| Khách hàng | Người xem và mua hàng | Tự đăng ký. Chưa đăng nhập vẫn xem được hàng |
| Nhân viên | Người vận hành cửa hàng: sản phẩm, tồn kho, đơn hàng | Quản trị viên tạo, hoặc đưa một khách đã có tài khoản lên |
| Quản trị viên | Nhân viên có thêm quyền quản lý | Người đầu tiên được tạo tự động khi chạy lần đầu, email và mật khẩu lấy từ user-secrets (nơi giữ bí mật ngoài code) |

Quản trị viên làm được mọi việc của Nhân viên. Mục 3 áp dụng cho cả hai, mục 4 chỉ dành cho Quản trị viên.

## 2. Khách hàng

| Mã | Use case | Cần đăng nhập | Mô tả |
|---|---|---|---|
| KH01 | Xem sản phẩm theo danh mục | Không | Xem danh sách có phân trang, không hiện sản phẩm đã ẩn hoặc có mọi phân loại đều bị ẩn |
| KH02 | Tìm kiếm sản phẩm | Không | Tìm theo tên sản phẩm, không phân biệt dấu và chữ hoa, chữ thường |
| KH03 | Xem chi tiết sản phẩm | Không | Xem ảnh, mô tả, cơ sở sản xuất; chọn phân loại (ví dụ 100g, 500g) để xem giá, còn hàng hay hết |
| KH04 | Đăng ký tài khoản | Không | Nhập họ tên, email và mật khẩu từ 8 ký tự. Mỗi email chỉ đăng ký được một tài khoản. Đăng ký xong thì hỏi có lưu tài khoản, mật khẩu trên máy này không. Đăng nhập bằng Google lần đầu thì tự có tài khoản khách |
| KH05 | Đăng nhập, đăng xuất | | Nhân viên và Quản trị viên cũng dùng chức năng này. Nhập sai mật khẩu 5 lần thì bị khóa 5 phút. Mỗi lần đăng nhập có hạn 8 giờ. Tích "Nhớ tài khoản" thì lần sau điền sẵn email; mật khẩu do trình duyệt hỏi lưu và tự điền, web không tự lưu. Khách đăng nhập được bằng Google; email đã có tài khoản thì nhập mật khẩu một lần để liên kết. Nhân viên và Quản trị viên không dùng được Google |
| KH06 | Quản lý giỏ hàng | Không | Thêm sản phẩm theo phân loại đã chọn, đổi số lượng, xóa. Giỏ lưu trên trình duyệt, mỗi tài khoản một giỏ riêng. Món chọn lúc chưa đăng nhập được gộp vào giỏ của khách khi đăng nhập. Nhân viên và Quản trị viên không có giỏ hàng |
| KH07 | Đặt hàng COD | Có | Nhập thông tin nhận hàng và đặt đơn, trả tiền khi nhận |
| KH08 | Theo dõi đơn hàng | Có | Xem danh sách, chi tiết và trạng thái đơn của chính mình |
| KH09 | Hủy đơn hàng | Có | Hủy được đơn của mình tới trước khi "Đang giao" |
| KH10 | Hỏi chatbot về sản phẩm | Không | Nhận gợi ý sản phẩm, giá và tồn kho lấy từ database |
| KH11 | Hỏi chatbot câu hỏi thường gặp | Không | Hỏi về cách đặt hàng, thanh toán, giao hàng |
| KH12 | Tra cứu đơn hàng qua chatbot | Có | Chỉ xem được đơn của chính mình |
| KH13 | Quản lý sổ địa chỉ | Có | Thêm, sửa, xóa địa chỉ nhận hàng, kèm ghi chú số nhà, tầng, phòng, và chọn địa chỉ mặc định. Chỉ thấy sổ của chính mình |
| KH14 | Chọn vị trí trên bản đồ | Có | Mở cửa sổ bản đồ, ghim hoặc lấy vị trí hiện tại, bấm OK thì địa chỉ tự điền |
| KH15 | Xem và sửa trang cá nhân | Có | Menu có hai mục. "Thông tin" để xem. "Cài đặt" để đổi ảnh đại diện, họ tên, giới thiệu (bio) và mật khẩu. Không đổi được email vì đó là tên đăng nhập. Nhân viên và Quản trị viên cũng dùng chức năng này |
| KH16 | Xem trang cá nhân của khách khác | Có | Thấy ảnh đại diện, họ tên, giới thiệu và ngày tham gia. Chỉ thấy sản phẩm đã mua khi chủ trang bật trong Cài đặt |

Chatbot không đặt hàng và không thêm sản phẩm vào giỏ.

## 3. Nhân viên

| Mã | Use case | Mô tả |
|---|---|---|
| NV01 | Xem và tìm đơn hàng | Xem mọi đơn, lọc theo trạng thái, xem chi tiết và lịch sử đổi trạng thái |
| NV02 | Cập nhật trạng thái đơn | Chuyển đơn sang bước tiếp theo, xem mục 5 |
| NV03 | Hủy đơn hàng | Hủy được tới trước khi đơn "Hoàn thành", ví dụ khách không nhận hàng. Bắt buộc nhập lý do. Tồn kho được cộng lại |
| NV04 | Quản lý danh mục | Thêm, sửa danh mục. Chỉ xóa được danh mục chưa có sản phẩm |
| NV05 | Quản lý sản phẩm | Thêm, sửa thông tin, đơn vị tính, phân loại và giá; tải ảnh; ẩn hoặc hiện sản phẩm, phân loại |
| NV06 | Cập nhật tồn kho | Sửa số lượng còn lại của từng phân loại |
| NV07 | Xem công việc | Xem ghi chú, hạn, trạng thái, tải file giao việc và file báo cáo. Mặc định hiện việc của mình, chọn được "Việc của mọi người". Lý do trả lại chỉ người làm và Quản trị viên thấy. Nút "Quản trị" và mục "Công việc" hiện số việc chưa xem của mình, tự đánh dấu đã xem hoặc chưa xem được |
| NV08 | Gửi kiểm tra công việc | Làm xong thì bấm "Gửi kiểm tra" để quản trị viên duyệt, kèm file báo cáo nếu có. Chỉ gửi được việc của mình. Không tự đánh dấu hoàn thành được |
| NV09 | Chat riêng | Nhắn tin với một nhân viên khác. Mỗi cặp chỉ có một cuộc trò chuyện |
| NV10 | Tạo và quản lý nhóm chat | Tạo nhóm, mời nhiều nhân viên. Người tạo được đổi tên, xóa thành viên và xóa nhóm |
| NV11 | Chat trong nhóm | Nhắn tin, xem tin cũ trong nhóm mình tham gia, rời nhóm |
| NV12 | Đọc thông báo | Xem kênh "Thông báo" luôn được ghim ở đầu danh sách chat |
| NV13 | Xem danh sách tài khoản | Xem, lọc và tìm mọi tài khoản, kể cả khách. Bấm vào một tài khoản thì mở trang cá nhân của họ: nhân viên thấy mục "Thông tin", Quản trị viên có thêm mục "Cài đặt". Nhân viên chỉ xem, các thao tác ở QT02 và QT06 dành cho Quản trị viên |
| NV14 | Xem lịch sử hoạt động | Xem ai đã làm gì và lúc nào, mới nhất ở trên, tối đa 366 ngày mỗi lần. Lọc theo vai trò, người dùng, ngày và hành động. Gồm đăng ký, đăng nhập và các thay đổi về tài khoản, sản phẩm, danh mục, đơn hàng, công việc. Không sửa hay xóa được. Đơn hàng có đủ lịch sử từ đầu, các hành động khác chỉ có từ khi có chức năng này |

## 4. Quản trị viên

| Mã | Use case | Mô tả |
|---|---|---|
| QT01 | Xem báo cáo doanh thu | Xem doanh thu và số đơn theo khoảng ngày, tối đa 366 ngày mỗi lần. Chỉ tính tiền hàng của đơn "Hoàn thành", xếp vào ngày hoàn thành theo giờ Việt Nam |
| QT02 | Quản lý tài khoản | Làm ngay trên danh sách ở NV13. Khóa, mở khóa khách và nhân viên. Tạo tài khoản nhân viên và đặt mật khẩu ban đầu. Khóa là vô thời hạn tới khi mở khóa, và người đang đăng nhập bị thoát ở lần thao tác kế tiếp. Không khóa được tài khoản quản trị viên |
| QT03 | Tạo và giao công việc | Tạo, sửa việc, chọn người làm và hạn, ghim một file và viết ghi chú ngắn. Giao được cho nhân viên hoặc quản trị viên không bị khóa. Hạn không ở trong quá khứ. Chỉ sửa được khi việc chưa gửi kiểm tra |
| QT04 | Theo dõi công việc | Xem mọi việc, lọc theo người làm và trạng thái |
| QT05 | Đăng thông báo | Gửi tin vào kênh "Thông báo" cho mọi nhân viên |
| QT06 | Đưa khách lên nhân viên, gỡ quyền nhân viên | Làm ngay trên dòng của tài khoản trong danh sách. Tài khoản tạo bằng Google thì phải đặt mật khẩu ban đầu. Gỡ quyền thì tài khoản trở lại là khách, không bị xóa. Người bị đổi vai trò phải đăng nhập lại. Không gỡ được quản trị viên. Tài khoản đang bị khóa thì vẫn khóa sau khi đổi vai trò |
| QT07 | Duyệt hoặc trả lại công việc | Làm với việc đang kiểm tra. Trả lại thì bắt buộc nhập lý do |

Cần có QT02 vì nhân viên không thể tự đăng ký.

## 5. Trạng thái đơn hàng

| Từ | Sang | Ai làm | Tồn kho |
|---|---|---|---|
| (đơn mới) | Chờ xác nhận | Khách hàng đặt hàng | Trừ |
| Chờ xác nhận | Đã xác nhận | Nhân viên | Không đổi |
| Đã xác nhận | Đang giao | Nhân viên | Không đổi |
| Đang giao | Hoàn thành | Nhân viên | Không đổi |
| Chờ xác nhận, Đã xác nhận | Đã hủy | Khách hàng hoặc Nhân viên | Cộng lại |
| Đang giao | Đã hủy | Nhân viên | Cộng lại |

Đơn "Hoàn thành" và "Đã hủy" không đổi trạng thái được nữa. Mỗi lần đổi, hệ thống lưu lại ai đổi và lúc nào.

## 6. Chi tiết các use case quan trọng

### KH07. Đặt hàng COD

**Điều kiện:** đã đăng nhập, giỏ có ít nhất một sản phẩm.

**Các bước:**
1. Khách mở trang đặt hàng.
2. Hệ thống hiện sản phẩm, phân loại và tổng tiền theo giá hiện tại trong database.
3. Khách chọn một địa chỉ trong sổ (địa chỉ mặc định được chọn sẵn) hoặc nhập địa chỉ mới, thêm ghi chú (nếu có) rồi bấm "Đặt hàng". Địa chỉ mới được lưu vào sổ nếu khách để tích "Lưu vào sổ địa chỉ".
4. Hệ thống kiểm tra lại dữ liệu và tồn kho, rồi tự tính tổng tiền.
5. Hệ thống tạo đơn "Chờ xác nhận", lưu giá lúc mua, trừ tồn kho.
6. Hệ thống hiện mã đơn và xóa giỏ hàng.

**Trường hợp khác:**
- Chưa đăng nhập: chuyển tới trang đăng nhập, giỏ hàng vẫn còn.
- Thiếu hàng, sản phẩm hoặc phân loại đã bị ẩn: báo rõ sản phẩm nào, không tạo đơn.
- Có lỗi ở bước 5: không tạo đơn và không trừ tồn kho (nhờ dùng chung một transaction).

### KH09. Khách hủy đơn

**Điều kiện:** đơn của chính khách, đang "Chờ xác nhận" hoặc "Đã xác nhận".

**Các bước:**
1. Khách mở chi tiết đơn, bấm "Hủy đơn", có thể nhập lý do, rồi xác nhận.
2. Hệ thống kiểm tra lại chủ đơn và trạng thái.
3. Hệ thống chuyển đơn sang "Đã hủy" và cộng lại tồn kho.

**Trường hợp khác:** nhân viên vừa chuyển đơn sang "Đang giao" thì báo không thể tự hủy nữa.

### NV02. Cập nhật trạng thái đơn

**Điều kiện:** đã đăng nhập với vai trò Nhân viên hoặc Quản trị viên.

**Các bước:**
1. Nhân viên mở chi tiết đơn.
2. Hệ thống chỉ hiện nút cho bước tiếp theo hợp lệ ở mục 5.
3. Nhân viên bấm nút, hệ thống kiểm tra lại rồi lưu trạng thái mới.

**Trường hợp khác:** người khác vừa đổi trạng thái đơn thì báo tải lại trang.

### KH12. Tra cứu đơn hàng qua chatbot

**Điều kiện:** đã đăng nhập.

**Các bước:**
1. Khách hỏi về đơn hàng, có thể kèm mã đơn.
2. Backend tìm trong các đơn của chính khách đó.
3. Chatbot trả lời trạng thái và tổng tiền của đơn.

**Trường hợp khác:**
- Chưa đăng nhập: mời khách đăng nhập.
- Không tìm thấy, hoặc là đơn của người khác: trả lời "không tìm thấy đơn".

Tên, số điện thoại và địa chỉ của khách không được gửi cho dịch vụ AI.

### KH14. Chọn vị trí trên bản đồ

Form địa chỉ và trang đặt hàng có ô địa chỉ, 2 nút lấy vị trí và ô ghi chú địa chỉ. Bản đồ nằm trong cửa sổ riêng.

1. Khách bấm "Lấy vị trí hiện tại" hoặc "Lấy vị trí từ bản đồ". Cả hai mở cùng một cửa sổ bản đồ.
2. Nút thứ nhất ghim ở vị trí hiện tại. Nút thứ hai hiện ghim đang có. Chưa có ghim mà đã gõ địa chỉ thì tìm chỗ đó trên bản đồ.
3. Khách bấm vào bản đồ hoặc kéo ghim để chỉnh. Cửa sổ hiện địa chỉ của ghim để xem trước.
4. Khách bấm "OK": địa chỉ tự điền vào form và cửa sổ đóng. Bấm "Thoát" hoặc phím Esc thì form giữ nguyên.
5. Khách ghi số nhà, tầng, phòng vào ô ghi chú nếu cần. Ô này không bắt buộc và không làm đổi ghim.
6. Khách lưu hoặc đặt hàng. Tọa độ và ghi chú được lưu cùng địa chỉ, nhân viên xem được trong đơn.

Backend chỉ gửi tọa độ hoặc địa chỉ khách gõ cho Nominatim (dịch vụ của OpenStreetMap), không gửi tên, số điện thoại hay ghi chú địa chỉ. Dịch vụ này không cho gửi dữ liệu cá nhân, nên bản demo chỉ dùng địa chỉ mẫu.

**Trường hợp khác:**
- Khách chỉ gõ địa chỉ, không mở bản đồ: vẫn lưu được, không có tọa độ.
- Đã ghim rồi mà thêm chữ vào trước hoặc sau địa chỉ: ghim giữ nguyên. Gõ địa chỉ khác: bỏ ghim cũ, lần mở bản đồ sau sẽ tìm theo địa chỉ mới.
- Không cho phép định vị: khách vẫn bấm vào bản đồ để ghim được.
- Ghim xong mà không tìm được địa chỉ, hoặc dịch vụ lỗi: khách bấm OK để giữ ghim rồi tự gõ. Địa chỉ luôn phải có chữ.
- Địa chỉ trên bản đồ ghi đè chữ khách đã gõ: khách bấm "Dùng lại địa chỉ đã gõ" để lấy lại.

### KH15. Đổi mật khẩu

1. Người dùng mở Cài đặt, nhập mật khẩu hiện tại và mật khẩu mới hai lần.
2. Hệ thống lưu mật khẩu mới. Các máy khác đang đăng nhập tài khoản này bị thoát, máy đang dùng thì không.

**Trường hợp khác:**
- Sai mật khẩu hiện tại 5 lần: khóa tạm 5 phút, giống lúc đăng nhập.
- Tài khoản tạo bằng Google chưa có mật khẩu: đặt được luôn, không hỏi mật khẩu hiện tại. Sau đó đăng nhập được bằng cả hai cách.

### KH16. Khách khác xem được gì

- Công tắc "Cho người khác xem sản phẩm tôi đã mua" mặc định tắt với mọi tài khoản.
- Khi bật: hiện tên, ảnh sản phẩm và ngày mua của các đơn "Hoàn thành".
- Không bao giờ hiện cho khách khác: email, số điện thoại, địa chỉ, số tiền, mã đơn.
- Tài khoản đang bị khóa, nhân viên và quản trị viên không có trang cho khách xem.

### NV07, NV08, QT03, QT07. Giao và duyệt công việc

| Từ | Sang | Ai làm |
|---|---|---|
| (việc mới) | Chưa xem | Quản trị viên giao việc |
| Chưa xem | Chưa hoàn thành | Người được giao bấm "Đánh dấu đã xem" |
| Chưa hoàn thành | Chưa xem | Người được giao bấm "Đánh dấu chưa xem", hoặc Quản trị viên giao sang người khác |
| Chưa xem, Chưa hoàn thành, Quá hạn | Đang kiểm tra | Người được giao bấm "Gửi kiểm tra" |
| Đang kiểm tra | Đã hoàn thành | Quản trị viên bấm "Duyệt" |
| Đang kiểm tra | Chưa xem | Quản trị viên bấm "Trả lại" và nhập lý do |

"Quá hạn" do hệ thống tự tính: việc chưa xem hoặc chưa hoàn thành mà đã qua hạn. Việc vừa quá hạn vừa chưa xem thì hiện cả hai nhãn. Việc đang kiểm tra thì không tính quá hạn.

Màu của nhãn: Chưa xem xanh lam, Chưa hoàn thành xám, Quá hạn đỏ, Đang kiểm tra vàng, Đã hoàn thành xanh lá.

**Trường hợp khác:**
- Người khác vừa đổi trạng thái: báo lỗi và hiện trạng thái mới.
- Quản trị viên nhận việc cũng phải gửi kiểm tra, rồi mới duyệt được, kể cả việc của chính mình.
- Việc bị trả lại sau khi đã qua hạn thì lại hiện "Quá hạn".

**Số việc chưa xem:**
- Chỉ đếm việc được giao cho chính người đang đăng nhập. Bằng 0 thì không hiện, trên 9 thì hiện "9+".
- Tự cập nhật mỗi 30 giây và ngay sau mỗi thao tác.
- Chỉ người được giao đánh dấu được, Quản trị viên cũng không làm thay. Không ghi vào Lịch sử.

**File của công việc:**
- Mỗi việc có tối đa hai file: file giao việc do Quản trị viên ghim và file báo cáo do người làm nộp. Cả hai đều không bắt buộc.
- Chỉ nhận PDF, Word (.docx), Excel (.xlsx), tối đa 10 MB. Hệ thống xem cả nội dung file, không chỉ đuôi file.
- Mọi nhân viên tải được file của nhau. Khách và người chưa đăng nhập thì không. PDF xem được ngay trên trình duyệt.
- Gửi lại sau khi bị trả lại: chọn file mới thì thay file báo cáo cũ, bỏ trống thì giữ file cũ.

### NV09 đến NV12, QT05. Chat nội bộ

Có 3 loại cuộc trò chuyện, đều chỉ gửi tin nhắn văn bản:

| Loại | Ai tham gia | Ai gửi tin | Ai đổi tên, xóa |
|---|---|---|---|
| Chat riêng | Đúng hai người | Cả hai | Không ai |
| Nhóm | Người tạo và những người được mời | Mọi thành viên | Người tạo nhóm |
| Thông báo | Mọi nhân viên, tự động có | Chỉ Quản trị viên | Không ai |

**Mở chat riêng:**
1. Nhân viên chọn một người trong danh sách nhân viên.
2. Nếu hai người đã có cuộc trò chuyện thì hệ thống mở lại, chưa có thì tạo mới.

**Tạo nhóm:**
1. Nhân viên nhập tên nhóm và chọn những người muốn mời.
2. Hệ thống tạo nhóm, nhóm hiện trong danh sách chat của mọi thành viên.
3. Người tạo có thể mời thêm người sau đó.

**Tin chưa đọc:** mỗi cuộc trò chuyện hiện số tin chưa đọc, kể cả kênh "Thông báo". Mở ra xem thì số này về 0.

**Trường hợp khác:**
- Rời nhóm hoặc bị xóa khỏi nhóm: không xem được nhóm nữa, tin đã gửi vẫn còn.
- Người tạo không rời nhóm được, chỉ xóa cả nhóm.
- Xóa nhóm: hỏi xác nhận trước, vì nhóm và tin nhắn biến mất với mọi thành viên.
- Không phải thành viên: không xem được tin nhắn, kể cả khi biết địa chỉ của nhóm.
- Nhân viên mở kênh "Thông báo": chỉ đọc, không có ô nhập tin. Backend cũng từ chối nếu cố gửi.

## 7. Các quyết định

| Mã | Câu hỏi | Kết quả | Trạng thái |
|---|---|---|---|
| H1 | Nhân viên có được sửa sản phẩm không? | Có, gồm cả danh mục, giá và tồn kho | Đã chốt |
| H2 | Nhân viên hủy đơn được tới lúc nào? | Trước khi "Hoàn thành", để xử lý cả khi khách không nhận hàng. Nhân viên phải nhập lý do | Đã chốt |
| H3 | Ai được tạo và giao việc? | Chỉ Quản trị viên | Đã chốt |
| H4 | Câu hỏi thường gặp lưu ở đâu? | Một file trong backend, không có trang quản lý | Đã chốt |
| H5 | Chat nội bộ theo kiểu nào? | Giống Messenger: chat riêng, nhóm và kênh "Thông báo" được ghim | Đã chốt |
| H6 | Sản phẩm có nhiều phân loại thì sao? | Mỗi phân loại có giá và tồn kho riêng, giống chọn size trên Shopee | Đã chốt |
| H7 | Có lưu lịch sử đổi trạng thái đơn không? | Có, lưu trong database | Đã chốt |
| H8 | Phí giao hàng tính thế nào? | Để sau. Hiện chưa thu phí, doanh thu chỉ tính tiền hàng | Đã chốt |
| H9 | Có hiện số tin chưa đọc không? | Có | Đã chốt |
| H10 | Có được rời nhóm, xóa thành viên không? | Thành viên được rời, người tạo được xóa thành viên | Đã chốt |
| H11 | Ai xem được lịch sử hoạt động? | Nhân viên và Quản trị viên, và không ai sửa hay xóa được trên web. Không ghi mật khẩu, số điện thoại hay địa chỉ | Đã chốt |
| H12 | Khách có được chat với nhau không? | Không. Khách hỏi chatbot về sản phẩm và đơn hàng, chat nội bộ chỉ dành cho nhân viên | Đã chốt |
| H13 | Nhân viên có tự đánh dấu việc đã hoàn thành được không? | Không. Nhân viên gửi kiểm tra, quản trị viên duyệt hoặc trả lại | Đã chốt |
| H14 | Nhân viên có xem được file công việc của nhau không? | Có, mọi nhân viên đọc và tải được | Đã chốt |
| H15 | Nhân viên có tự chuyển việc về "Chưa xem" được không? | Có, với việc của mình chưa gửi kiểm tra. Khi đó số thông báo tăng lại | Đã chốt |

## 8. Không làm trong bản thực tập

Nhiều người bán, thanh toán online, phí giao hàng, mã giảm giá, chat giữa khách với nhau, quên mật khẩu qua email, gửi file hoặc gọi thoại trong chat, sửa hoặc xóa từng tin nhắn, Gantt, chấm công.
