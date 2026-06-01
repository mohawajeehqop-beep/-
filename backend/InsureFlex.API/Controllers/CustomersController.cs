using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InsureFlex.Data;
using InsureFlex.Core.Models;

namespace InsureFlex.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly InsureFlexDbContext _context;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(InsureFlexDbContext context, ILogger<CustomersController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// الحصول على قائمة العملاء
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,Agent,Underwriter")]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] char? customerType = null,
        [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var query = _context.Customers.Include(c => c.Contacts).AsQueryable();

            if (customerType.HasValue)
                query = query.Where(c => c.CustomerType == customerType);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(c => c.Status == status);

            var totalCount = await query.CountAsync();
            var customers = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                success = true,
                data = customers,
                pagination = new { pageNumber, pageSize, totalCount, totalPages = (int)Math.Ceiling(totalCount / (double)pageSize) }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في استرجاع العملاء");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// الحصول على تفاصيل عميل محدد مع الوثائق والمستفيدين
    /// </summary>
    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Agent,Underwriter,ClaimsManager")]
    public async Task<IActionResult> GetCustomerById(int id)
    {
        try
        {
            var customer = await _context.Customers
                .Include(c => c.Contacts)
                .Include(c => c.Beneficiaries)
                .Include(c => c.Occupation)
                .FirstOrDefaultAsync(c => c.CustomerID == id);

            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            var policies = await _context.Policies
                .Where(p => p.CustomerID == id)
                .Select(p => new { p.PolicyID, p.PolicyNumber, p.Status, p.StartDate, p.EndDate })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    customer,
                    policies
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في استرجاع العميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// إنشاء عميل جديد (فرد أو شركة)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest request)
    {
        try
        {
            if (request.CustomerType != 'I' && request.CustomerType != 'C')
                return BadRequest(new { success = false, message = "نوع العميل غير صحيح" });

            if (string.IsNullOrEmpty(request.FullName) && string.IsNullOrEmpty(request.CompanyName))
                return BadRequest(new { success = false, message = "الاسم مطلوب" });

            if (!string.IsNullOrEmpty(request.IDNumber) && 
                _context.Customers.Any(c => c.IDNumber == request.IDNumber))
                return BadRequest(new { success = false, message = "رقم الهوية موجود بالفعل" });

            var customer = new Customer
            {
                CustomerType = request.CustomerType,
                FullName = request.FullName,
                CompanyName = request.CompanyName,
                IDNumber = request.IDNumber,
                DateOfBirth = request.DateOfBirth,
                OccupationID = request.OccupationID,
                MaritalStatus = request.MaritalStatus,
                IBAN = request.IBAN,
                Status = "Active",
                CreatedDate = DateTime.UtcNow
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            // إضافة جهات الاتصال
            if (request.Contacts != null && request.Contacts.Any())
            {
                foreach (var contact in request.Contacts)
                {
                    var customerContact = new CustomerContact
                    {
                        CustomerID = customer.CustomerID,
                        Phone = contact.Phone,
                        Email = contact.Email,
                        ContactType = contact.ContactType,
                        IsPrimary = contact.IsPrimary
                    };
                    _context.CustomerContacts.Add(customerContact);
                }
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation($"تم إنشاء عميل جديد: {customer.CustomerID}");

            return CreatedAtAction(nameof(GetCustomerById), new { id = customer.CustomerID }, new
            {
                success = true,
                message = "تم إنشاء العميل بنجاح",
                data = customer
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في إنشاء العميل");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// تحديث بيانات العميل
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> UpdateCustomer(int id, [FromBody] UpdateCustomerRequest request)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            if (!string.IsNullOrEmpty(request.FullName))
                customer.FullName = request.FullName;

            if (!string.IsNullOrEmpty(request.CompanyName))
                customer.CompanyName = request.CompanyName;

            if (!string.IsNullOrEmpty(request.MaritalStatus))
                customer.MaritalStatus = request.MaritalStatus;

            if (!string.IsNullOrEmpty(request.IBAN))
                customer.IBAN = request.IBAN;

            if (request.OccupationID.HasValue)
                customer.OccupationID = request.OccupationID;

            if (!string.IsNullOrEmpty(request.Status))
                customer.Status = request.Status;

            customer.ModifiedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم تحديث العميل: {customer.CustomerID}");

            return Ok(new { success = true, message = "تم تحديث العميل بنجاح", data = customer });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في تحديث العميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// إضافة جهة اتصال للعميل
    /// </summary>
    [HttpPost("{id}/contacts")]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> AddCustomerContact(int id, [FromBody] AddContactRequest request)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            var contact = new CustomerContact
            {
                CustomerID = id,
                Phone = request.Phone,
                Email = request.Email,
                ContactType = request.ContactType,
                IsPrimary = request.IsPrimary
            };

            _context.CustomerContacts.Add(contact);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم إضافة جهة اتصال للعميل: {id}");

            return Ok(new { success = true, message = "تم إضافة جهة الاتصال بنجاح", data = contact });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في إضافة جهة اتصال للعميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// الحصول على جهات اتصال العميل
    /// </summary>
    [HttpGet("{id}/contacts")]
    public async Task<IActionResult> GetCustomerContacts(int id)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            var contacts = await _context.CustomerContacts
                .Where(c => c.CustomerID == id)
                .ToListAsync();

            return Ok(new { success = true, data = contacts });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في استرجاع جهات الاتصال للعميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// إضافة مستفيد للعميل
    /// </summary>
    [HttpPost("{id}/beneficiaries")]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> AddBeneficiary(int id, [FromBody] AddBeneficiaryRequest request)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            var beneficiary = new Beneficiary
            {
                CustomerID = id,
                FullName = request.FullName,
                Relation = request.Relation,
                Percentage = request.Percentage,
                IDNumber = request.IDNumber,
                BankAccount = request.BankAccount
            };

            _context.Beneficiaries.Add(beneficiary);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم إضافة مستفيد للعميل: {id}");

            return Ok(new { success = true, message = "تم إضافة المستفيد بنجاح", data = beneficiary });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في إضافة مستفيد للعميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// الحصول على مستفيدي العميل
    /// </summary>
    [HttpGet("{id}/beneficiaries")]
    public async Task<IActionResult> GetCustomerBeneficiaries(int id)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            var beneficiaries = await _context.Beneficiaries
                .Where(b => b.CustomerID == id)
                .ToListAsync();

            return Ok(new { success = true, data = beneficiaries });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في استرجاع المستفيدين للعميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// حذف عميل (Admin فقط)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCustomer(int id)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound(new { success = false, message = "العميل غير موجود" });

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم حذف العميل: {id}");

            return Ok(new { success = true, message = "تم حذف العميل بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في حذف العميل {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }
}

public class CreateCustomerRequest
{
    public char CustomerType { get; set; }
    public string? FullName { get; set; }
    public string? CompanyName { get; set; }
    public string? IDNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public int? OccupationID { get; set; }
    public string? MaritalStatus { get; set; }
    public string? IBAN { get; set; }
    public List<ContactInfo>? Contacts { get; set; }
}

public class UpdateCustomerRequest
{
    public string? FullName { get; set; }
    public string? CompanyName { get; set; }
    public string? MaritalStatus { get; set; }
    public string? IBAN { get; set; }
    public int? OccupationID { get; set; }
    public string? Status { get; set; }
}

public class ContactInfo
{
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ContactType { get; set; }
    public bool IsPrimary { get; set; }
}

public class AddContactRequest
{
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ContactType { get; set; }
    public bool IsPrimary { get; set; }
}

public class AddBeneficiaryRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? Relation { get; set; }
    public decimal Percentage { get; set; }
    public string? IDNumber { get; set; }
    public string? BankAccount { get; set; }
}
