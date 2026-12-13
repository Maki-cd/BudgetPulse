using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class BudgetPulseContext(DbContextOptions<BudgetPulseContext> options) : IdentityDbContext<BudgetPulse.Data.ApplicationUser>(options)
{
}
