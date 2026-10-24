namespace SLib23T1080015.Models.Constants
{
    /// <summary>
    /// Các hằng giá trị dùng trong cơ sở dữ liệu (các cột có ràng buộc CHECK chỉ nhận một tập giá trị cố định).
    /// Quy tắc đặt tên: TENBANG_TENCOT_GIATRI.
    /// </summary>
    public static class DatabaseConstant
    {
        #region BookCopies.CopyCondition

        /// <summary>
        /// Mới, chưa qua sử dụng. Giá trị thuộc BookCopies.CopyCondition: "New".
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_NEW = "New";

        /// <summary>
        /// Tốt. Giá trị thuộc BookCopies.CopyCondition: "Good".
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_GOOD = "Good";

        /// <summary>
        /// Trung bình, có dấu hiệu đã sử dụng. Giá trị thuộc BookCopies.CopyCondition: "Fair".
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_FAIR = "Fair";

        /// <summary>
        /// Hư hỏng. Giá trị thuộc BookCopies.CopyCondition: "Damaged".
        /// </summary>
        public const string BOOKCOPIES_COPYCONDITION_DAMAGED = "Damaged";

        #endregion

        #region BookCopies.CopyStatus

        /// <summary>
        /// Sẵn sàng cho mượn. Giá trị thuộc BookCopies.CopyStatus: "Available".
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_AVAILABLE = "Available";

        /// <summary>
        /// Đang được mượn. Giá trị thuộc BookCopies.CopyStatus: "OnLoan".
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_ONLOAN = "OnLoan";

        /// <summary>
        /// Đã được đặt trước. Giá trị thuộc BookCopies.CopyStatus: "Reserved".
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_RESERVED = "Reserved";

        /// <summary>
        /// Đã mất. Giá trị thuộc BookCopies.CopyStatus: "Lost".
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_LOST = "Lost";

        /// <summary>
        /// Đã rút khỏi lưu thông (thanh lý, hư hỏng không dùng được). Giá trị thuộc BookCopies.CopyStatus: "Withdrawn".
        /// </summary>
        public const string BOOKCOPIES_COPYSTATUS_WITHDRAWN = "Withdrawn";

        #endregion

        #region Members.Gender

        /// <summary>
        /// Nam. Giá trị thuộc Members.Gender: "Male".
        /// </summary>
        public const string MEMBERS_GENDER_MALE = "Male";

        /// <summary>
        /// Nữ. Giá trị thuộc Members.Gender: "Female".
        /// </summary>
        public const string MEMBERS_GENDER_FEMALE = "Female";

        /// <summary>
        /// Khác. Giá trị thuộc Members.Gender: "Other".
        /// </summary>
        public const string MEMBERS_GENDER_OTHER = "Other";

        #endregion

        #region Members.MemberStatus

        /// <summary>
        /// Thẻ đang hoạt động, được phép mượn sách. Giá trị thuộc Members.MemberStatus: "Active".
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_ACTIVE = "Active";

        /// <summary>
        /// Thẻ bị tạm khóa. Giá trị thuộc Members.MemberStatus: "Suspended".
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_SUSPENDED = "Suspended";

        /// <summary>
        /// Thẻ đã hết hạn. Giá trị thuộc Members.MemberStatus: "Expired".
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_EXPIRED = "Expired";

        /// <summary>
        /// Thẻ đã đóng. Giá trị thuộc Members.MemberStatus: "Closed".
        /// </summary>
        public const string MEMBERS_MEMBERSTATUS_CLOSED = "Closed";

        #endregion

        #region Loans.LoanStatus

        /// <summary>
        /// Phiếu đang hiệu lực, còn sách chưa trả. Giá trị thuộc Loans.LoanStatus: "Active".
        /// </summary>
        public const string LOANS_LOANSTATUS_ACTIVE = "Active";

        /// <summary>
        /// Phiếu đã hoàn tất, mọi sách đã trả hoặc ghi nhận mất. Giá trị thuộc Loans.LoanStatus: "Completed".
        /// </summary>
        public const string LOANS_LOANSTATUS_COMPLETED = "Completed";

        /// <summary>
        /// Phiếu đã bị hủy. Giá trị thuộc Loans.LoanStatus: "Cancelled".
        /// </summary>
        public const string LOANS_LOANSTATUS_CANCELLED = "Cancelled";

        #endregion

        #region LoanItems.ItemStatus

        /// <summary>
        /// Đang mượn, chưa trả. Giá trị thuộc LoanItems.ItemStatus: "Borrowed".
        /// </summary>
        public const string LOANITEMS_ITEMSTATUS_BORROWED = "Borrowed";

        /// <summary>
        /// Đã trả. Giá trị thuộc LoanItems.ItemStatus: "Returned".
        /// </summary>
        public const string LOANITEMS_ITEMSTATUS_RETURNED = "Returned";

        /// <summary>
        /// Đã mất, ghi nhận mất sách. Giá trị thuộc LoanItems.ItemStatus: "Lost".
        /// </summary>
        public const string LOANITEMS_ITEMSTATUS_LOST = "Lost";

        #endregion

        #region LoanItems.ReturnCondition

        /// <summary>
        /// Mới. Giá trị thuộc LoanItems.ReturnCondition: "New".
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_NEW = "New";

        /// <summary>
        /// Tốt. Giá trị thuộc LoanItems.ReturnCondition: "Good".
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_GOOD = "Good";

        /// <summary>
        /// Trung bình. Giá trị thuộc LoanItems.ReturnCondition: "Fair".
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_FAIR = "Fair";

        /// <summary>
        /// Hư hỏng. Giá trị thuộc LoanItems.ReturnCondition: "Damaged".
        /// </summary>
        public const string LOANITEMS_RETURNCONDITION_DAMAGED = "Damaged";

        #endregion
    }
}
