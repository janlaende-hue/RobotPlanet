using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using RobotPlanet.Core.Models;
using RobotPlanet.Core.Persistence;
using RobotPlanet.Services.Storage;
using RobotPlanet.Core.Interfaces;
using RobotPlanet.Commands;
using RobotPlanet.Services;
using RobotPlanet.Models;

namespace RobotPlanet.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly Repository<Robot> repository = new();
        private readonly RobotService robotService = new();
        private readonly SimulationViewModel simulationViewModel;

        public ObservableCollection<Robot> Robots { get; } = new();
        public ObservableCollection<Robot> DisplayedRobots { get; } = new();
        public ObservableCollection<string> Log { get; } = new();
        public ObservableCollection<string> GroupSummary { get; } = new();

        public ObservableCollection<string> Types { get; } = new();

        private string selectedType = "CleanerBot";
        public string SelectedType
        {
            get => selectedType;
            set { selectedType = value; OnPropertyChanged(nameof(SelectedType)); }
        }

        private string newRobotName = string.Empty;
        public string NewRobotName
        {
            get => newRobotName;
            set { newRobotName = value; OnPropertyChanged(nameof(NewRobotName)); }
        }

        private string filterText = string.Empty;
        public string FilterText
        {
            get => filterText;
            set { filterText = value; OnPropertyChanged(nameof(FilterText)); }
        }

        private Robot? selectedRobot;
        public Robot? SelectedRobot
        {
            get => selectedRobot;
            set { selectedRobot = value; OnPropertyChanged(nameof(SelectedRobot)); }
        }

        public ICommand AddCommand { get; }
        public ICommand RemoveCommand { get; }
        public ICommand PerformTaskCommand { get; }
        public ICommand CrazyCommand { get; }
        public ICommand ScanCommand { get; }
        public ICommand RepairCommand { get; }
        public ICommand ChargeCommand { get; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand SortCommand { get; }
        public ICommand GroupCommand { get; }
        public ICommand ChangeGroupCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand LoadCommand { get; }

        private IWorldStorage worldStorage = new JsonWorldStorage();

        public ObservableCollection<string> StorageTypes { get; } = new() { "JSON", "XML", "LocalDB" };

        private string selectedStorageType = "JSON";
        public string SelectedStorageType
        {
            get => selectedStorageType;
            set
            {
                selectedStorageType = value;
                worldStorage = StorageFactory.Create(value);
                OnPropertyChanged(nameof(SelectedStorageType));
            }
        }

        private string newGroupName = string.Empty;
        public string NewGroupName
        {
            get => newGroupName;
            set { newGroupName = value; OnPropertyChanged(nameof(NewGroupName)); }
        }

        // Simulation properties
        public ObservableCollection<Robot> AvailableRobots => Robots;
        public ObservableCollection<SimulationResult> SimulationResults => simulationViewModel.SimulationResults;

        public Robot? SimulationRobot1
        {
            get => simulationViewModel.SimulationRobot1;
            set { simulationViewModel.SimulationRobot1 = value; OnPropertyChanged(nameof(SimulationRobot1)); }
        }

        public Robot? SimulationRobot2
        {
            get => simulationViewModel.SimulationRobot2;
            set { simulationViewModel.SimulationRobot2 = value; OnPropertyChanged(nameof(SimulationRobot2)); }
        }

        public Robot? SimulationRobot3
        {
            get => simulationViewModel.SimulationRobot3;
            set { simulationViewModel.SimulationRobot3 = value; OnPropertyChanged(nameof(SimulationRobot3)); }
        }

        public string SimulationWorkloadInput
        {
            get => simulationViewModel.SimulationWorkloadInput;
            set { simulationViewModel.SimulationWorkloadInput = value; OnPropertyChanged(nameof(SimulationWorkloadInput)); }
        }

        public ICommand RunSequentialCommand => simulationViewModel.RunSequentialCommand;
        public ICommand RunParallelCommand => simulationViewModel.RunParallelCommand;
        public ICommand SimulationCancelCommand => simulationViewModel.SimulationCancelCommand;

        public MainViewModel()
        {
            simulationViewModel = new SimulationViewModel(Robots, msg => Log.Add(msg));

            foreach (var type in robotService.GetAvailableRobotTypes())
                Types.Add(type);

            AddCommand = new RelayCommand(_ => AddRobot(), _ => !string.IsNullOrWhiteSpace(NewRobotName));
            RemoveCommand = new RelayCommand(_ => RemoveRobot(), _ => SelectedRobot != null);
            PerformTaskCommand = new RelayCommand(_ => PerformTask(), _ => SelectedRobot != null);
            CrazyCommand = new RelayCommand(_ => CrazyAction(), _ => SelectedRobot != null);
            ScanCommand = new RelayCommand(_ => Scan(), _ => SelectedRobot != null);
            RepairCommand = new RelayCommand(_ => Repair(), _ => SelectedRobot != null);
            ChargeCommand = new RelayCommand(_ => Charge(), _ => SelectedRobot != null);
            ApplyFilterCommand = new RelayCommand(_ => ApplyFilter());
            SortCommand = new RelayCommand(_ => ApplySort());
            GroupCommand = new RelayCommand(_ => ApplyGroup());
            ChangeGroupCommand = new RelayCommand(_ => ChangeGroup(), _ => SelectedRobot != null && !string.IsNullOrWhiteSpace(NewGroupName));
            SaveCommand = new RelayCommand(async _ => await SaveWorld());
            LoadCommand = new RelayCommand(async _ => await LoadWorld());

            repository.Added += r =>
            {
                Robots.Add(r);
                if (MatchesFilter(r)) DisplayedRobots.Add(r);
                Log.Add($"{r.Name} added to Robo planet!");
            };
            repository.Removed += r =>
            {
                Robots.Remove(r);
                DisplayedRobots.Remove(r);
                Log.Add($"{r.Name} removed from Robo planet!");
            };
            repository.CrazyActionPerformed += (actor, message) =>
            {
                Log.Add($"{actor.Name} did crazy action: {message}");
                OnPropertyChanged(nameof(SelectedRobot));
            };
            repository.ReactionOccurred += (reactor, message) =>
            {
                Log.Add($"{reactor.Name}: {message}");
                OnPropertyChanged(nameof(SelectedRobot));
            };

            Log.Add("Robot Planet is ready. Add robots to get started!");
        }
        public MainViewModel(IWorldStorage storage) : this()
        {
            worldStorage = storage;

            if (storage is XmlWorldStorage)
                selectedStorageType = "XML";
            else if (storage is SqlWorldStorage)
                selectedStorageType = "LocalDB";
            else
                selectedStorageType = "JSON";

            Log.Add("Storage chosen at startup: " + storage.GetType().Name);
        }

        private void ChangeGroup()
        {
            if (SelectedRobot == null) return;
            SelectedRobot.Group = NewGroupName.Trim();
            Log.Add($"{SelectedRobot.Name} is now in group {SelectedRobot.Group}");
            NewGroupName = string.Empty;
            OnPropertyChanged(nameof(SelectedRobot));
        }

        private string? GetFilePath(bool save)
        {
            if (SelectedStorageType == "LocalDB")
                return "database";

            string filter = SelectedStorageType == "XML" ? "XML file (*.xml)|*.xml" : "JSON file (*.json)|*.json";

            if (save)
            {
                SaveFileDialog dialog = new SaveFileDialog();
                dialog.Filter = filter;
                dialog.FileName = SelectedStorageType == "XML" ? "world.xml" : "world.json";
                return dialog.ShowDialog() == true ? dialog.FileName : null;
            }
            else
            {
                OpenFileDialog dialog = new OpenFileDialog();
                dialog.Filter = filter + "|All files (*.*)|*.*";
                return dialog.ShowDialog() == true ? dialog.FileName : null;
            }
        }

        private async Task SaveWorld()
        {
            string? path = GetFilePath(true);
            if (path == null) return;

            WorldDto world = new WorldDto();

            foreach (Robot r in repository.GetAll())
            {
                world.Robots.Add(new RobotDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    RobotType = r.GetType().Name,
                    Battery = r.Battery,
                    Group = r.Group
                });
            }

            try
            {
                await worldStorage.SaveAsync(world, path);
                Log.Add($"World saved ({SelectedStorageType}): {path}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Saving failed: " + ex.Message, "Error");
            }
        }

        private async Task LoadWorld()
        {
            string? path = GetFilePath(false);
            if (path == null) return;

            try
            {
                WorldDto world = await worldStorage.LoadAsync(path);

                if (world == null || world.Robots == null)
                    throw new Exception("File does not contain a world.");

                List<Robot> newRobots = new List<Robot>();

                foreach (RobotDto dto in world.Robots)
                {
                    if (dto.Battery < 0 || dto.Battery > 100)
                        throw new Exception($"Robot {dto.Name} has wrong battery value ({dto.Battery}).");

                    if (string.IsNullOrWhiteSpace(dto.Group))
                        throw new Exception($"Robot {dto.Name} has no group.");

                    if (newRobots.Any(x => x.Id == dto.Id))
                        throw new Exception($"Robot id {dto.Id} is used twice.");

                    Robot robot = robotService.CreateRobot(dto.RobotType, dto.Name, dto.Battery);
                    robot.Id = dto.Id;
                    robot.Group = dto.Group;
                    newRobots.Add(robot);
                }

                repository.Clear();
                Robots.Clear();
                DisplayedRobots.Clear();
                GroupSummary.Clear();
                SelectedRobot = null;

                foreach (Robot robot in newRobots)
                {
                    repository.AddWithoutReactions(robot);
                    Robots.Add(robot);
                    DisplayedRobots.Add(robot);
                }

                Log.Add($"World loaded ({SelectedStorageType}): {path}, {newRobots.Count} robots");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Loading failed: " + ex.Message + "\nThe old world was kept.", "Error");
                Log.Add("Loading failed, old world was kept.");
            }
        }

        private bool MatchesFilter(Robot r)
        {
            if (string.IsNullOrWhiteSpace(FilterText))
                return true;
            return r.Name.IndexOf(FilterText, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void AddRobot()
        {
            Robot robot = robotService.CreateRobot(SelectedType, NewRobotName.Trim(), 100);
            repository.Add(robot);
            NewRobotName = string.Empty;
        }

        private void RemoveRobot()
        {
            if (SelectedRobot == null) return;
            var toRemove = SelectedRobot;
            repository.Remove(toRemove);
            SelectedRobot = null;
        }

        private void PerformTask()
        {
            if (SelectedRobot == null) return;
            Log.Add(SelectedRobot.Work());
            OnPropertyChanged(nameof(SelectedRobot));
        }

        private void CrazyAction()
        {
            if (SelectedRobot == null) return;
            var msg = SelectedRobot.CrazyAction();
            repository.TriggerCrazyAction(SelectedRobot, msg);
        }

        private void Scan()
        {
            if (SelectedRobot == null) return;
            if (SelectedRobot is IScan s)
                Log.Add(s.Scan());
            else
                Log.Add($"{SelectedRobot.Name} cannot scan.");
        }

        private void Repair()
        {
            if (SelectedRobot == null) return;
            if (SelectedRobot is IRepair r)
                Log.Add(r.Repair());
            else
                Log.Add($"{SelectedRobot.Name} cannot repair.");
        }

        private void Charge()
        {
            if (SelectedRobot == null) return;
            if (SelectedRobot is Ichargeable c)
                Log.Add(c.Charge(20));
            else
                Log.Add($"{SelectedRobot.Name} cannot be charged.");

            OnPropertyChanged(nameof(SelectedRobot));
        }

        private void ApplyFilter()
        {
            DisplayedRobots.Clear();
            foreach (var r in Robots.Where(r => MatchesFilter(r)))
                DisplayedRobots.Add(r);
        }

        private void ApplySort()
        {
            var sorted = DisplayedRobots.OrderByDescending(r => r.Battery).ToList();
            DisplayedRobots.Clear();
            foreach (var r in sorted) DisplayedRobots.Add(r);
        }

        private void ApplyGroup()
        {
            GroupSummary.Clear();
            var groups = Robots.GroupBy(r => r.GetType().Name)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count);

            foreach (var g in groups)
                GroupSummary.Add($"{g.Type}: {g.Count}");
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}