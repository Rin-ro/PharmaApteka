using AptekaLib;
using System;
using System.Collections.Generic;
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
using System.Windows.Shapes;

namespace Apteka
{
    /// <summary>
    /// Логика взаимодействия для CartAddPage.xaml
    /// </summary>
    public partial class CartAddPage : Window
    {
        private readonly ApiService _api = App.Api;
        public CartItem NewCartItem { get; private set; }

        public CartAddPage  ()
        {
            InitializeComponent();
        }

        // Конструктор с предзаполнением (если открыли из карточки товара)
        public CartAddPage(Medicine medicine) : this()
        {
            MedicineIdTB.Text = medicine.Id.ToString();
            MedicineNameTB.Text = medicine.Name;
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Вы не авторизованы", "Ошибка");
                return;
            }

            if (!int.TryParse(MedicineIdTB.Text, out int medicineId) || medicineId <= 0)
            {
                MessageBox.Show("Введите корректный ID лекарства", "Ошибка");
                return;
            }

            if (!int.TryParse(QuantityTB.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество", "Ошибка");
                return;
            }

            try
            {
                var success = await _api.AddToCartAsync(App.CurrentUser.Id, medicineId, quantity);
                if (success)
                {
                    NewCartItem = new CartItem
                    {
                        UserId = App.CurrentUser.Id,
                        MedicineId = medicineId,
                        Quantity = quantity
                    };
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при добавлении в корзину", "Ошибка");
                }
            }
            catch
            {
                MessageBox.Show("Не удалось подключиться к серверу", "Ошибка сети");
            }
        }

        private void RegBtn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
