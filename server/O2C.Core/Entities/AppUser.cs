using O2C.Core.Enums;

namespace O2C.Core.Entities;

public class AppUser
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool IsLocked { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // nav
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
