using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Enums.User;

namespace SafeDrive.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        [HttpGet]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> GetAllUsers()
            =>throw new NotImplementedException();


        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserById(int id)
            => throw new NotImplementedException();


        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddUser()
            => throw new NotImplementedException();


        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> ChangeUserStatus(int id,[FromBody] ChangeUserStatusDto request)
            =>throw new NotImplementedException();
        

        [HttpPatch("{id}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> ChangeUserRole(int id,[FromBody] ChangeUserRoleDto request)
        =>    throw new NotImplementedException();
        





        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id) 
            => throw new NotImplementedException();



        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> EditProfile()
            => throw new NotImplementedException();



    }
}
