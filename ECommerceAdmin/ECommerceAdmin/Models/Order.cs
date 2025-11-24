using System;
using System.Collections.Generic;

namespace ECommerceAdmin.Models
{
    public class Order
    {
        public int OrderID { get; set; }
        public int AccountID { get; set; }
        public Account? Account { get; set; } 
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; }

        public ICollection<OrderDetail>? OrderDetails { get; set; }
    }
}
