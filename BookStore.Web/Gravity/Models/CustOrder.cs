using System;
using System.Collections.Generic;

namespace BookStore.Web.Gravity.Models;

public partial class CustOrder
{
    public int OrderId { get; set; }

    public DateTime? OrderDate { get; set; }

    public int? CustomerId { get; set; }

    public int? ShippingMethodId { get; set; }

    public int? DestAddressId { get; set; }

    public virtual ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();
}
