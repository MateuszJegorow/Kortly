using Microsoft.AspNetCore.Identity;

namespace Kortly.Models;

public class AppUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public List<Reservation> Reservations { get; set; } = [];
}
