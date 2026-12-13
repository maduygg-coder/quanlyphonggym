# Quản lý phòng tập Gym
Báo cáo thực hành môn Lập trình nâng cao · Bản nháp cho nhóm hai người

## 1. Bài toán
Lễ tân cần tìm nhanh hội viên, kiểm tra hạn tập và ghi nhận tiền đã thu.
Chủ phòng tập cần biết doanh thu từng kỳ và gói nào được chọn nhiều.
Bản thực hành dùng chung một tài khoản quản lý. Nhân viên xác nhận thu tiền thủ công.

## 2. Phạm vi và phân công đề xuất
| Thành viên | Chức năng | Tiêu chí nghiệm thu |
|---|---|---|
| 1 | Hội viên | Thêm, tìm, sửa, xóa và phân biệt còn hạn, hết hạn, chưa đăng ký |
| 1 | Gói tập | Đặt giá, số tháng, trạng thái bán và tra cứu |
| 2 | Đăng ký và gia hạn | Tính thời hạn, thu tiền, lưu hóa đơn trong giao dịch |
| 2 | Báo cáo doanh thu | Tra cứu hóa đơn, tổng ngày, tháng, năm và xếp hạng gói theo lượt |

## 3. Thiết kế
GUI dùng WinForms. Sự kiện Click gọi các hàm bất đồng bộ của GymService.
TextChanged lọc danh sách, SelectionChanged điều chỉnh nút sửa và xóa.
BLL kiểm tra dữ liệu, tính thời hạn, tổng hợp số liệu và điều phối giao dịch.
DAL cung cấp GymDb và Repository. Mỗi thao tác mở một DbContext riêng.
Program đăng ký IRepository và GymService trong bộ chứa DI. Các form nhận
dịch vụ qua hàm tạo. Có thể đổi cấu hình lưu trữ mà không sửa giao diện.

HoiVien và GoiTap đều có quan hệ một-nhiều với DangKy. Mỗi DangKy phát sinh
một HoaDon khi thu tiền. Chỉ mục duy nhất trên HoaDon.DangKyId chặn hóa đơn
thứ hai cho cùng một kỳ. TaiKhoan lưu salt và giá trị băm PBKDF2.
Schema.sql chứa định nghĩa bảng, chỉ mục và khóa ngoại.

## 4. Nghiệp vụ trọng tâm
Ví dụ kỳ một tháng bắt đầu 10/03 thì ngày tập cuối là 09/04.
Hệ thống lưu 10/04 làm mốc hết hiệu lực. Gia hạn trước mốc này sẽ nối
tiếp từ 10/04. Nếu khách quay lại sau khi hết hạn, kỳ mới tính từ ngày thu.
AddMonths điều chỉnh về cuối tháng nếu tháng đích thiếu ngày tương ứng.
Hóa đơn lưu số tiền thực thu, đăng ký lưu tên gói tại thời điểm mua.
Thay đổi bảng giá sau đó không làm đổi doanh thu cũ.
Doanh thu được cộng theo ngày thanh toán, kể cả khi kỳ tập bắt đầu tháng sau.

GymService.Pay mở transaction với mức cô lập Serializable. Với khách mới,
hệ thống ghi hội viên, lấy mã tự sinh, ghi đăng ký rồi ghi hóa đơn.
SaveChangesAsync gửi từng thay đổi vào cùng giao dịch. CommitAsync xác nhận
tất cả khi thành công. RollbackAsync hủy cả ba bước nếu có ngoại lệ.

## 5. Kiểm thử và giới hạn
Tests/Program.cs dùng SQLite riêng. Một trigger cố ý từ chối INSERT vào HoaDon.
Sau lỗi, số dòng của cả ba bảng phải giữ nguyên. Các ca khác kiểm tra đăng nhập,
khởi tạo lặp, gia hạn, doanh thu, trùng số, giá, sửa và xóa. Xem KET_QUA.txt.
Cần kiểm tra giao diện trên Windows và chạy lại tình huống thực tế với SQL Server.
Bản demo tải danh sách vào bộ nhớ, phù hợp bộ dữ liệu nhỏ. Khi triển khai thực tế
cần phân quyền, thay tài khoản mẫu và bổ sung phân trang, sao lưu, quản lý hoàn tiền.
