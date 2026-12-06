namespace RsfRbrPowerSteering.Model.Calculation;

public static class CalculationUtility
{
    private readonly struct FfbSensCalculationParameters
    {
        private readonly struct Parameters
        {
            public Parameters(
                decimal? ffbSensA,
                decimal? ffbSensB,
                decimal valueA,
                decimal valueB,
                decimal drivetrainFactorA,
                decimal drivetrainFactorB)
            {
                ffbSensA /= drivetrainFactorA;
                ffbSensB /= drivetrainFactorB;

                Factor = valueA == valueB
                    ? 0M
                    : (ffbSensA - ffbSensB) / (valueA - valueB);
                Offset = valueA == valueB
                    ? (ffbSensA + ffbSensB) / 2M
                    : ffbSensA - valueA * Factor;
            }

            public decimal? Factor { get; }
            public decimal? Offset { get; }

            public decimal? Calculate(decimal value)
                => Factor.HasValue && Offset.HasValue
                    ? Math.Round(value * Factor.Value + Offset.Value)
                    : null;
        }

        public FfbSensCalculationParameters(
            CalculationCar carA,
            CalculationCar carB,
            DrivetrainFactors drivetrainFactors)
        {
            decimal drivetrainA = drivetrainFactors[carA.Drivetrain];
            decimal drivetrainB = drivetrainFactors[carB.Drivetrain];
            ParametersLockToLockRotationGravel = new Parameters(
                carA.FfbSens.Gravel,
                carB.FfbSens.Gravel,
                carA.MaxSteeringLock,
                carB.MaxSteeringLock,
                drivetrainA,
                drivetrainB);
            ParametersLockToLockRotationTarmac = new Parameters(
                carA.FfbSens.Tarmac,
                carB.FfbSens.Tarmac,
                carA.MaxSteeringLock,
                carB.MaxSteeringLock,
                drivetrainA,
                drivetrainB);
            ParametersLockToLockRotationSnow = new Parameters(
                carA.FfbSens.Snow,
                carB.FfbSens.Snow,
                carA.MaxSteeringLock,
                carB.MaxSteeringLock,
                drivetrainA,
                drivetrainB);
            ParametersWeightKgGravel = new Parameters(
                carA.FfbSens.Gravel,
                carB.FfbSens.Gravel,
                carA.WeightKg,
                carB.WeightKg,
                drivetrainA,
                drivetrainB);
            ParametersWeightKgTarmac = new Parameters(
                carA.FfbSens.Tarmac,
                carB.FfbSens.Tarmac,
                carA.WeightKg,
                carB.WeightKg,
                drivetrainA,
                drivetrainB);
            ParametersWeightKgSnow = new Parameters(
                carA.FfbSens.Snow,
                carB.FfbSens.Snow,
                carA.WeightKg,
                carB.WeightKg,
                drivetrainA,
                drivetrainB);
        }

        private Parameters ParametersLockToLockRotationGravel { get; }
        private Parameters ParametersLockToLockRotationTarmac { get; }
        private Parameters ParametersLockToLockRotationSnow { get; }

        private Parameters ParametersWeightKgGravel { get; }
        private Parameters ParametersWeightKgTarmac { get; }
        private Parameters ParametersWeightKgSnow { get; }

        public CarFfbSens Calculate(int lockToLockRotation, int weightKg, decimal weightRatio, decimal drivetrainFactor)
        {
            int? CalculateForSurface(Parameters parametersLockToLockRotation, Parameters parametersWeightKg)
            {
                decimal? ffbSens;
                if (weightRatio == 0)
                {
                    ffbSens = parametersLockToLockRotation.Calculate(lockToLockRotation);
                }
                else if (weightRatio == 1)
                {
                    ffbSens = parametersWeightKg.Calculate(weightKg);
                }
                else
                {
                    ffbSens = (1 - weightRatio) * parametersLockToLockRotation.Calculate(lockToLockRotation)
                        + weightRatio * parametersWeightKg.Calculate(weightKg);
                }

                return CarFfbSens.ScaleAndRoundFfbSens(
                    ffbSens.HasValue ? Math.Round(ffbSens.Value) : null,
                    drivetrainFactor);
            }

            return new CarFfbSens
            {
                Gravel = CalculateForSurface(ParametersLockToLockRotationGravel, ParametersWeightKgGravel),
                Tarmac = CalculateForSurface(ParametersLockToLockRotationTarmac, ParametersWeightKgTarmac),
                Snow = CalculateForSurface(ParametersLockToLockRotationSnow, ParametersWeightKgSnow)
            };
        }
    };

    public static IReadOnlyDictionary<int, CarFfbSens> CalculateFfbSenses(
        IEnumerable<CarInfo> cars,
        decimal weightRatio,
        DrivetrainFactors drivetrainFactors,
        CalculationCar carA,
        CalculationCar carB)
    {
        if (weightRatio < 0 || weightRatio > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(weightRatio), ModelTexts.WeightRatioRangeError);
        }

        var ffbSensCalcParams = new FfbSensCalculationParameters(
            carA,
            carB,
            drivetrainFactors);
        decimal effectiveWeightRatio = carA.WeightKg == carB.WeightKg ? 0M : weightRatio;

        return cars
            .GroupBy(c => (c.Drivetrain, c.LockToLockRotation, c.WeightKg))
            .SelectMany(g =>
            {
                decimal drivetrainFactor = drivetrainFactors[g.Key.Drivetrain];
                CarFfbSens ffbSens = ffbSensCalcParams
                    .Calculate(g.Key.LockToLockRotation, g.Key.WeightKg, effectiveWeightRatio, drivetrainFactor);

                return g.Select(c => (c.Id, FfbSens: ffbSens));
            })
            .ToDictionary(i => i.Id, i => i.FfbSens);
    }
}
