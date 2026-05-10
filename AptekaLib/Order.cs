using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AptekaLib
{
    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
        public string DeliveryMethod { get; set; }
        public decimal Sum { get; set; }
        public DateTime DateOfOrder { get; set; }
        public DateTime DateOfDelivery { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public Order(string status, User user, string paymentMethod, string deliveryMethod, decimal sum, DateTime dateOfOrder, DateTime dateOfDelivery)
        {
            UserId = user.Id;
            Status = status;
            PaymentMethod = paymentMethod;
            DeliveryMethod = deliveryMethod;
            Sum = sum;   
            DateOfOrder = dateOfOrder;
            DateOfDelivery = dateOfDelivery;
        }
        public Order() { }
    }
}
