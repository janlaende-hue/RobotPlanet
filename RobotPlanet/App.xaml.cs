using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RobotPlanet.Core.Persistence;
using RobotPlanet.Services.Storage;
using RobotPlanet.Services.Storage.EfCore;
using RobotPlanet.ViewModels;

namespace RobotPlanet
{
    public partial class App : Application
    {
        private ServiceProvider? services;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool useAdoNet = e.Args.Any(a => a.Equals("--ado", StringComparison.OrdinalIgnoreCase));

            ServiceCollection collection = new ServiceCollection();
            collection.AddDbContextFactory<RobotPlanetDbContext>(o => o.UseSqlServer(RobotPlanetDbContext.ConnectionString));

            if (useAdoNet)
                collection.AddSingleton<IWorldStorage, SqlWorldStorage>();
            else
                collection.AddSingleton<IWorldStorage, EfWorldStorage>();

            collection.AddSingleton<IStorageFactory, StorageFactory>();
            collection.AddSingleton<MainViewModel>();
            collection.AddSingleton<MainWindow>();

            services = collection.BuildServiceProvider();

            try
            {
                var factory = services.GetRequiredService<IDbContextFactory<RobotPlanetDbContext>>();
                await using RobotPlanetDbContext db = await factory.CreateDbContextAsync();
                await db.Database.MigrateAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database could not be prepared: " + ex.Message + "\nJSON and XML still work.", "LocalDB");
            }

            MainWindow window = services.GetRequiredService<MainWindow>();
            window.DataContext = services.GetRequiredService<MainViewModel>();
            window.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            services?.Dispose();
            base.OnExit(e);
        }
    }
}