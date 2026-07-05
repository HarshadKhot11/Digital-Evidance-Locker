using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using backend_dotnet.Models;

namespace backend_dotnet.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] 
    public class CaseController : ControllerBase
    {
        private readonly IMongoCollection<Case> _cases;

        public CaseController(IMongoDatabase database)
        {
            _cases = database.GetCollection<Case>("Cases");
        }

        // ✅ NEW: GET api/case   (needed for Angular)
        [HttpGet]
        public async Task<IActionResult> GetCases()
        {
            var cases = await _cases.Find(_ => true).ToListAsync();
            return Ok(cases);
        }

        // Existing
        [HttpGet("all")]
        public async Task<IActionResult> GetAll()
        {
            var cases = await _cases.Find(_ => true).ToListAsync();
            return Ok(cases);
        }

        // ✅ GET: api/case/search/CASE001
        [HttpGet("case/{caseNumber}")]
        public async Task<IActionResult> GetCaseByNumber(string caseNumber)
        {
            var caseData = await _cases
                .Find(c => c.CaseNumber.ToLower() == caseNumber.ToLower())
                .FirstOrDefaultAsync();

            if (caseData == null)
                return NotFound(new { message = "Case not found" });

            return Ok(caseData);
        }

        // ✅ GET: api/case/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var caseData = await _cases
                .Find(c => c.Id == id)
                .FirstOrDefaultAsync();

            if (caseData == null)
                return NotFound(new { message = "Case not found" });

            return Ok(caseData);
        }

        // ✅ NEW: POST api/case   (needed for Angular)
        [HttpPost]
        public async Task<IActionResult> CreateCase([FromBody] Case newCase)
        {
            await _cases.InsertOneAsync(newCase);
            return Ok(newCase);
        }

        // Existing
        [HttpPost("add")]
        public async Task<IActionResult> AddCase([FromBody] Case newCase)
        {
            if (string.IsNullOrEmpty(newCase.CaseNumber))
                return BadRequest(new { message = "Case Number is required" });

            var existingCase = await _cases
                .Find(c => c.CaseNumber == newCase.CaseNumber)
                .FirstOrDefaultAsync();

            if (existingCase != null)
                return Conflict(new { message = "Case Number already exists" });

            await _cases.InsertOneAsync(newCase);

            return CreatedAtAction(nameof(GetById), new { id = newCase.Id }, newCase);
        }

        // Existing
        [HttpPut("update/{id}")]
        public async Task<IActionResult> UpdateCase(string id, [FromBody] Case updatedCase)
        {
            var result = await _cases.ReplaceOneAsync(
                c => c.Id == id,
                updatedCase
            );

            if (result.MatchedCount == 0)
                return NotFound(new { message = "Case not found" });

            return Ok(new { message = "Case updated successfully" });
        }

       

        // Existing
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> DeleteCase(string id)
        {
            var result = await _cases.DeleteOneAsync(c => c.Id == id);

            if (result.DeletedCount == 0)
                return NotFound(new { message = "Case not found" });

            return Ok(new { message = "Case deleted successfully" });
        }

        
// DELETE api/case/{id}  --> matches Angular
[HttpDelete("{id}")]
public async Task<IActionResult> Delete(string id)
{
    var result = await _cases.DeleteOneAsync(c => c.Id == id);
    if (result.DeletedCount == 0)
        return NotFound(new { message = "Case not found" });
    return Ok(new { message = "Case deleted successfully" });
}
}
}