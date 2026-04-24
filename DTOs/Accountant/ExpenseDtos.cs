namespace bareeq_test.DTOs
{
    namespace YourProject.DTOs
    {
       
        public class ExpenseReadDto
        {
            public int Id { get; set; }
            public string CategoryName { get; set; }
            public string? VehiclePlate { get; set; }
            public decimal Amount { get; set; }
            public DateTime Date { get; set; }
            public string? Statement { get; set; }
        }

        
        public class ExpenseCreateUpdateDto
        {
            public int CategoryId { get; set; }
            public int? VehicleId { get; set; }
            public decimal Amount { get; set; }
            public DateTime Date { get; set; }
            public string? Statement { get; set; }
        }

       
        public class LookupDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        namespace bareeq_test.DTOs
        {
            public class CategoryCreateDto
            {
                public string CategoryName { get; set; } = null!;
            }
        }
    }
}
