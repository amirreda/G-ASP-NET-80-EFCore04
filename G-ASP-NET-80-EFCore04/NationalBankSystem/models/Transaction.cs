using System.ComponentModel.DataAnnotations;

namespace NationalBankSystem.Models
{
    public class Transaction
    {
        [Key]
        public string TransactionNumber { get; set; } = null!;
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
        public string TransactionType { get; set; } = null!;

        public string AccountNumber { get; set; } = null!;
        public Account Account { get; set; } = null!;
    }
}