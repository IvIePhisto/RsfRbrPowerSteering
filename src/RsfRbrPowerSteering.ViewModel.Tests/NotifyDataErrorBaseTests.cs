using System.Reflection;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class NotifyDataErrorBaseTests
{
    [TestMethod]
    [DataRow(null, DisplayName = "Null error")]
    [DataRow("", DisplayName = "Empty error")]
    public void SetError_NullOrEmptyError_ThrowsArgumentException(string? error)
    {
        var viewModel = new NotifyDataErrorBase();
        MethodInfo setError = GetMethod(nameof(NotifyDataErrorBase.SetError));

        TargetInvocationException invocationException = Assert.ThrowsExactly<TargetInvocationException>(
            () => setError.Invoke(viewModel, [error, "Value"]));

        ArgumentException exception = Assert.IsInstanceOfType<ArgumentException>(invocationException.InnerException);
        Assert.AreEqual("error", exception.ParamName);
    }

    [TestMethod]
    public void ClearError_RaisesErrorsChangedOnlyWhenAnErrorWasRemoved()
    {
        var viewModel = new NotifyDataErrorBase();
        MethodInfo setError = GetMethod(nameof(NotifyDataErrorBase.SetError));
        MethodInfo clearError = GetMethod(nameof(NotifyDataErrorBase.ClearError));
        var changes = new List<string?>();
        viewModel.ErrorsChanged += (_, eventArgs) => changes.Add(eventArgs.PropertyName);

        clearError.Invoke(viewModel, ["Value"]);
        Assert.IsEmpty(changes);
        Assert.IsFalse(viewModel.HasErrors);

        setError.Invoke(viewModel, ["A value is required.", "Value"]);
        Assert.IsTrue(viewModel.HasErrors);
        Assert.AreSequenceEqual(["A value is required."], viewModel.GetErrors("Value").Cast<string>());

        clearError.Invoke(viewModel, ["Value"]);
        Assert.IsFalse(viewModel.HasErrors);
        Assert.IsEmpty(viewModel.GetErrors("Value"));
        Assert.AreSequenceEqual(["Value", "Value"], changes);

        clearError.Invoke(viewModel, ["Value"]);
        Assert.AreSequenceEqual(["Value", "Value"], changes);
    }

    private static MethodInfo GetMethod(string name)
        => typeof(NotifyDataErrorBase).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
}
