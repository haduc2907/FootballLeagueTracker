# Football League Tracker

Ứng dụng full-stack để quản lý giải bóng đá, đăng ký đội theo mùa, lập lịch thi đấu, nhập tỉ số và xem bảng xếp hạng tự tính.

- Backend: C#, ASP.NET Core Web API, .NET 10, SQLite.
- Frontend: React, Vite, giao diện tiếng Việt.
- API: JSON, DTO, kiểm tra đầu vào và tài liệu OpenAPI ở `/openapi/v1.json` trong môi trường Development.

## Chạy trên Windows

1. Chuẩn bị .NET 10 SDK, Visual Studio hỗ trợ .NET 10 và Node.js tương thích với Vite.
2. Mở `backend/FootballLeagueTracker/FootballLeagueTracker.slnx`, chọn profile **http**, bấm **F5**. API mặc định ở `http://localhost:5148`.
3. Mở terminal ở thư mục gốc và chạy:

   ```powershell
   cd frontend
   npm.cmd ci
   npm.cmd run dev
   ```

4. Mở địa chỉ Vite hiện trên terminal, thông thường là `http://localhost:5173`.

Vite chuyển tiếp các đường dẫn `/api` đến backend khi chạy local. Nếu đổi cổng backend, đặt biến môi trường `VITE_API_TARGET` trước khi chạy Vite.

## Demo

1. Mở **Bảng xếp hạng** để xem dữ liệu minh họa Premier League 2026/27 với bốn đội.
2. Vào **Quản lý mùa giải**, tạo một giải và một mùa mới, rồi đăng ký hai đội.
3. Vào **Lịch & kết quả**, chọn đội nhà, đội khách và giờ thi đấu. Tạo trận rồi lưu tỉ số.
4. Quay lại **Bảng xếp hạng** để xem điểm, số trận, bàn thắng, bàn thua và hiệu số. Sửa tỉ số và kiểm tra lại thứ hạng.
5. Khởi động lại backend và mở lại mùa vừa tạo để kiểm tra dữ liệu vẫn còn.

Dữ liệu mẫu phục vụ demo. Backend tự tạo database SQLite ở `App_Data/football-league.db` dưới thư mục project khi chạy lần đầu. Có thể đặt `Database__Path` để dùng tệp khác và đặt `Database__SeedDemoData=false` trước lần chạy đầu để tạo database trống. Trên Windows backend dùng SQLite tích hợp trong hệ điều hành. Trên Linux/macOS backend cần thư viện SQLite hệ thống.

## Cách xử lý dữ liệu

- `Controllers` nhận request, kiểm tra điều kiện nghiệp vụ và trả DTO cùng mã trạng thái HTTP.
- `CompetitionStore` chạy các câu SQL có tham số. SQLite cấp ID và kiểm tra khóa ngoại để giữ đúng quan hệ giải, mùa, đội và trận.
- Bảng xếp hạng dùng SQL `UNION ALL` để biểu diễn một kết quả dưới góc nhìn của cả hai đội, rồi dùng `GROUP BY` để cộng số trận và bàn thắng theo đội. LINQ sắp xếp theo điểm, hiệu số, bàn thắng và tên đội.
- Một trận chỉ được tính khi đã nhập tỉ số. Thắng được 3 điểm, hòa được 1 điểm, thua được 0 điểm. Các mùa xếp hạng độc lập.
- Bản demo dùng cục bộ. Các API ghi dữ liệu chưa có đăng nhập hoặc phân quyền.

## Kiểm tra

- Backend: `dotnet build backend/FootballLeagueTracker/FootballLeagueTracker.slnx`.
- Frontend: chạy `npm.cmd run lint` và `npm.cmd run build` trong thư mục `frontend`.
- Dùng `FootballLeagueTracker.http` trong Visual Studio để gửi các request đọc API và thử thêm giải.

## Mô tả cho CV

**Football League Tracker | ASP.NET Core, React, SQLite**

- Phát triển ứng dụng quản lý giải bóng đá với REST API và giao diện React, hỗ trợ mùa giải, đăng ký đội, lịch thi đấu và nhập kết quả.
- Tính bảng xếp hạng từ kết quả trận đấu bằng truy vấn SQL tổng hợp và LINQ để áp dụng các tiêu chí xếp hạng.
