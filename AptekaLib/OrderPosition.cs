using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AptekaLib
{
    public class OrderPosition
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int MedicineId { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public OrderPosition(Order order, Medicine medicine, decimal unitPrice, int quantity)
        {
            OrderId = order.Id;
            MedicineId = medicine.Id;
            UnitPrice = unitPrice;
            Quantity = quantity;
        }
        public OrderPosition() { }
    }
}
