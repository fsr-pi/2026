namespace MVC_SimpleCRUD_Layered.Web;

public static class Constants
{
    public static class TempDataKeys
    {
        public const string ToastMessage = "ToastMessage";
        public const string ToastVariant = "ToastVariant";
        public const string ToastTitle = "ToastTitle";
    }

    public static class ToastVariants
    {
        public const string Success = "success";
        public const string Danger = "danger";
    }

    public static class ToastTitles
    {
        public const string Notification = "Notification";
        public const string Error = "Error";
    }

    public static class ViewDataKeys
    {
        public const string PagingInfo = "PagingInfo";
    }

    public static class ValidationMessages
    {
        public const string EmailOrContactPhoneRequired = "Email or contact phone is required.";
    }
}
