using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Chd.Pos.Api.Data;
using Chd.Pos.Core.DTOs;
using Chd.Pos.Core.Entities;

namespace Chd.Pos.Api.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController : ControllerBase
{
    private readonly PosDbContext _context;

    public SuppliersController(PosDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SupplierDto>>> GetAll()
    {
        var suppliers = await _context.Set<Supplier>()
            .Where(s => !s.IsDeleted)
            .AsNoTracking()
            .ToListAsync();

        return Ok(suppliers.Select(s => (SupplierDto)s).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SupplierDto>> GetById(int id)
    {
        var supplier = await _context.Set<Supplier>()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

        if (supplier == null)
            return NotFound();

        SupplierDto dto = supplier;
        return Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> Create([FromBody] SupplierDto dto)
    {
        try
        {
            Supplier supplier = dto;
            supplier.Id = 0;
            supplier.CreatedAt = DateTime.UtcNow;
            supplier.IsDeleted = false;

            _context.Set<Supplier>().Add(supplier);
            await _context.SaveChangesAsync();

            dto.Id = supplier.Id;
            return CreatedAtAction(nameof(GetById), new { id = supplier.Id }, dto);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Tedarikçi oluşturulamadı", error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] SupplierDto dto)
    {
        try
        {
            var supplier = await _context.Set<Supplier>()
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (supplier == null)
                return NotFound();

            Supplier incoming = dto;
            var createdAt = supplier.CreatedAt;
            _context.Entry(supplier).CurrentValues.SetValues(incoming);
            supplier.Id = id;
            supplier.CreatedAt = createdAt;
            supplier.IsDeleted = false;
            supplier.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Tedarikçi güncellenemedi", error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var supplier = await _context.Set<Supplier>()
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (supplier == null)
                return NotFound();

            supplier.IsDeleted = true;
            supplier.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Tedarikçi silinemedi", error = ex.Message });
        }
    }
}
