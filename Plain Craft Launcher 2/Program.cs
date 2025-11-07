using System;
using System.Windows.Input;

namespace PCL
{

    static class Program
    {

        /// <summary>
    /// Program startup point
    /// </summary>
        [STAThread]
        public static void Main()
        {
            Console.WriteLine("Welcome to Plain Craft Launcher 2 Community Edition!");
            // Preloading tasks
            ApplicationService.Loading = new Func<object>(() =>
    {
        var app = new PCL.Application();
        app.InitializeComponent();
        return app;
    });
            MainWindowService.Loading = new Func<object>(() =>
    {
        var form = new PCL.FormMain();
        form.InitializeComponent();
        return form;
    });
            // From dotnet/wpf #2393: fix tablet devices broken on .NET Core 3.0+
            // ReSharper disable once UnusedVariable
            var vbSucks = Tablet.TabletDevices;
            // Start lifecycle
            Lifecycle.OnInitialize();
        }

    }
}