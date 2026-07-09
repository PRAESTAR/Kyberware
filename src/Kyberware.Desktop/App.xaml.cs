namespace Kyberware.Desktop;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage()) { Title = "Kyberware" };

		// Vlastný horný panel v štýle Claude appky — značkové logo + wordmark vľavo, pozadie
		// splýva s canvasom obsahu (light/dark podľa systému, zladené s wwwroot/app.css).
		// POZN.: MAUI TitleBar je Windows/Mac Catalyst-only a v aktuálnom *unpackaged* dev builde
		// (WindowsPackageType=None) sa nerenderuje — Windows zobrazuje default caption; farba +
		// logo + ikony (canvas, taskbar) postačujú pre 1.0.0. Panel sa aktivuje po zabalení
		// klienta (MSIX/App Installer, ADR-0019 bod 3) — pripravená infra, nie mŕtvy kód.
		var titleBar = new TitleBar
		{
			Title = "Kyberware",
			Icon = "titlebar_logo.png",
			HeightRequest = 48,
		};
		titleBar.SetAppThemeColor(TitleBar.BackgroundColorProperty, Color.FromArgb("#FAF9F5"), Color.FromArgb("#181715"));
		titleBar.SetAppThemeColor(TitleBar.ForegroundColorProperty, Color.FromArgb("#141413"), Color.FromArgb("#FAF9F5"));
		window.TitleBar = titleBar;

		return window;
	}
}
