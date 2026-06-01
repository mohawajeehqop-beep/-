# 🏗️ معمارية نظام InsureFlex

## 1. الطبقات (Layers)

### Presentation Layer
- Web UI (React 18 + Ant Design)
- Mobile App (React Native)
- API Documentation (Swagger)

### Application Layer
- Controllers (API Endpoints)
- Services (Business Logic)
- Middleware (Authentication, Audit)

### Data Layer
- Entity Framework Core ORM
- SQL Server Database
- Repository Pattern

## 2. الخدمات الأساسية

### PremiumCalculationService
```csharp
CalculatePremium(
    decimal basePremiumRate,
    decimal sumInsured,
    string occupationRiskDegree,
    Dictionary<string, object> addOnCovers
) → PremiumCalculationResult
```

### ReinsuranceCessionService
```csharp
CreateCessions(
    int policyId,
    string insuranceBranch,
    decimal policyAmount
) → List<PolicyReinsuranceCession>
```

### UnderwritingService
```csharp
EvaluatePolicy(
    Policy policy
) → UnderwritingDecision
```

### AuditMiddleware
```csharp
LogAction(
    User user,
    string action,
    string tableName,
    object recordId,
    object oldValues,
    object newValues
)
```

## 3. نموذج البيانات

### الكيانات الرئيسية
1. **Customers**: العملاء (أفراد/شركات)
2. **InsuranceProducts**: المنتجات التأمينية
3. **Policies**: الوثائق والعقود
4. **Claims**: المطالبات
5. **Transactions**: الحركات المالية
6. **ReinsuranceTreaties**: اتفاقيات إعادة التأمين

## 4. سير العمليات الرئيسية

### إصدار وثيقة جديدة
```
1. استقبال الطلب مع customerId, productId, dynamicData
2. التحقق من الـ Schema
3. حساب القسط
4. فحص الاكتتاب (UnderwritingService)
5. إنشاء سجلات إعادة التأمين (ReinsuranceCessionService)
6. حفظ الوثيقة والمعاملات المالية
7. إرسال إشعار للعميل/الوسيط
```

### تقديم مطالبة
```
1. استقبال طلب مطالبة مع رقم الوثيقة
2. التحقق من سريان التغطية
3. حفظ المطالبة برقم مرجعي
4. إخطار المسوي والمعاينة
5. تقييم المستندات المرفوعة
6. الموافقة أو الرفض
7. تحويل للمحاسبة للصرف
```

## 5. الأمان والالتزام

- **JWT Authentication**: التحقق من الهوية والأدوار
- **Role-Based Access Control**: Underwriter, Agent, ClaimsManager, Accountant, Admin
- **Audit Logging**: تسجيل جميع التغييرات
- **Data Encryption**: تشفير المعاملات الحساسة
- **HTTPS Only**: جميع الاتصالات مشفرة
