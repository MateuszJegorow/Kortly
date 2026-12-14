using Kortly.Models;

namespace Kortly.ViewModels;

public class ScheduleViewModel
{
    public DateTime Date { get; set; }
    public List<Service> Services { get; set; } = [];
}
