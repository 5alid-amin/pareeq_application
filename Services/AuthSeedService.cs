using System;
using System.Linq;
using bareeq.Models;
using bareeq.Models.Managerial;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace bareeq.Services
{
    /// <summary>
    /// Development environment service responsible for seeding test users for all functional roles.
    /// It ensures deterministic login credentials ("Password123!") exist for testing purposes.
    /// If seeded test accounts exist but are misconfigured or manually altered, it repairs them automatically.
    /// </summary>
    public static class AuthSeedService
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());
            
            var rolesToSeed = new[]
            {
                new { Email = "manager@bareeq.com", Name = "Test Manager", Role = 0 },
                new { Email = "accountant@bareeq.com", Name = "Test Accountant", Role = 1 },
                new { Email = "representative@bareeq.com", Name = "Test Representative", Role = 2 },
                new { Email = "warehouse@bareeq.com", Name = "Test Warehouse Manager", Role = 3 }
            };

            // Determine the standard password hash utilized universally by all seeded test accounts
            var passwordHash = BCrypt.Net.BCrypt.HashPassword("Password123!");

            foreach (var seedUser in rolesToSeed)
            {
                var existingUser = context.Users.FirstOrDefault(u => u.Email == seedUser.Email);
                
                // 1. If the seeded test user does not exist at all, create an entirely new active record
                if (existingUser == null)
                {
                    context.Users.Add(new User
                    {
                        Email = seedUser.Email,
                        FullName = seedUser.Name,
                        PasswordHash = passwordHash,
                        Role = seedUser.Role,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    // 2. If the user already exists, securely verify if any internal integrity updates are required to repair them
                    bool needsUpdate = false;
                    
                    if (existingUser.Role != seedUser.Role)
                    {
                        existingUser.Role = seedUser.Role;
                        needsUpdate = true;
                    }
                    
                    if (!existingUser.IsActive)
                    {
                        existingUser.IsActive = true;
                        needsUpdate = true;
                    }
                    
                    bool updateHash = false;
                    if (string.IsNullOrEmpty(existingUser.PasswordHash) || !existingUser.PasswordHash.StartsWith("$2"))
                    {
                        updateHash = true;
                    }
                    else
                    {
                        try
                        {
                            if (!BCrypt.Net.BCrypt.Verify("Password123!", existingUser.PasswordHash))
                            {
                                updateHash = true;
                            }
                        }
                        catch
                        {
                            updateHash = true;
                        }
                    }

                    if (updateHash)
                    {
                        existingUser.PasswordHash = passwordHash;
                        needsUpdate = true;
                    }

                    if (needsUpdate)
                    {
                        context.Users.Update(existingUser);
                    }
                }
            }

            context.SaveChanges();
        }
    }
}
