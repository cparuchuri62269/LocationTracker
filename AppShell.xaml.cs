namespace LocationTracker;

public partial class AppShell : Shell
{
	public AppShell(MainPage mainPage)
	{
		InitializeComponent();
		Items.Add(new ShellContent
		{
			Title = "Location Tracker",
			Content = mainPage,
			Route = "MainPage"
		});
	}
}
