using System;

namespace FinanceTracker.Models
{
    public class EncryptedTransactionDto
    {
        public string UserId { get; set; }
        public string EncryptedData { get; set; }
        public string Iv { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}