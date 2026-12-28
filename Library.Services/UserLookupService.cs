using Library.Models;
using Library.Utilities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Library.Services
{
    public class UserLookupService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserLookupService(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public List<SelectListItem> BuildRoleList()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Value = WebSiteRoles.WebSite_Admin, Text = "Admin" },
                new SelectListItem { Value = WebSiteRoles.WebSite_Staff, Text = "Staff" },
                new SelectListItem { Value = WebSiteRoles.WebSite_Member, Text = "Member" }
            };
        }

        public async Task<IEnumerable<SelectListItem>> GetAllMembersAsSelectListAsync()
        {
            var users = await _userManager.GetUsersInRoleAsync("Member");

            return users.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FullName} {u.UserCode} "
            }).ToList();
        }
    }
}