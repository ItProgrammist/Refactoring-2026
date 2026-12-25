using System.ComponentModel.DataAnnotations;

namespace Library.Models
{
    public class Fine
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int BorrowingId { get; set; }
        [Required]
        public decimal Amount { get; set; }
        [Required]
        public PaymentStatus PaymentStatus { get; set; }
        [Required]
        [DataType(DataType.Date)]
        public DateTime IssuedDate { get; set; }
        public bool IsPaid
        {
            get => PaymentStatus == PaymentStatus.Completed;
            set => PaymentStatus = value ? PaymentStatus.Completed : PaymentStatus.Pending;
        }
        [DataType(DataType.Date)]
        public DateTime? PaidDate { get; set; }

        public Borrowing Borrowing { get; set; }

        public static Fine CreateOverdue(int borrowingId, int daysLate, decimal dailyRate, DateTime issuedDate)
        {
            if (daysLate <= 0)
                throw new ArgumentOutOfRangeException(nameof(daysLate), "Days late must be positive.");

            return new Fine
            {
                BorrowingId = borrowingId,
                Amount = daysLate * dailyRate,
                IssuedDate = issuedDate,
                PaymentStatus = PaymentStatus.Pending,
                IsPaid = false
            };
        }

        public void MarkAsPaid(DateTime paidDate)
        {
            IsPaid = true;
            PaidDate = paidDate;
            PaymentStatus = PaymentStatus.Completed;
        }
    }

    public enum PaymentStatus
    {
        Overdue, Completed, Pending
    }
}