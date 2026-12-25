# MacroMose

Ứng dụng Windows desktop **Macro Chuột & Phím kiểu Logitech G HUB** xây dựng bằng **.NET 8**, **WPF** và mô hình **MVVM** gọn nhẹ (single-project).

Khi bạn nhấn một **nút trên chuột** (ví dụ: Nút hông 4 / Back, Nút hông 5 / Forward, Nút giữa...), MacroMose sẽ tự động thực thi **chuỗi thao tác bàn phím + chuột** đã thiết lập.

> **Phạm vi sử dụng:** MacroMose dùng Win32 API chuẩn (`WH_MOUSE_LL`, `WH_KEYBOARD_LL`, `SendInput`, `RegisterHotKey`) dành cho tự động hoá tác vụ văn phòng/cá nhân hợp lệ. Không khuyến khích sử dụng để gian lận trong trò chơi có cơ chế chống bot (anti-cheat).

## Tính năng chính (giống Logitech G HUB)

- **Gán macro vào nút chuột kích hoạt:** `Nút hông 4 (Back)`, `Nút hông 5 (Forward)`, `Nút giữa (Cuộn)`, `Chuột phải`, `Chuột trái`.
- **3 chế độ kích hoạt:**
  - **Chạy 1 lần (`NoRepeat`):** bấm nút là chạy hết chuỗi 1 lần.
  - **Giữ để lặp (`RepeatWhileHolding`):** giữ nút chuột để lặp liên tục, nhả ra là dừng ngay.
  - **Bật / Tắt (`Toggle`):** bấm lần 1 để bật lặp, bấm lại lần 2 để tắt.
- **Tuỳ chọn chặn nút chuột gốc (`SuppressTriggerButton`):** ví dụ bấm nút hông 4 sẽ chạy macro mà trình duyệt không bị Back trang.
- **Chuỗi hành động hỗn hợp bàn phím & chuột:**
  - Bàn phím: `KeyDown`, `KeyUp` (hỗ trợ scan code + extended keys như Ctrl/Alt/Shift/mũi tên).
  - Chuột: `Move`, `Wheel`, `Left`/`Right`/`Middle`/`XButton1`/`XButton2` (`Down`/`Up`). Toạ độ `(0, 0)` nghĩa là click ngay tại vị trí con trỏ hiện tại.
- **Ghi thao tác thực tế (Chuột + Bàn phím):** tự lọc phím auto-repeat khi giữ phím, tuỳ chọn bật/tắt ghi di chuyển chuột.
- **Chế độ Lắng nghe (`● Bật lắng nghe`):** bật/tắt toàn cục; có thể bật tự động khi mở app.
- **An toàn chống kẹt phím/chuột:** luôn nhả toàn bộ phím và nút chuột đang giữ trong `finally` khi dừng khẩn cấp (`ESC`) hoặc có lỗi.
- **Quản lý macro:** bật/tắt từng macro, tạo mới, đổi tên, nhân bản, xoá, tự động lưu.
- **Tâm ngắm màn hình (tích hợp ScreenCrosshair):** lớp phủ xuyên chuột (`WS_EX_TRANSPARENT`), luôn nổi trên cùng, hỗ trợ 5 hình dạng (`Chấm tròn`, `Dấu cộng`, `Vòng tròn`, `Vòng tròn có tâm`, `Chữ X`), chỉnh kích thước `2–40 px`, chọn màu sắc, xem trước trực tiếp và căn chỉnh vị trí từng pixel.
- Lưu trữ tự động tại `%AppData%\MacroMose\` (`macros\`, `settings.json`, `logs\`).

## Phím tắt mặc định

- **Bật/tắt ghi thao tác:** `Ctrl + Shift + R`
- **Chạy thử / dừng macro đang chọn:** `Ctrl + Shift + P`
- **Dừng khẩn cấp (chỉ kích hoạt khi đang Ghi hoặc Phát):** `ESC`

## Cấu trúc thư mục

```text
MacroMose/
├── src/MacroMose.App/
│   ├── app.manifest               # PerMonitorV2 DPI awareness
│   ├── Core/
│   │   ├── Abstractions/          # IMouseHook, IKeyboardHook, IInputSimulator, IHotkeyManager...
│   │   ├── Engine/                # MacroRecorder, MacroPlayer, MacroTriggerEngine
│   │   ├── Models/                # Macro, MacroStep, MouseTriggerButton, TriggerActivationMode...
│   │   └── Timing/                # PrecisionTimeProvider (Stopwatch + WaitHandle + spin-wait)
│   ├── Interop/                   # NativeMethods, LowLevelMouseHook, LowLevelKeyboardHook, SendInputSimulator, GlobalHotkeyManager
│   ├── Infrastructure/            # JsonMacroRepository, AppSettingsStore, FileLoggerProvider
│   ├── Converters/                # XAML value converters
│   ├── Resources/                 # Colors.xaml, Styles.xaml
│   ├── Services/                  # AppInfoService, WpfDialogService
│   ├── ViewModels/                # MainViewModel, MacroItemViewModel, MacroStepViewModel
│   └── Views/                     # MainWindow.xaml(.cs)
└── tests/MacroMose.App.Tests/     # xUnit tests cho Recorder, Player, TriggerEngine, Repository, ViewModel
```

## Lệnh build, chạy, test và đóng gói

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project src/MacroMose.App/MacroMose.App.csproj
dotnet publish src/MacroMose.App/MacroMose.App.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true -o publish
```
