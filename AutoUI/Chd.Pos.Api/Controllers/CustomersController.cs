using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Chd.Pos.Api.Data;
using Chd.Pos.Core.Entities;
using Chd.Pos.Core.DTOs;

namespace Chd.Pos.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly PosDbContext _context;

    public CustomersController(PosDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerDto>>> GetAll()
    {
        var customers = await _context.Customers
            .Where(c => !c.IsDeleted)
            .AsNoTracking()
            .ToListAsync();

        return Ok(customers.Select(c => (CustomerDto)c).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id)
    {
        var customer = await _context.Customers.FindAsync(id);

        if (customer == null || customer.IsDeleted)
            return NotFound();

        CustomerDto dto = customer;
        return Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(CustomerDto dto)
    {
        try
        {
            Customer customer = dto;
            customer.Id = 0;
            customer.CreatedAt = DateTime.UtcNow;
            customer.IsDeleted = false;

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            dto.Id = customer.Id;
            return CreatedAtAction(nameof(GetById), new { id = customer.Id }, dto);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Müşteri oluşturulamadı", error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, CustomerDto dto)
    {
        var customer = await _context.Customers.FindAsync(id);
        if (customer == null || customer.IsDeleted)
            return NotFound();

        Customer incoming = dto;
        var createdAt = customer.CreatedAt;
        _context.Entry(customer).CurrentValues.SetValues(incoming);
        customer.Id = id;
        customer.CreatedAt = createdAt;
        customer.IsDeleted = false;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _context.Customers.FindAsync(id);
        if (customer == null || customer.IsDeleted)
            return NotFound();

        customer.IsDeleted = true;
        customer.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
