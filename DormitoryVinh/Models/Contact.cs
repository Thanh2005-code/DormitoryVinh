using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class Contact
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string Message { get; set; } = null!;

    public DateTime? CreatedDate { get; set; }

    public bool? IsRead { get; set; }
}
