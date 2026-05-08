using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class InvoiceDetail
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public string ItemName { get; set; } = null!;

    public int? Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal? SubTotal { get; set; }

    public virtual Invoice Invoice { get; set; } = null!;
}
