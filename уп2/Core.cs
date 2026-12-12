using уп2;

namespace уп2
{
    public static class Core
    {
        // Замените ToyStoreDBEntities1 на имя вашего контекста из EDMX
        public static DemoStroyEntities Context = new DemoStroyEntities();

        public static Users CurrentUser { get; set; }

        public static bool IsAdmin()
        {
            return CurrentUser != null && CurrentUser.IDRoles == 1;
        }
    }
}