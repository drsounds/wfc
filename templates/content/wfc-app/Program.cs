namespace WfcApp1
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();
            new App().Run();
        }
    }
}
