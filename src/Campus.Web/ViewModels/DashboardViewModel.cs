namespace Campus.Web.ViewModels;

public sealed record DashboardViewModel(string DisplayName, IReadOnlyList<string> Roles);
