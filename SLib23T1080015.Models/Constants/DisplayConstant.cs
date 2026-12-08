using static SLib23T1080015.Models.Constants.DatabaseConstant;
namespace SLib23T1080015.Models.Constants
{
    /// <summary>
    /// Các hằng nhãn hiển thị tiếng Việt tương ứng với các giá trị trong DatabaseConstant.
    /// Quy tắc đặt tên: TENBANG_TENCOT_GIATRI.
    /// </summary>
    public static class DisplayConstant
    {
        #region BookCopies.CopyCondition

        public const string BOOKCOPIES_COPYCONDITION_NEW = "Mới";
        public const string BOOKCOPIES_COPYCONDITION_GOOD = "Tốt";
        public const string BOOKCOPIES_COPYCONDITION_FAIR = "Trung bình";
        public const string BOOKCOPIES_COPYCONDITION_DAMAGED = "Hư hỏng";

        #endregion

        #region BookCopies.CopyStatus

        public const string BOOKCOPIES_COPYSTATUS_AVAILABLE = "Sẵn sàng cho mượn";
        public const string BOOKCOPIES_COPYSTATUS_ONLOAN = "Đang được mượn";
        public const string BOOKCOPIES_COPYSTATUS_RESERVED = "Đã đặt trước";
        public const string BOOKCOPIES_COPYSTATUS_LOST = "Đã mất";
        public const string BOOKCOPIES_COPYSTATUS_WITHDRAWN = "Ngừng lưu thông";

        #endregion

        #region Members.Gender

        public const string MEMBERS_GENDER_MALE = "Nam";
        public const string MEMBERS_GENDER_FEMALE = "Nữ";
        public const string MEMBERS_GENDER_OTHER = "Khác";

        #endregion

        #region Members.MemberStatus

        public const string MEMBERS_MEMBERSTATUS_ACTIVE = "Đang hoạt động";
        public const string MEMBERS_MEMBERSTATUS_SUSPENDED = "Tạm khóa";
        public const string MEMBERS_MEMBERSTATUS_EXPIRED = "Đã hết hạn";
        public const string MEMBERS_MEMBERSTATUS_CLOSED = "Đã đóng";

        #endregion

        #region Loans.LoanStatus

        public const string LOANS_LOANSTATUS_ACTIVE = "Đang mượn";
        public const string LOANS_LOANSTATUS_COMPLETED = "Hoàn tất";
        public const string LOANS_LOANSTATUS_CANCELLED = "Đã hủy";

        #endregion

        #region LoanItems.ItemStatus

        public const string LOANITEMS_ITEMSTATUS_BORROWED = "Đang mượn";
        public const string LOANITEMS_ITEMSTATUS_RETURNED = "Đã trả";
        public const string LOANITEMS_ITEMSTATUS_LOST = "Đã mất";

        #endregion

        #region LoanItems.ReturnCondition

        public const string LOANITEMS_RETURNCONDITION_NEW = "Mới";
        public const string LOANITEMS_RETURNCONDITION_GOOD = "Tốt";
        public const string LOANITEMS_RETURNCONDITION_FAIR = "Trung bình";
        public const string LOANITEMS_RETURNCONDITION_DAMAGED = "Hư hỏng";

        #endregion
    }

    /// <summary>
    /// Lớp tiện ích ánh xạ từ giá trị cơ sở dữ liệu (DatabaseConstant) sang nhãn tiếng Việt (DisplayConstant).
    /// </summary>
    public static class DisplayMapper
    {
        public static string ToCopyConditionText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYCONDITION_NEW, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYCONDITION_NEW;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYCONDITION_GOOD, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYCONDITION_GOOD;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYCONDITION_FAIR, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYCONDITION_FAIR;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYCONDITION_DAMAGED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYCONDITION_DAMAGED;

            return value ?? "—";
        }

        public static string ToCopyStatusText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYSTATUS_AVAILABLE, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYSTATUS_AVAILABLE;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYSTATUS_ONLOAN, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYSTATUS_ONLOAN;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYSTATUS_RESERVED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYSTATUS_RESERVED;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYSTATUS_LOST, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYSTATUS_LOST;
            if (string.Equals(value, DatabaseConstant.BOOKCOPIES_COPYSTATUS_WITHDRAWN, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.BOOKCOPIES_COPYSTATUS_WITHDRAWN;

            return value ?? "—";
        }

        public static string ToGenderText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.MEMBERS_GENDER_MALE, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_GENDER_MALE;
            if (string.Equals(value, DatabaseConstant.MEMBERS_GENDER_FEMALE, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_GENDER_FEMALE;
            if (string.Equals(value, DatabaseConstant.MEMBERS_GENDER_OTHER, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_GENDER_OTHER;

            return value ?? "—";
        }

        public static string ToMemberStatusText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_MEMBERSTATUS_ACTIVE;
            if (string.Equals(value, DatabaseConstant.MEMBERS_MEMBERSTATUS_SUSPENDED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_MEMBERSTATUS_SUSPENDED;
            if (string.Equals(value, DatabaseConstant.MEMBERS_MEMBERSTATUS_EXPIRED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_MEMBERSTATUS_EXPIRED;
            if (string.Equals(value, DatabaseConstant.MEMBERS_MEMBERSTATUS_CLOSED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.MEMBERS_MEMBERSTATUS_CLOSED;

            return value ?? "—";
        }

        public static string ToLoanStatusText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.LOANS_LOANSTATUS_ACTIVE, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANS_LOANSTATUS_ACTIVE;
            if (string.Equals(value, DatabaseConstant.LOANS_LOANSTATUS_COMPLETED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANS_LOANSTATUS_COMPLETED;
            if (string.Equals(value, DatabaseConstant.LOANS_LOANSTATUS_CANCELLED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANS_LOANSTATUS_CANCELLED;

            return value ?? "—";
        }

        public static string ToLoanItemStatusText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_ITEMSTATUS_BORROWED;
            if (string.Equals(value, DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_ITEMSTATUS_RETURNED;
            if (string.Equals(value, DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_ITEMSTATUS_LOST;

            return value ?? "—";
        }

        public static string ToReturnConditionText(string? value)
        {
            if (string.Equals(value, DatabaseConstant.LOANITEMS_RETURNCONDITION_NEW, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_RETURNCONDITION_NEW;
            if (string.Equals(value, DatabaseConstant.LOANITEMS_RETURNCONDITION_GOOD, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_RETURNCONDITION_GOOD;
            if (string.Equals(value, DatabaseConstant.LOANITEMS_RETURNCONDITION_FAIR, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_RETURNCONDITION_FAIR;
            if (string.Equals(value, DatabaseConstant.LOANITEMS_RETURNCONDITION_DAMAGED, StringComparison.OrdinalIgnoreCase))
                return DisplayConstant.LOANITEMS_RETURNCONDITION_DAMAGED;

            return value ?? "—";
        }
    }
}