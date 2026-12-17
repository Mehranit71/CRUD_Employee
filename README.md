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
