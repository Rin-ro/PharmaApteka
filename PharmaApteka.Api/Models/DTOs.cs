namespace PharmaApteka.Api.Models
{
    // DTO для авторизации
    public class LoginRequest
    {
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    // DTO для ответа при авторизации
    public class LoginResponse
    {
        public int UserId { get; set; }
        public string Token { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }

    // DTO для создания заказа
    public class CreateOrderRequest
    {
        public int UserId { get; set; }
        public string PaymentMethod { get; set; } = "Наличные";
        public string DeliveryMethod { get; set; } = "Самовывоз";
        public DateTime? DeliveryDate { get; set; }
        public TimeSpan? DeliveryTime { get; set; }
        public List<OrderItemRequest> Items { get; set; } = new();
    }

    // DTO для позиции заказа
    public class OrderItemRequest
    {
        public int MedicineId { get; set; }
        public int Quantity { get; set; }
    }

    // DTO для обновления пользователя
    public class UpdateUserRequest
    {
        public string? FIO { get; set; }
        public string? EmailOrPhone { get; set; }
        public string? Password { get; set; }
    }

    // DTO для расчёта заказа
    public class CalculateOrderRequest
    {
        public List<OrderItemRequest> Items { get; set; } = new();
        public int? UserId { get; set; }
    }

    public class CalculateOrderResponse
    {
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
    }
    public class AddToCartRequest { 
        public int UserId { get; set; } 
        public int MedicineId { get; set; } 
        public int Quantity { get; set; } = 1; 
    }
    public class UpdateCartRequest { 
        public int UserId { get; set; } 
        public int MedicineId { get; set; } 
        public int Quantity { get; set; } 
    }
    public class UserLoginRequest
    {
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class UserRegisterRequest
    {
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string EmailOrPhone { get; set; } = string.Empty;
        public string FIO { get; set; } = string.Empty;
    }
}