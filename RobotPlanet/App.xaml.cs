using System.Configuration;
using System.Data;
using System.Windows;
using RobotPlanet.Core.Persistence;
using RobotPlanet.Services.Storage;
using RobotPlanet.ViewModels;

namespace RobotPlanet
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            IWorldStorage storage = StorageFactory.Create("JSON");

            MainWindow window = new MainWindow();

            window.DataContext = new MainViewModel(storage);

            window.Show();
        }
    }

}
