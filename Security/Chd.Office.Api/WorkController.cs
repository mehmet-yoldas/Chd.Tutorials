using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api")]
public class WorkController : ControllerBase
{
    [Authorize(Roles = "Orders")]
    [HttpGet("orders")]
    public IActionResult Orders() => Ok(OfficeWork.List("orders"));

    [Authorize(Roles = "Orders")]
    [HttpPost("orders")]
    public IActionResult AddOrder([FromBody] WorkBody body) => Ok(OfficeWork.Add("orders", body));

    [Authorize(Roles = "Orders")]
    [HttpPut("orders/{id:int}")]
    public IActionResult SaveOrder(int id, [FromBody] WorkBody body) => Saved(OfficeWork.Save("orders", id, body));

    [Authorize(Roles = "Orders")]
    [HttpDelete("orders/{id:int}")]
    public IActionResult DeleteOrder(int id) => OfficeWork.Delete("orders", id) ? Ok() : NotFound();

    [Authorize(Roles = "Payroll")]
    [HttpGet("payroll")]
    public IActionResult Payroll() => Ok(OfficeWork.List("payroll"));

    [Authorize(Roles = "Payroll")]
    [HttpPost("payroll")]
    public IActionResult AddPayroll([FromBody] WorkBody body) => Ok(OfficeWork.Add("payroll", body));

    [Authorize(Roles = "Payroll")]
    [HttpPut("payroll/{id:int}")]
    public IActionResult SavePayroll(int id, [FromBody] WorkBody body) => Saved(OfficeWork.Save("payroll", id, body));

    [Authorize(Roles = "Payroll")]
    [HttpDelete("payroll/{id:int}")]
    public IActionResult DeletePayroll(int id) => OfficeWork.Delete("payroll", id) ? Ok() : NotFound();

    [Authorize(Roles = "Supplies")]
    [HttpGet("supplies")]
    public IActionResult Supplies() => Ok(OfficeWork.List("supplies"));

    [Authorize(Roles = "Supplies")]
    [HttpPost("supplies")]
    public IActionResult AddSupply([FromBody] WorkBody body) => Ok(OfficeWork.Add("supplies", body));

    [Authorize(Roles = "Supplies")]
    [HttpPut("supplies/{id:int}")]
    public IActionResult SaveSupply(int id, [FromBody] WorkBody body) => Saved(OfficeWork.Save("supplies", id, body));

    [Authorize(Roles = "Supplies")]
    [HttpDelete("supplies/{id:int}")]
    public IActionResult DeleteSupply(int id) => OfficeWork.Delete("supplies", id) ? Ok() : NotFound();

    [Authorize(Roles = "Notices,Reader")]
    [HttpGet("notices")]
    public IActionResult Notices() => Ok(OfficeWork.List("notices"));

    [Authorize(Roles = "Notices")]
    [HttpPost("notices")]
    public IActionResult AddNotice([FromBody] WorkBody body) => Ok(OfficeWork.Add("notices", body));

    [Authorize(Roles = "Notices")]
    [HttpPut("notices/{id:int}")]
    public IActionResult SaveNotice(int id, [FromBody] WorkBody body) => Saved(OfficeWork.Save("notices", id, body));

    [Authorize(Roles = "Notices")]
    [HttpDelete("notices/{id:int}")]
    public IActionResult DeleteNotice(int id) => OfficeWork.Delete("notices", id) ? Ok() : NotFound();

    private IActionResult Saved(WorkItem? item) => item == null ? NotFound() : Ok(item);
}
