using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AptekaLib
{
    public class Medicine
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Fabricator { get; set; }
        public decimal Price { get; set; }
        public int ExpirationDate { get; set; }
        public string FormOfRelease { get; set; }
        public int TheRestOfTheLayout { get; set; }
        public bool Prescription { get; set; }
        public Medicine(Category category, string name, string description, 
            string fabricator, decimal price, int expirationDate, string formOfRelease, int theRestOfTheLayout, bool prescription) {
            CategoryId = category.Id;
            Name = name;
            Description = description;
            Fabricator = fabricator;
            Price = price;
            ExpirationDate = expirationDate;
            FormOfRelease = formOfRelease;
            TheRestOfTheLayout = theRestOfTheLayout;
            Prescription = prescription;
        }
        public Medicine() { }
    }
}
