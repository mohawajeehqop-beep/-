using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InsureFlex.Data;
using InsureFlex.Core.Models;
using Newtonsoft.Json.Linq;

namespace InsureFlex.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly InsureFlexDbContext _context;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(InsureFlexDbContext context, ILogger<ProductsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// الحصول على قائمة المنتجات التأمينية
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? insuranceBranch = null,
        [FromQuery] string? insuranceType = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var query = _context.InsuranceProducts.AsQueryable();

            if (!string.IsNullOrEmpty(insuranceBranch))
                query = query.Where(p => p.InsuranceBranch == insuranceBranch);

            if (!string.IsNullOrEmpty(insuranceType))
                query = query.Where(p => p.InsuranceType == insuranceType);

            query = query.Where(p => p.Status == "Active");

            var totalCount = await query.CountAsync();
            var products = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                success = true,
                data = products,
                pagination = new
                {
                    pageNumber,
                    pageSize,
                    totalCount,
                    totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في استرجاع المنتجات");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// الحصول على تفاصيل منتج مع Schema الديناميكي
    /// </summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductById(int id)
    {
        try
        {
            var product = await _context.InsuranceProducts.FindAsync(id);
            if (product == null)
                return NotFound(new { success = false, message = "المنتج غير موجود" });

            var schema = product.DynamicFormSchema != null 
                ? JObject.Parse(product.DynamicFormSchema) 
                : null;

            return Ok(new
            {
                success = true,
                data = new
                {
                    product.ProductID,
                    product.ProductCode,
                    product.ProductName,
                    product.InsuranceBranch,
                    product.InsuranceType,
                    product.SubType,
                    product.IsGroup,
                    product.BasePremiumRate,
                    product.Description,
                    dynamicSchema = schema,
                    product.CreatedDate,
                    product.Status
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في استرجاع المنتج {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// إنشاء منتج تأميني جديد (Admin فقط)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.ProductCode) || string.IsNullOrEmpty(request.ProductName))
                return BadRequest(new { success = false, message = "البيانات المطلوبة ناقصة" });

            if (_context.InsuranceProducts.Any(p => p.ProductCode == request.ProductCode))
                return BadRequest(new { success = false, message = "رمز المنتج موجود بالفعل" });

            var product = new InsuranceProduct
            {
                ProductCode = request.ProductCode,
                ProductName = request.ProductName,
                InsuranceBranch = request.InsuranceBranch,
                InsuranceType = request.InsuranceType,
                SubType = request.SubType,
                IsGroup = request.IsGroup,
                BasePremiumRate = request.BasePremiumRate,
                Description = request.Description,
                DynamicFormSchema = request.DynamicFormSchema?.ToString(),
                Status = "Active",
                CreatedDate = DateTime.UtcNow
            };

            _context.InsuranceProducts.Add(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم إنشاء منتج جديد: {product.ProductCode}");

            return CreatedAtAction(nameof(GetProductById), new { id = product.ProductID }, new
            {
                success = true,
                message = "تم إنشاء المنتج بنجاح",
                data = product
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في إنشاء المنتج");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// تحديث منتج تأميني (Admin فقط)
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] UpdateProductRequest request)
    {
        try
        {
            var product = await _context.InsuranceProducts.FindAsync(id);
            if (product == null)
                return NotFound(new { success = false, message = "المنتج غير موجود" });

            if (!string.IsNullOrEmpty(request.ProductName))
                product.ProductName = request.ProductName;

            if (!string.IsNullOrEmpty(request.Description))
                product.Description = request.Description;

            if (request.BasePremiumRate.HasValue)
                product.BasePremiumRate = request.BasePremiumRate.Value;

            if (request.DynamicFormSchema != null)
                product.DynamicFormSchema = request.DynamicFormSchema.ToString();

            if (!string.IsNullOrEmpty(request.Status))
                product.Status = request.Status;

            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم تحديث المنتج: {product.ProductCode}");

            return Ok(new
            {
                success = true,
                message = "تم تحديث المنتج بنجاح",
                data = product
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في تحديث المنتج {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// حذف منتج تأميني (Admin فقط)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        try
        {
            var product = await _context.InsuranceProducts.FindAsync(id);
            if (product == null)
                return NotFound(new { success = false, message = "المنتج غير موجود" });

            _context.InsuranceProducts.Remove(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"تم حذف المنتج: {product.ProductCode}");

            return Ok(new { success = true, message = "تم حذف المنتج بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"خطأ في حذف المنتج {id}");
            return StatusCode(500, new { success = false, message = "خطأ في الخادم" });
        }
    }

    /// <summary>
    /// الحصول على فروع التأمين المتاحة
    /// </summary>
    [HttpGet("branches/list")]
    [AllowAnonymous]
    public IActionResult GetInsuranceBranches()
    {
        var branches = new[]
        {
            new { value = "General", label = "تأمين عام" },
            new { value = "Health", label = "تأمين صحي" },
            new { value = "Life", label = "تأمين الحياة" },
            new { value = "Specialty", label = "تأمينات متخصصة" }
        };

        return Ok(new { success = true, data = branches });
    }

    /// <summary>
    /// الحصول على أنواع التأمين حسب الفرع
    /// </summary>
    [HttpGet("types/{branch}")]
    [AllowAnonymous]
    public IActionResult GetInsuranceTypesByBranch(string branch)
    {
        var types = branch switch
        {
            "General" => new[] 
            { 
                new { value = "Motor", label = "تأمين المركبات" },
                new { value = "Property", label = "تأمين الممتلكات" },
                new { value = "Engineering", label = "التأمين الهندسي" },
                new { value = "Marine", label = "التأمين البحري" },
                new { value = "Liability", label = "تأمين المسؤوليات" },
                new { value = "PersonalAccident", label = "الحوادث الشخصية" }
            },
            "Health" => new[] 
            { 
                new { value = "Medical", label = "التأمين الطبي" },
                new { value = "GroupHealth", label = "التأمين الصحي الجماعي" }
            },
            "Life" => new[] 
            { 
                new { value = "TermLife", label = "تأمين الحياة المؤقت" },
                new { value = "WholeLife", label = "تأمين الحياة الشامل" },
                new { value = "Endowment", label = "تأمين الادخار" }
            },
            "Specialty" => new[] 
            { 
                new { value = "Travel", label = "تأمين السفر" },
                new { value = "Bond", label = "تأمين الضمان والائتمان" }
            },
            _ => Array.Empty<dynamic>()
        };

        return Ok(new { success = true, data = types });
    }
}

public class CreateProductRequest
{
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? InsuranceBranch { get; set; }
    public string? InsuranceType { get; set; }
    public string? SubType { get; set; }
    public bool IsGroup { get; set; }
    public decimal BasePremiumRate { get; set; }
    public string? Description { get; set; }
    public JObject? DynamicFormSchema { get; set; }
}

public class UpdateProductRequest
{
    public string? ProductName { get; set; }
    public string? Description { get; set; }
    public decimal? BasePremiumRate { get; set; }
    public JObject? DynamicFormSchema { get; set; }
    public string? Status { get; set; }
}
