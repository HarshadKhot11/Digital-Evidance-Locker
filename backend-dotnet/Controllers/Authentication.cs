using Microsoft.AspNetCore.Mvc;
using backend_dotnet.Models;
using backend_dotnet.Services;
using MongoDB.Driver;

namespace backend_dotnet.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly MongoDbService _context;
        private readonly JwtService _jwtService;
        private readonly AuditLogService _auditService;

        public AuthController(
            MongoDbService context,
            JwtService jwtService,
            AuditLogService auditService)
        {
            _context = context;
            _jwtService = jwtService;
            _auditService = auditService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] User user)
        {
            var existingUser = await _context.Users
                .Find(u => u.Email == user.Email)
                .FirstOrDefaultAsync();

            if (existingUser != null)
                return BadRequest(new { message = "User already exists" });

            await _context.Users.InsertOneAsync(user);

            return Ok(new { message = "User registered successfully" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto model)
        {
            var user = await _context.Users
                .Find(u => u.Email == model.Email)
                .FirstOrDefaultAsync();

            if (user == null || user.Password != model.Password)
                return Unauthorized(new { message = "Invalid email or password" });

            var token = _jwtService.GenerateToken(user);

            /* REQUIRED CHANGE → LOGIN AUDIT LOG */

            await _auditService.CreateLog(new AuditLog
            {
                UserId = user.Name,
                Action = "Login",
                Details = "User logged into system",
                Timestamp = DateTime.UtcNow
            });

            return Ok(new
            {
                token,
                user = new
                {
                    id = user.Id,
                    username = user.Name,
                    email = user.Email,
                    role = user.Role
                }
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await _auditService.CreateLog(new AuditLog
            {
                UserId = User.Identity?.Name ?? "User",
                Action = "Logout",
                Details = "User logged out",
                Timestamp = DateTime.UtcNow
            });

            return Ok(new { message = "Logged out successfully" });
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users.Find(_ => true).ToListAsync();

            var result = users.Select(u => new
            {
                id = u.Id,
                username = u.Name ?? "",
                email = u.Email ?? "",
                role = u.Role ?? ""
            });

            return Ok(result);
        }

        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto model)
        {
            var user = await _context.Users
                .Find(u => u.Id == model.UserId)
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound("User not found");

            if (user.Password != model.CurrentPassword)
                return BadRequest("Current password incorrect");

            var update = Builders<User>.Update
                .Set(u => u.Password, model.NewPassword);

            await _context.Users.UpdateOneAsync(
                u => u.Id == model.UserId,
                update
            );

            await _auditService.CreateLog(new AuditLog
            {
                UserId = user.Name,
                Action = "Change Password",
                Details = "User changed password",
                Timestamp = DateTime.UtcNow
            });

            return Ok(new { message = "Password changed successfully" });
        }

        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] User updatedUser)
        {
            var existingUser = await _context.Users
                .Find(u => u.Email == updatedUser.Email && u.Id != id)
                .FirstOrDefaultAsync();

            if (existingUser != null)
                return BadRequest(new { message = "Email already in use by another user" });

            var update = Builders<User>.Update
                .Set(u => u.Name, updatedUser.Name)
                .Set(u => u.FullName, updatedUser.FullName)
                .Set(u => u.Email, updatedUser.Email)
                .Set(u => u.Role, updatedUser.Role);

            var result = await _context.Users.UpdateOneAsync(
                u => u.Id == id,
                update
            );

            if (result.MatchedCount == 0)
                return NotFound(new { message = "User not found" });

            return Ok(new { message = "User updated successfully" });
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _context.Users
                .Find(u => u.Id == id)
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound("User not found");

            await _context.Users.DeleteOneAsync(
                u => u.Id == id
            );

            return Ok(new { message = "User deleted successfully" });
        }
    }
}