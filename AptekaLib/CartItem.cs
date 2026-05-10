using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AptekaLib
{
    public class CartItem
    {
        public int Id { get; set; }           // item_id
        public int UserId { get; set; }       // user_id
        public int MedicineId { get; set; }   // medicine_id
        public int Quantity { get; set; }     // quantity
        public DateTime AddedDate { get; set; } = DateTime.Now; // added_date
    }
}