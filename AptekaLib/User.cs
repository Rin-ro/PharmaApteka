using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AptekaLib
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string EmailOrPhone { get; set; }
        public string FIO { get; set; }
        public DateTime DateOfCreate { get; set; } = DateTime.Now;
        public User(string login, string passwordHash, string emailOrPhone, string fio, DateTime dateOfCreate)
        {
            Login = login;
            PasswordHash = passwordHash;
            EmailOrPhone = emailOrPhone;
            FIO = fio;
            DateOfCreate = dateOfCreate;
        }
        public User() { }
    }
}
