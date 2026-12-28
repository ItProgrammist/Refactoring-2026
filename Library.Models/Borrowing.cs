namespace Library.Models
{
    public class Borrowing
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public int ItemCopyId { get; set; }
        public DateTime BorrowedDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnedDate { get; set; }
        public BorrowedStatus BorrowedStatus { get; set; }

        public ApplicationUser ApplicationUser { get; set; }
        public ItemCopy ItemCopy { get; set; }

        public ICollection<Fine> Fines { get; set; }

        public bool IsOverdue(DateTime currentDate) => currentDate > DueDate;

        public int GetDaysLate(DateTime currentDate) =>
            IsOverdue(currentDate) ? (currentDate - DueDate).Days : 0;

        public void CompleteReturn(DateTime returnedAt)
        {
            ReturnedDate = returnedAt;
            BorrowedStatus = IsOverdue(returnedAt) ? BorrowedStatus.Overdue : BorrowedStatus.Returned;

            if (ItemCopy != null)
            {
                ItemCopy.Available = true;
            }
        }
    }

    public enum BorrowedStatus
    {
        Returned, Overdue, Lost, Borrowed
    }
}