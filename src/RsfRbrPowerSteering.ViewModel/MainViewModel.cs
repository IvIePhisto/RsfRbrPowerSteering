using RsfRbrPowerSteering.Model;
using RsfRbrPowerSteering.Model.Calculation;
using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.Settings;
using RsfRbrPowerSteering.ViewModel.Commands;
using RsfRbrPowerSteering.ViewModel.Interfaces;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;

namespace RsfRbrPowerSteering.ViewModel;

public class MainViewModel : NotifyPropertyChangedBase
{
    internal const int FallbackPrimaryTemplateWeightKg = 500;
    internal const int FallbackSecondaryTemplateWeightKg = 1000;

    private PersonalData _personalData = new();
    private readonly IMessageService _messageService;
    private IReadOnlyDictionary<int, CarInfo>? _carInfos;
    private int _lockToLockRotationMinimum = 0;
    private int _lockToLockRotationMaximum = 0;
    private bool _isExclusiveCommandRunning;
    private bool _isInformationVisible = true;
    private bool _isReCalcuationEnabled = false;
    private bool _hasKnownPersonalCars;
    private CarViewModel? _targetCar;
    private int _shutdownHandled;
    private int _settingsInitializationCompleted;


    public MainViewModel(
        ICommandManager commandManager,
        IMessageService messageService)
    {
        _messageService = messageService;
        Commands = new ViewModelCommands(
            commandManager,
            messageService,
            this);
        Cars.Add(DefaultCar);
        Adjustments = new AdjustmentsViewModel(this);
        PrimaryTemplate = new CarTemplateViewModel(this);
        SecondaryTemplate = new CarTemplateViewModel(this);
        FfbSensRangeMessage = string.Format(ViewModelTexts.RangeMessageFormat, FfbSensMinimum, FfbSensMaximum);
        Version? version = Assembly.GetEntryAssembly()?.GetName()?.Version;
        WindowTitle = string.Format(
            ViewModelTexts.WindowTitleFormat,
            string.Format(
                ViewModelTexts.VersionTextFormat,
                version?.Major,
                version?.Minor,
                version?.Build));
    }

    public event Action? LockToLockRotationsChanged;

    public string WindowTitle { get; }
    public int FfbSensMinimum { get; } = CarFfbSens.MinimumSensitivity;
    public int FfbSensMaximum { get; } = CarFfbSens.MaximumSensitivity;
    public string FfbSensRangeMessage { get; }
    public ViewModelCommands Commands { get; }

    public bool IsDescriptionVisible
    {
        get => _isInformationVisible;

        set
        {
            if (_isInformationVisible == value)
            {
                return;
            }

            _isInformationVisible = value;
            NotifyPropertyChanged();
            NotifyPropertyChanged(nameof(IsDescriptionHidden));
        }
    }

    public bool IsDescriptionHidden => !_isInformationVisible;

    public CarViewModel DefaultCar { get; } = new CarViewModel();

    public int LockToLockRotationMinimumForComboBox
    {
        get => _lockToLockRotationMinimum;
        set
        {
            if (_lockToLockRotationMinimum == value)
            {
                return;
            }

            _lockToLockRotationMinimum = value;
            NotifyPropertyChanged();
            NotifyPropertyChanged(nameof(LockToLockRotationMinimumForSlider));
        }
    }

    public int LockToLockRotationMaximumForComboBox
    {
        get => _lockToLockRotationMaximum;
        set
        {
            if (_lockToLockRotationMaximum == value)
            {
                return;
            }

            _lockToLockRotationMaximum = value;
            NotifyPropertyChanged();
            NotifyPropertyChanged(nameof(LockToLockRotationMaximumForSlider));
        }
    }

    public double LockToLockRotationMinimumForSlider => _lockToLockRotationMinimum;

    public double LockToLockRotationMaximumForSlider => _lockToLockRotationMaximum;

    public bool IsExclusiveCommandRunning
    {
        get => _isExclusiveCommandRunning;

        set
        {
            if (_isExclusiveCommandRunning == value)
            {
                return;
            }

            _isExclusiveCommandRunning = value;
            NotifyPropertyChanged();
            NotifyPropertyChanged(nameof(IsNoExclusiveCommandRunning));
        }
    }

    public bool IsNoExclusiveCommandRunning => !_isExclusiveCommandRunning;

    public CarViewModel? TargetCar
    {
        get => _targetCar;
        set
        {
            if (value == DefaultCar)
            {
                value = null;
            }

            if (_targetCar == value)
            {
                return;
            }

            bool isTargetCarIsSelectedChanged =
                _targetCar == null && value != null
                || _targetCar != null && value == null;
            _targetCar = value;
            NotifyPropertyChanged();

            if (isTargetCarIsSelectedChanged)
            {
                NotifyPropertyChanged(nameof(TargetCarIsSelected));
                NotifyPropertyChanged(nameof(TargetCarIsUnselected));
            }
        }
    }

    public bool TargetCarIsSelected => _targetCar != null;

    public bool TargetCarIsUnselected
    {
        get => _targetCar == null;

        set
        {
            if (value && _targetCar != null)
            {
                TargetCar = null;
            }
        }
    }

    private readonly Dictionary<int, CarViewModel> _carsById = [];
    internal IReadOnlyDictionary<int, CarViewModel> CarsById => _carsById;

    private readonly Dictionary<int, LockToLockRotationViewModel> _lockToLockRotationsByIntValue = [];
    internal IReadOnlyDictionary<int, LockToLockRotationViewModel> LockToLockRotationsByIntValue => _lockToLockRotationsByIntValue;

    public ObservableCollection<CarViewModel> Cars { get; } = [];
    public ObservableCollection<LockToLockRotationViewModel> LockToLockRotations { get; } = [];
    internal bool AreCarsLoaded => _isReCalcuationEnabled && _hasKnownPersonalCars;
    public AdjustmentsViewModel Adjustments { get; }
    public CarTemplateViewModel PrimaryTemplate { get; }
    public CarTemplateViewModel SecondaryTemplate { get; }

    internal async Task LoadCarsAsync(bool reCalculate = true)
    {
        bool wasReCalculationEnabled = _isReCalcuationEnabled;
        _isReCalcuationEnabled = false;
        _hasKnownPersonalCars = false;
        IReadOnlyDictionary<int, CarInfo> carInfos = await CarInfo.ReadCarsAsync();
        _carInfos = carInfos;
        _personalData.ReadFile();
        (int CarId, PersonalCarFfbSens FfbSens, int? PersonalRotation)[] personalCars =
            [.. _personalData.GetCars()];
        (int CarId, PersonalCarFfbSens FfbSens, int? PersonalRotation)[] knownPersonalCars =
            [.. personalCars.Where(personalCar => carInfos.ContainsKey(personalCar.CarId))];

        if (knownPersonalCars.Length == 0)
        {
            _messageService.ShowErrorMessage(ViewModelTexts.NoPersonalCarsKnownToRsfError);
            _isReCalcuationEnabled = wasReCalculationEnabled;
            return;
        }

        var carViewModels = Cars.ToDictionary(car => car.Id);
        var carIds = new HashSet<int>();
        var lockToLockRotations = new HashSet<int>();

        foreach ((int carId, PersonalCarFfbSens ffbSens, int? personalLockToLockRotation) in knownPersonalCars)
        {
            CarInfo car = carInfos[carId];

            if (!carViewModels.TryGetValue(carId, out CarViewModel? carViewModel))
            {
                // Add new car:
                carViewModel = new CarViewModel(car);
                _carsById[carId] = carViewModel;
                Cars.Add(carViewModel);
            }

            carViewModel.LockToLockRotation = personalLockToLockRotation ?? car.LockToLockRotation;

            lockToLockRotations.Add(carViewModel.LockToLockRotation);

            // Set sensitivities:
            carViewModel.FfbSensPersonal.ApplyFfbSens(ffbSens);

            if (PrimaryTemplate.SelectedCarId == carId)
            {
                PrimaryTemplate.ApplyFfbSens(ffbSens);
            }

            if (SecondaryTemplate.SelectedCarId == carId)
            {
                SecondaryTemplate.ApplyFfbSens(ffbSens);
            }

            carIds.Add(carId);
        }

        // Remove cars no longer available:
        for (int i = Cars.Count - 1; i >= 0; i--)
        {
            CarViewModel carViewModel = Cars[i];

            if (carViewModel.Id != DefaultCar.Id && !carIds.Contains(carViewModel.Id))
            {
                _carsById.Remove(carViewModel.Id);
                Cars.RemoveAt(i);
            }
        }

        if (TargetCar != null && !_carsById.ContainsKey(TargetCar.Id))
        {
            TargetCar = null;
        }

        if (!_carsById.ContainsKey(PrimaryTemplate.SelectedCarId))
        {
            PrimaryTemplate.SelectedCarId = DefaultCar.Id;
        }

        if (!_carsById.ContainsKey(SecondaryTemplate.SelectedCarId))
        {
            SecondaryTemplate.SelectedCarId = DefaultCar.Id;
        }

        LockToLockRotationMinimumForComboBox = lockToLockRotations.Count == 0 ? 0 : lockToLockRotations.Min();
        LockToLockRotationMaximumForComboBox = lockToLockRotations.Count == 0 ? 0 : lockToLockRotations.Max();
        bool wereLockToLockRotationsChanged = false;

        // Remove lock-to-lock rotations no longer available:
        for (int i = LockToLockRotations.Count - 1; i >= 0; i--)
        {
            LockToLockRotationViewModel lockToLockRotation = LockToLockRotations[i];

            if (!lockToLockRotations.Contains(lockToLockRotation.IntValue))
            {
                _lockToLockRotationsByIntValue.Remove(lockToLockRotation.IntValue);
                LockToLockRotations.RemoveAt(i);
                wereLockToLockRotationsChanged = true;
            }
        }

        // Add new lock-to-lock rotations:
        foreach (int lockToLockRotation in lockToLockRotations
            .Except(LockToLockRotations.Select(l => l.IntValue))
            .Order())
        {
            var newLockToLockRotation = new LockToLockRotationViewModel(lockToLockRotation);
            _lockToLockRotationsByIntValue[lockToLockRotation] = newLockToLockRotation;

            int insertIndex = LockToLockRotations
                .TakeWhile(existing => existing.IntValue < lockToLockRotation)
                .Count();
            LockToLockRotations.Insert(insertIndex, newLockToLockRotation);
            wereLockToLockRotationsChanged = true;
        }

        void RefreshSelectedTemplateRotation(CarTemplateViewModel template)
        {
            if (template.SelectedCarId != DefaultCar.Id
                && _carsById.TryGetValue(template.SelectedCarId, out CarViewModel? selectedCar)
                && template.LockToLockRotation != selectedCar.LockToLockRotation)
            {
                int selectedCarId = template.SelectedCarId;
                template.SelectedCarId = DefaultCar.Id;
                template.SelectedCarId = selectedCarId;
            }
        }

        RefreshSelectedTemplateRotation(PrimaryTemplate);
        RefreshSelectedTemplateRotation(SecondaryTemplate);

        if (wereLockToLockRotationsChanged)
        {
            LockToLockRotationsChanged?.Invoke();
        }

        _hasKnownPersonalCars = true;
        _isReCalcuationEnabled = true;

        if (reCalculate)
        {
            ReCalculate();
        }
    }

    private IReadOnlyDictionary<int, CarFfbSens> CalculateFfbSenses(
        IEnumerable<CarInfo> carInfos,
        CalculationCar primaryTemplate,
        CalculationCar secondaryTemplate)
    {
        if (!_isReCalcuationEnabled)
        {
            return new Dictionary<int, CarFfbSens>();
        }

        return CalculationUtility.CalculateFfbSenses(
            carInfos,
            Adjustments.WeightRatio / 100M,
            new DrivetrainFactors(Adjustments.Fwd / 100M, Adjustments.Rwd / 100M, Adjustments.Awd / 100M),
            primaryTemplate,
            secondaryTemplate);
    }

    internal void ReCalculate()
    {
        if (!_isReCalcuationEnabled || _carInfos == null)
        {
            return;
        }

        IReadOnlyDictionary<int, CarFfbSens> ffbSenses = CalculateFfbSenses(
            _carInfos.Values.Select(car =>
                _carsById.TryGetValue(car.Id, out CarViewModel? carViewModel)
                    ? car.WithLockToLockRotation(carViewModel.LockToLockRotation)
                    : car),
            PrimaryTemplate.ToCalculationCar(),
            SecondaryTemplate.ToCalculationCar());

        foreach ((int id, CarFfbSens ffbSens) in ffbSenses)
        {
            if (_carsById.TryGetValue(id, out CarViewModel? car))
            {
                car.FfbSensCalculated.ApplyFfbSens(ffbSens.ToPersonal());
            }
        }
    }

    internal async Task LoadSettingsAsync()
    {
        RootSettings? settings = await RootSettings.LoadAsync();

        if (settings != null)
        {
            _isReCalcuationEnabled = false;
            TargetCar = settings.TargetCarId.HasValue
                ? _carsById.TryGetValue(settings.TargetCarId.Value, out CarViewModel? targetCar)
                    ? targetCar
                    : null
                : null;
            IsDescriptionVisible = settings.IsDescriptionVisible;

            if (string.IsNullOrEmpty(settings.PrimarySurface))
            {
                Adjustments.PrimarySurface = null;
            }
            else if (Enum.TryParse(settings.PrimarySurface, ignoreCase: true, out SurfaceKind primarySurface)
                && Enum.IsDefined(primarySurface))
            {
                Adjustments.PrimarySurface = primarySurface;
            }

            if (settings.AdjustmentWeightRatio.HasValue)
            {
                Adjustments.WeightRatio = settings.AdjustmentWeightRatio.Value;
            }

            if (settings.AdjustmentGravel.HasValue)
            {
                Adjustments.Gravel = settings.AdjustmentGravel.Value;
            }

            if (settings.AdjustmentTarmac.HasValue)
            {
                Adjustments.Tarmac = settings.AdjustmentTarmac.Value;
            }

            if (settings.AdjustmentSnow.HasValue)
            {
                Adjustments.Snow = settings.AdjustmentSnow.Value;
            }

            if (settings.AdjustmentFwd.HasValue)
            {
                Adjustments.Fwd = settings.AdjustmentFwd.Value;
            }

            if (settings.AdjustmentRwd.HasValue)
            {
                Adjustments.Rwd = settings.AdjustmentRwd.Value;
            }

            if (settings.AdjustmentAwd.HasValue)
            {
                Adjustments.Awd = settings.AdjustmentAwd.Value;
            }

            if (settings.PrimaryCar != null)
            {
                PrimaryTemplate.ApplySettings(settings.PrimaryCar);
            }

            if (settings.SecondaryCar != null)
            {
                SecondaryTemplate.ApplySettings(settings.SecondaryCar);
            }

            _isReCalcuationEnabled = true;
            ReCalculate();
            Interlocked.Exchange(ref _settingsInitializationCompleted, 1);
        }
        else
        {
            ResetToDefaults();
        }
    }

    public async Task SaveSettingsAsync()
     => await new RootSettings
        {
            IsDescriptionVisible = IsDescriptionVisible,
            TargetCarId = TargetCar?.Id,
            PrimaryCar = PrimaryTemplate.ToSettings(),
            SecondaryCar = SecondaryTemplate.ToSettings(),
            PrimarySurface = Adjustments.PrimarySurface?.ToString() ?? string.Empty,
            AdjustmentWeightRatio = Adjustments.WeightRatio,
            AdjustmentGravel = Adjustments.Gravel,
            AdjustmentTarmac = Adjustments.Tarmac,
            AdjustmentSnow = Adjustments.Snow,
            AdjustmentFwd = Adjustments.Fwd,
            AdjustmentRwd = Adjustments.Rwd,
            AdjustmentAwd = Adjustments.Awd
        }
        .SaveAsync();

    public void SaveSettings()
        => new RootSettings
        {
            IsDescriptionVisible = IsDescriptionVisible,
            TargetCarId = TargetCar?.Id,
            PrimaryCar = PrimaryTemplate.ToSettings(),
            SecondaryCar = SecondaryTemplate.ToSettings(),
            PrimarySurface = Adjustments.PrimarySurface?.ToString() ?? string.Empty,
            AdjustmentWeightRatio = Adjustments.WeightRatio,
            AdjustmentGravel = Adjustments.Gravel,
            AdjustmentTarmac = Adjustments.Tarmac,
            AdjustmentSnow = Adjustments.Snow,
            AdjustmentFwd = Adjustments.Fwd,
            AdjustmentRwd = Adjustments.Rwd,
            AdjustmentAwd = Adjustments.Awd
        }
        .Save();

    internal async Task ExportCarsAsync(FileInfo exportFile)
        => await _personalData.ExportCarsAsync(exportFile);

    internal async Task ImportCarsAsync(FileInfo importFile)
    {
        var importedData = new PersonalData();
        importedData.ReadFile();
        await importedData.ImportCarsAsync(importFile);
        importedData.WriteFile();
        _personalData = importedData;
        await LoadCarsAsync();
    }

    internal async Task ApplyScalingAsync()
    {
        int primaryCarId = PrimaryTemplate.SelectedCarId;
        int secondaryCarId = SecondaryTemplate.SelectedCarId;
        IReadOnlyDictionary<int, CarInfo> carInfosFromRsf = await CarInfo.ReadCarsAsync();
        _carInfos = carInfosFromRsf;
        IEnumerable<CarInfo> carInfos;

        if (TargetCar != null)
        {
            if (!carInfosFromRsf.TryGetValue(TargetCar.Id, out CarInfo targetCar))
            {
                TargetCar = null;
                _messageService.ShowErrorMessage(ViewModelTexts.TargetCarMissingFromRsfError);

                return;
            }

            carInfos = [targetCar];
        }
        else
        {
            carInfos = carInfosFromRsf.Values;
        }

        _personalData.ReadFile();
        var personalRotations = _personalData.GetCars()
            .ToDictionary(car => car.CarId, car => car.LockToLockRotation);

        CarInfo WithCurrentRotation(CarInfo car)
            => personalRotations.TryGetValue(car.Id, out int? rotation) && rotation.HasValue
                ? car.WithLockToLockRotation(rotation.Value)
                : car;

        CalculationCar CurrentTemplate(CarTemplateViewModel template)
        {
            var calculationCar = template.ToCalculationCar();

            return carInfosFromRsf.TryGetValue(template.SelectedCarId, out CarInfo selectedCar)
                ? new CalculationCar(
                    WithCurrentRotation(selectedCar).LockToLockRotation,
                    calculationCar.WeightKg,
                    calculationCar.FfbSens,
                    calculationCar.Drivetrain)
                : calculationCar;
        }

        IReadOnlyDictionary<int, CarFfbSens> ffbSenses = CalculateFfbSenses(
            carInfos.Select(WithCurrentRotation),
            CurrentTemplate(PrimaryTemplate),
            CurrentTemplate(SecondaryTemplate));
        _personalData.ApplyFfbSens(ffbSenses.Select(kvp => (kvp.Key, kvp.Value.ToPersonal())));
        _personalData.WriteFile();
        await LoadCarsAsync();
        PrimaryTemplate.SelectedCarId = primaryCarId;
        SecondaryTemplate.SelectedCarId = secondaryCarId;
    }

    internal async Task ClearFfbSensAsync()
    {
        _personalData.ReadFile();
        _personalData.ApplyFfbSens(_personalData.GetCars().Select((i => (i.CarId, new PersonalCarFfbSens()))));
        _personalData.WriteFile();
        await LoadCarsAsync();
    }

    internal void ResetToDefaults()
    {
        _isReCalcuationEnabled = false;
        int[]? carWeightsKg = _carInfos?.Values.Select(c => c.WeightKg).Distinct().Order().ToArray();
        int[] weightsKg = carWeightsKg == null || carWeightsKg.Length == 0
            ? [FallbackPrimaryTemplateWeightKg, FallbackSecondaryTemplateWeightKg]
            : carWeightsKg;
        Adjustments.ResetToDefaults();
        PrimaryTemplate.ResetToDefaults(LockToLockRotations.FirstOrDefault()?.IntValue ?? 0, weightsKg[0]);
        SecondaryTemplate.ResetToDefaults(LockToLockRotations.LastOrDefault()?.IntValue ?? 0, weightsKg[^1]);
        _isReCalcuationEnabled = true;
        ReCalculate();
        Interlocked.Exchange(ref _settingsInitializationCompleted, 1);
    }

    /// <summary>
    /// Saves the settings. This should only be called once, later calls do nothing.
    /// </summary>
    /// <returns><see langword="true"> if the settings were saved, <see langword="false"> if they were already saved.</returns>
    public bool HandleShutdown()
    {
        if (Interlocked.Exchange(ref _shutdownHandled, 1) != 0)
        {
            return false;
        }

        if (Interlocked.CompareExchange(ref _settingsInitializationCompleted, 0, 0) == 0)
        {
            return false;
        }

        try
        {
            SaveSettings();
        }
        catch (Exception exception)
        {
            Trace.TraceError($"Failed to save settings during shutdown: {exception}");
        }

        return true;
    }
}
