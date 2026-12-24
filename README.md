# MacroMose

Ứng dụng Windows desktop xây dựng bằng **.NET 8**, **WPF** và mô hình **MVVM** gọn nhẹ (dùng `CommunityToolkit.Mvvm` và `Microsoft.Extensions.Hosting`).

## Yêu cầu môi trường

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.4xx` trở lên, đã cố định trong `global.json`)
- IDE khuyến nghị: JetBrains Rider, Visual Studio 2022 hoặc VS Code

## Cấu trúc thư mục

```text
MacroMose/
├── .editorconfig                  # Quy chuẩn code style & analyzer cho C# / XAML
├── .gitattributes                 # Chuẩn hóa xuống dòng (CRLF/LF) & file nhị phân
├── .gitignore                     # Bỏ qua bin/, obj/, .vs/, .idea/, secrets cục bộ...
├── Directory.Build.props          # Cấu hình MSBuild dùng chung (Nullable, ImplicitUsings, LangVersion...)
├── Directory.Packages.props       # Central Package Management (quản lý version NuGet tập trung)
├── global.json                    # Cố định phiên bản .NET SDK
├── MacroMose.sln                  # File solution gom src/, tests/ và Solution Items
├── docs/                          # Tài liệu dự án
├── src/
│   └── MacroMose.App/             # Ứng dụng WPF chính
│       ├── App.xaml(.cs)          # Khởi tạo Generic Host DI, logging và bắt lỗi toàn cục
│       ├── AssemblyInfo.cs        # Thuộc tính ThemeInfo của WPF
│       ├── appsettings.json       # Cấu hình ứng dụng & logging
│       ├── Assets/                # Icons, hình ảnh, fonts
│       ├── Converters/            # IValueConverter cho binding XAML
│       ├── Models/                # Lớp dữ liệu / domain models
│       ├── Resources/             # ResourceDictionaries (màu sắc, style)
│       ├── Services/              # Interface & implementation nghiệp vụ
│       ├── ViewModels/            # ViewModel (CommunityToolkit.Mvvm)
│       └── Views/                 # Cửa sổ & UserControl XAML
└── tests/
    └── MacroMose.App.Tests/       # Unit test (xUnit)
```

## Lệnh thường dùng

```powershell
# Khôi phục package NuGet
dotnet restore

# Build toàn bộ solution
dotnet build

# Chạy ứng dụng
dotnet run --project src/MacroMose.App/MacroMose.App.csproj

# Chạy unit test
dotnet test

# Đóng gói bản Release (win-x64, tự chứa runtime)
dotnet publish src/MacroMose.App/MacroMose.App.csproj -c Release -r win-x64 --self-contained true -o publish
```

## Ghi chú mở rộng

- Thêm package NuGet mới: khai báo version tại `Directory.Packages.props`, sau đó chỉ cần `<PackageReference Include="TenPackage" />` trong file `.csproj` tương ứng.
- Cấu hình bí mật / môi trường local: dùng `appsettings.Local.json` (đã được thêm vào `.gitignore`).
- Khi ứng dụng lớn hơn, có thể tách `Models/` và `Services/` sang project class library `MacroMose.Core` để tái sử dụng.
