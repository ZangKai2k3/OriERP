# OriERP

Mình làm OriERP để quản lý việc cho thuê áo dài ở tiệm Ori, Bến Tre. Ứng dụng chạy trên Windows, viết bằng C# WinForms và dùng SQL Server.

## Tiệm dùng OriERP để làm gì?

- Quản lý áo theo mã, ảnh và số lượng từng cỡ. Có thể ẩn mẫu ngừng cho thuê và mở lại khi cần.
- Kiểm tra áo theo lịch, đặt trước, giao áo, đổi hạn trả và lưu hợp đồng PDF.
- Nhận trả toàn bộ hoặc từng phần. Áo trả bình thường chuyển sang giặt, áo mất hoặc hỏng được ghi theo từng món.
- Theo dõi tiền cọc, tiền thu thêm và tiền hoàn. Nếu nhập nhầm, có thể điều chỉnh giao dịch và xem lại trong lịch sử.

Giá trong danh mục là giá thuê 24 giờ. Ví dụ, một áo giá 80.000 VNĐ sẽ có tiền thuê 80.000 VNĐ ở mốc 24 giờ và 160.000 VNĐ ở mốc 24 giờ 01 phút, trước khi áp voucher hoặc trừ cọc. Khi đặt trước, hệ thống chừa thêm 24 giờ giặt dự kiến sau hạn trả. Mỗi phiếu có thể áp dụng một voucher và có thể bật yêu cầu nhập CCCD.

Trong **Sổ thu/hoàn và doanh thu**, xem tiền thực nhận theo ngày ghi sổ và doanh thu theo phiếu đã quyết toán. Sửa giao dịch sẽ giữ dòng gốc và ghi phần chênh lệch vào ngày điều chỉnh. Với phiếu còn mở, sửa tiền cọc cũng cập nhật số còn phải thu.

## Chạy từ mã nguồn

1. Chuẩn bị Visual Studio với bộ công cụ phát triển ứng dụng .NET Desktop, .NET Framework 4.8 Developer Pack và SQL Server 2022.
2. Khởi tạo cơ sở dữ liệu theo thứ tự ở mục bên dưới.
3. Mở `OriERP.sln` và build cấu hình **Release**. Dự án đã đặt đích x64.
4. Mở `bin\Release\OriERP.exe.config` và chỉnh `Server` theo SQL Server trên máy. Cấu hình mẫu dùng tài khoản Windows. Nếu tài khoản vận hành cần cấp quyền hoặc muốn đặt thư mục lưu ảnh riêng qua `DataRoot`, xem [hướng dẫn triển khai](HUONG_DAN_TRIEN_KHAI.txt).
5. Chạy `bin\Release\OriERP.exe`.

## Cơ sở dữ liệu

**Cài mới.** Chạy `Database_OriERP.sql`, sau đó chạy các tập lệnh từ `Update_Operations.sql` trở đi theo thứ tự bên dưới.

**Nâng cấp.** Sao lưu cơ sở dữ liệu cùng thư mục `Images` trước khi chạy các bản cập nhật còn thiếu. Thứ tự cập nhật đầy đủ là:

1. `Update_OriERP.sql`
2. `Update_Operations.sql`
3. `Update_Voucher.sql`
4. `Update_CCCD.sql`
5. `Update_HopDong.sql`
6. `Update_Validation.sql`
7. `Update_ChotQuy.sql`
8. `Update_MauAn.sql`

`Images` nằm trong `DataRoot` nếu đã cấu hình, hoặc cạnh tệp chạy nếu để trống. Khi chuyển máy, dùng cơ sở dữ liệu và thư mục ảnh từ cùng một lần sao lưu.

## Kiểm tra sau khi cập nhật

- Chạy [Kiem_Thu_Operations.sql](Kiem_Thu_Operations.sql) trên cơ sở dữ liệu thử mới đã khởi tạo, có tên bắt đầu bằng `OriOpsCheck_` và chưa có phiếu thuê.
- Thử ẩn rồi khôi phục một mẫu. Kiểm tra lại giá và số áo từng cỡ.
- Tạo một phiếu thử, lưu hợp đồng PDF, sửa tiền cọc và đối chiếu số còn phải thu với sổ thu/hoàn.
