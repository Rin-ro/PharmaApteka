using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Apteka
{
    public partial class CartPage : Page
    {
        private readonly ApiService _api = App.Api;
        public ObservableCollection<dynamic> CartItems { get; } = new();

        public CartPage()
        {
            InitializeComponent();
            DataContext = this;
            LoadCart();
        }

        private async void LoadCart()
        {
            if (App.CurrentUser == null) return;

            var items = await _api.GetCartAsync(App.CurrentUser.Id);
            CartItems.Clear();

            foreach (var item in items)
            {
                dynamic row = new ExpandoObject();
                var dict = (IDictionary<string, object>)row;

                // Копируем свойства из ответа сервера
                foreach (var prop in ((IDictionary<string, object>)item))
                {
                    dict[prop.Key] = prop.Value;
                }

                // Добавляем вычисляемое поле "Сумма"
                decimal price = Convert.ToDecimal(item.GetType().GetProperty("Price")?.GetValue(item) ?? 0);
                int qty = Convert.ToInt32(item.GetType().GetProperty("Quantity")?.GetValue(item) ?? 0);
                row.Total = price * qty;

                CartItems.Add(row);
            }
            cartDataTable.ItemsSource = CartItems;
        }

        private async void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            if (cartDataTable.SelectedItem == null) return;
            dynamic item = cartDataTable.SelectedItem;

            var result = MessageBox.Show($"Удалить \"{item.MedicineName}\" из корзины?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes && App.CurrentUser != null)
            {
                await _api.RemoveFromCartAsync(App.CurrentUser.Id, item.MedicineId);
                LoadCart();
            }
        }

        private async void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null) return;

            var result = MessageBox.Show("Очистить всю корзину?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                await _api.ClearCartAsync(App.CurrentUser.Id);
                LoadCart();
            }
        }
    }
}
