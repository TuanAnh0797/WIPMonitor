# WIP Monitor — Theo dõi tồn bán thành phẩm tủ lạnh

Ứng dụng WPF (.NET 6) theo dõi tồn cánh và cabinet theo từng line sản xuất, đọc dữ liệu từ PLC Mitsubishi (MC Protocol).

## Yêu cầu
- Windows
- .NET 6 SDK trở lên
- Visual Studio 2022 (khuyến nghị) hoặc `dotnet` CLI

## Cách chạy
1. Mở thư mục dự án.
2. Build & chạy:
   - Visual Studio: mở `WIPMonitor.csproj`, nhấn F5.
   - CLI: `dotnet run`
3. Lần đầu chạy: database SQLite tự tạo tại `Resources/Database/WIPMonitor.db`, kèm dữ liệu demo (2 line + tồn mẫu) để màn hình chính có số ngay.

## Tài khoản mặc định
- Tài khoản: `admin`
- Mật khẩu: `1`
- Quyền: Admin (thấy menu Cài đặt và Quản lý người dùng)

## Các màn hình
- **Trang chính**: hiển thị tồn cánh/cabinet theo model cho từng line. Tích/bỏ tích để ẩn/hiện line (ẩn chỉ ẩn UI, PLC vẫn chạy nền). Bấm vào một model để xem danh sách serial.
- **Lịch sử**: tra cứu/lọc tồn theo serial, loại, trạng thái; xóa tay theo serial; export Excel.
- **Cài đặt** (Admin):
  - *Line & Station*: thêm/sửa/xóa line; mỗi line cấu hình các trạm PLC (loại, IP, port, thanh ghi). Nhấn "Lưu tất cả & áp dụng" để lưu và khởi động lại kết nối PLC.
  - *Master cánh*: thêm/sửa/xóa tay hoặc import CSV (mẫu tại `Resources/ImportTemplate/WingMasterTemplate.csv`, định dạng `Serial,Model`).

## Quy tắc nghiệp vụ
- Trạm **Wing** scan serial → tra model từ Master cánh → +1 tồn cánh.
- Trạm **Cabinet** scan serial → model = 12 ký tự đầu (bắt đầu "NR") → +1 tồn cabinet.
- Trạm **Assembly** scan serial → tìm serial trong tồn:
  - Có và đang "Ready" → đánh dấu "Assembled" (ẩn khỏi UI, vẫn lưu để truy vết).
  - Không tìm thấy → bỏ qua.
- Serial trùng khi vệ sinh lại → cập nhật thời gian + đưa về Ready.
- Serial unique toàn hệ thống. Tồn của một line = số serial Ready có line nguồn là line đó.

## PLC
- Hỗ trợ cả 1 PLC dùng chung (các trạm cùng IP:Port khác thanh ghi) và nhiều PLC riêng.
- Các trạm cùng IP:Port được gom vào 1 vòng đọc dùng chung 1 kết nối TCP.
- **Tự động kết nối lại** khi mất mạng: thử lại với backoff tăng dần (1s → x2 → tối đa 30s); khi nối lại được thì reset về 1s. Không cần thao tác tay.
- **Ghi log kết nối**: mỗi lần mất/khôi phục kết nối được ghi vào `plc_connection.log` (cạnh file thực thi), chỉ ghi khi trạng thái thay đổi nên không spam.
- Lưu ý: dữ liệu demo seed sẵn tồn để xem giao diện; để đọc PLC thật cần cấu hình đúng IP/thanh ghi trong màn Cài đặt và có PLC phản hồi.

## Đổi tên namespace
Toàn bộ namespace là `WIPMonitor`. Nếu muốn đổi, sửa `RootNamespace`/`AssemblyName` trong csproj và thay namespace trong các file.
