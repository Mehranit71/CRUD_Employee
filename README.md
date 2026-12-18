# CRUD Employee with gRPC (Protocol Buffers)

پیاده‌سازی عملیات CRUD روی مدل کارمند (Employee) با استفاده از Protocol Buffers و gRPC به‌جای REST/JSON.

## مدل داده

| فیلد | نوع |
| :--- | :--- |
| Id | int64 |
| Name (نام) | string |
| Family (نام خانوادگی) | string |
| NationalCode (کد ملی) | string |
| BirthDate (تاریخ تولد) | string |

## تکنولوژی‌ها

- ASP.NET Core (.NET 8)
- gRPC و Protocol Buffers (`employee.proto`)
- ذخیره‌سازی در حافظه (بدون دیتابیس، مخصوص این تسک)
- xUnit (تست)

## ساختار پروژه

```text
CRUD_Employee/
├── Employee.Server/
│   ├── Protos/
│   │   └── employee.proto
│   ├── Services/
│   │   ├── EmployeeStore.cs        # ذخیره‌سازی در حافظه (List + lock)
│   │   └── EmployeeGrpcService.cs  # منطق RPCها و اعتبارسنجی
│   ├── Program.cs
│   └── Employee.Server.csproj
├── Employee.Client/
│   ├── Protos/
│   │   └── employee.proto
│   ├── Program.cs                  # کلاینت کنسول برای تست RPCها
│   └── Employee.Client.csproj
└── README.md
```

## عملیات پشتیبانی‌شده (RPC)

| RPC | توضیح |
| :--- | :--- |
| `CreateEmployee` | ایجاد کارمند جدید، برمی‌گردونه `Employee` با آیدی خودکار |
| `GetEmployee` | دریافت کارمند با آیدی |
| `GetAllEmployees` | دریافت همه کارمندان |
| `UpdateEmployee` | ویرایش کارمند موجود |
| `DeleteEmployee` | حذف کارمند، برمی‌گردونه `Success=true` |

## اعتبارسنجی

اعتبارسنجی در سمت سرور (`EmployeeGrpcService`) انجام می‌شه و خطاها با `StatusCode.InvalidArgument` برمی‌گردن:

- نام و نام خانوادگی: الزامی
- کد ملی ایرانی (10 رقم): بررسی رقم کنترل با الگوریتم Mod-11؛ کدهای تکراری (مثل `1111111111`) رد می‌شوند.
- کد ملی اتباع: طول‌های مجاز 7، 9، 11 و 13 رقم (فقط عددی، حداکثر 13 رقم).
- تاریخ تولد شمسی: اعتبارسنجی با `PersianCalendar` — ماه ۱ تا ۱۲، روز معتبرِ همان ماه (مثلاً ۳۱ در ماه ۷ رد می‌شود)، سال از ۱۳۰۰ تا سال جاری و عدم تولد در آینده.

## مدیریت خطا (gRPC Status Codes)

| کد | کاربرد در این پروژه |
| :--- | :--- |
| `InvalidArgument` | ورودی نامعتبر: نام/نام خانوادگی خالی، کد ملی با طول یا چک‌سام اشتباه، تاریخ تولد نامعتبر |
| `NotFound` | کارمندی با آیدی درخواستی وجود ندارد |
| `AlreadyExists` | کد ملی قبلاً برای کارمند دیگری ثبت شده است |
| `Internal` | خطای داخلی سرور (با `ILogger` لاگ می‌شود) |
| `Unavailable` | سرور در دسترس نیست — کلاینت باید با backoff تلاش مجدد کند |

## نحوه اجرا

### پیش‌نیاز
- .NET 8 SDK
- Visual Studio 2022 یا `dotnet CLI`

### سرور
```powershell
cd Employee.Server
dotnet run --launch-profile https
```
سرور روی `https://localhost:7009` اجرا می‌شه.

### کلاینت
ترمینال دوم:
```powershell
cd Employee.Client
dotnet run
```

### خروجی نمونه
```text
[Create] Id=1, Name=Mehran Mohammadi
[Get] Id=1, NationalCode=0499370899
[Update] Name=Mehran Updated
[GetAll] Count=1
[Delete] Success=True
[Error] NotFound - کارمند یافت نشد.
Done.
```

## منابع

- [gRPC چیست؟](https://grpc.io/docs/what-is-grpc/)
- [Protocol Buffers - راهنمای زبان](https://protobuf.dev/programming-guides/proto3/)
- [ASP.NET Core gRPC](https://learn.microsoft.com/en-us/aspnet/core/grpc/)
- [gRPC Status Codes](https://grpc.io/docs/guides/status-codes/)
