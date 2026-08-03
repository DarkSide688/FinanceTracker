using System;

namespace FinanceTracker.Models
{
    public class Income
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public bool IsRegular { get; set; }
        public string Category { get; set; }
        public string UserId { get; set; }
        public string CreatedBy { get; set; }
        public DateTime Date { get; set; }

        public Income() { }

        public Income(int id, string name, decimal amount, bool isRegular, string category, User author)
        {
            Id = id;
            Name = name;
            Amount = amount;
            IsRegular = isRegular;
            Category = category;
            UserId = author?.Id;
            CreatedBy = author?.UserName;
            Date = DateTime.Now;
        }
    }
}