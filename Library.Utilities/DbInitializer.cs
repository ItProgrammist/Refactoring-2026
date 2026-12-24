using Library.Models;
using Library.Repositories;
using Library.Utilities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Utilities
{
    public class DbInitializer : IDbInitializer
    {
        private UserManager<ApplicationUser> _userManager;
        private RoleManager<IdentityRole> _roleManager;
        private ApplicationDbContext _context;

        public DbInitializer(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        public void Initialize()
        {
            ApplyPendingMigrations();

            if (!_roleManager.RoleExistsAsync(WebSiteRoles.WebSite_Admin).GetAwaiter().GetResult())
            {
                SeedRoles();
                SeedDefaultAdmin();
            }
        }

        private void ApplyPendingMigrations()
        {
            if (_context.Database.GetPendingMigrations().Any())
            {
                _context.Database.Migrate();
            }
        }

        private void SeedRoles()
        {
            string[] roles =
            {
                WebSiteRoles.WebSite_Admin,
                WebSiteRoles.WebSite_Member,
                WebSiteRoles.WebSite_Librarian,
                WebSiteRoles.WebSite_Staff
            };

            foreach (var role in roles)
            {
                _roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }
        }

        private void SeedDefaultAdmin()
        {
            const string adminEmail = "adminuser@gmail.com";

            _userManager.CreateAsync(new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Admin User",
                UserCode = "LIB-ADM-0001",
            }, "Admin@123").GetAwaiter().GetResult();

            var appUser = _context.ApplicationUsers.FirstOrDefault(x => x.Email == adminEmail);
            if (appUser != null)
            {
                _userManager.AddToRoleAsync(appUser, WebSiteRoles.WebSite_Admin).GetAwaiter().GetResult();
            }
        }

    }
}
