using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class ContactMessage
{
    public int MessageId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Subject { get; set; }

    public string MessageDetail { get; set; } = null!;

    public DateTime? CreatedDate { get; set; }

    public bool? IsRead { get; set; }
}
