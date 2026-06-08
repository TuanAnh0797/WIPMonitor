using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WIPMonitor.Database;
using WIPMonitor.Models.Database;

namespace WIPMonitor.Service;

/// <summary>
/// Đăng ký Singleton. Vì AppDbContext là Scoped nên service tự mở scope khi cần DB
/// (tránh captive dependency khi được inject vào các singleton như MainWindowViewModel).
/// </summary>
public class AuthorizationService
{
    private readonly IServiceProvider _provider;
    private readonly UserSession _session;

    public AuthorizationService(IServiceProvider provider, UserSession session)
    {
        _provider = provider;
        _session = session;
    }

    public async Task<bool> LoginAsync(string userId, string password, bool useRemember)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await db.Users.FirstOrDefaultAsync(u =>
            u.UserID == userId && u.PassWord == password);

        if (user == null) return false;

        _session.CurrentUser = user;

        if (useRemember)
        {
            db.RememberUser.RemoveRange(db.RememberUser.ToList());
            await db.RememberUser.AddAsync(new RememberUser
            {
                UserID = user.UserID,
                PassWord = user.PassWord
            });
            await db.SaveChangesAsync();
        }
        return true;
    }

    public void Logout()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _session.CurrentUser = null;
        db.RememberUser.RemoveRange(db.RememberUser.ToList());
        db.SaveChanges();
    }

    public bool HasRole(params string[] roles)
    {
        var current = _session.CurrentUser;
        if (current == null) return false;
        return roles.Contains(current.Role);
    }
}
