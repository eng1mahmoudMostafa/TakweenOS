# TakweenOS - نظام إدارة المؤسسات المتكامل (ERP) v7.0

## المتطلبات
- .NET 8.0 SDK (أو .NET 9.0 / 10.0)
- SQLite مدمج تلقائياً (يعمل مباشرة بدون إعداد سيرفر قواعد بيانات خارجي، ويمكن تغييره إلى SQL Server بسهولة من `appsettings.json`).

## طريقة التشغيل
```bash
cd src/EnterpriseErp.Api
dotnet run
```
ثم افتح المتصفح على: `http://localhost:5112`

## بيانات الدخول الافتراضية
- **Username:** `admin`
- **Password:** `admin123`
