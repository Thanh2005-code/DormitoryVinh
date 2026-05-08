using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class Invoice
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string BillingMonth { get; set; } = null!;

    public int OldElectricIndex { get; set; }

    public int NewElectricIndex { get; set; }

    public decimal ElectricPrice { get; set; }

    public int OldWaterIndex { get; set; }

    public int NewWaterIndex { get; set; }

    public decimal WaterPrice { get; set; }

    public decimal RoomFee { get; set; }

    public decimal ServiceFee { get; set; }

    public decimal TotalAmount { get; set; }

    public bool Status { get; set; }

    public int? CreatedBy { get; set; }

    public DateTime CreatedDate { get; set; }

    public string? Note { get; set; }

    public virtual Account? CreatedByNavigation { get; set; }

    public virtual ICollection<InvoiceDetail> InvoiceDetails { get; set; } = new List<InvoiceDetail>();

    public virtual Room Room { get; set; } = null!;
}
